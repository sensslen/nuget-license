// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Collections.Concurrent;
using System.Collections.Immutable;
using FileLicenseMatcher;
using NuGet.Packaging.Licenses;
using NuGetUtility.Extensions;
using NuGetUtility.PackageInformationReader;
using NuGetUtility.Wrapper.HttpClientWrapper;
using NuGetUtility.Wrapper.NuGetWrapper.Packaging;
using NuGetUtility.Wrapper.NuGetWrapper.Packaging.Core;
using NuGetUtility.Wrapper.NuGetWrapper.Versioning;
using Tethys.SPDX.ExpressionParser;

namespace NuGetLicense.LicenseValidator
{
    public class LicenseValidator(IImmutableDictionary<Uri, string> licenseMapping,
                                  IEnumerable<string> allowedLicenses,
                                  IFileDownloader fileDownloader,
                                  IFileLicenseMatcher fileLicenseMatcher,
                                  string[] ignoredPackages)
    {
        private static readonly ImmutableHashSet<string> SpdxExceptionIds =
            NuGetLicenseData.ExceptionList.Keys.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        public async Task<IEnumerable<LicenseValidationResult>> Validate(IAsyncEnumerable<ReferencedPackageWithContext> packages,
                                                                         CancellationToken token)
        {
            var result = new ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult>();
            await foreach (ReferencedPackageWithContext info in packages.WithCancellation(token))
            {
                if (IsIgnoredPackage(info.PackageInfo.Identity))
                {
                    AddOrUpdateLicense(result,
                        info.PackageInfo,
                        LicenseInformationOrigin.Ignored);
                }
                else if (info.PackageInfo.LicenseMetadata is not null)
                {
                    await ValidateLicenseByMetadataAsync(info.PackageInfo, info.Context, result, token);
                }
                else if (info.PackageInfo.LicenseUrl is { } licenseUrl)
                {
                    await ValidateLicenseByUrl(info.PackageInfo, licenseUrl, info.Context, result, token);
                }
                else
                {
                    AddOrUpdateLicense(result,
                        info.PackageInfo,
                        LicenseInformationOrigin.Unknown,
                        new ValidationError("No license information found", info.Context));
                }
            }
            return result.Values;
        }

        private bool IsIgnoredPackage(PackageIdentity identity)
        {
            return Array.Exists(ignoredPackages, ignored => identity.Id.Like(ignored));
        }

        private static void AddOrUpdateLicense(ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult> result,
                                               IPackageMetadata info,
                                               LicenseInformationOrigin origin,
                                               ValidationError error,
                                               string? license = null)
        {
            var newValue = new LicenseValidationResult(info.Identity.Id,
                                                       info.Identity.Version,
                                                       info.ProjectUrl,
                                                       license,
                                                       info.LicenseUrl?.AbsoluteUri,
                                                       info.Copyright,
                                                       info.Authors,
                                                       info.Description,
                                                       info.Summary,
                                                       origin,
                                                       [error]);
            result.AddOrUpdate(new LicenseNameAndVersion(info.Identity.Id, info.Identity.Version),
                               newValue,
                               (key, oldValue) => UpdateResult(oldValue, newValue));
        }

        private static void AddOrUpdateLicense(ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult> result,
                                               IPackageMetadata info,
                                               LicenseInformationOrigin origin,
                                               string? license = null)
        {
            var newValue = new LicenseValidationResult(info.Identity.Id,
                                                       info.Identity.Version,
                                                       info.ProjectUrl,
                                                       license,
                                                       info.LicenseUrl?.AbsoluteUri,
                                                       info.Copyright,
                                                       info.Authors,
                                                       info.Description,
                                                       info.Summary,
                                                       origin);
            result.AddOrUpdate(new LicenseNameAndVersion(info.Identity.Id, info.Identity.Version),
                               newValue,
                               (key, oldValue) => UpdateResult(oldValue, newValue));
        }

        private static LicenseValidationResult UpdateResult(LicenseValidationResult oldValue,
                                                            LicenseValidationResult newValue)
        {
            oldValue.ValidationErrors.AddRange(newValue.ValidationErrors);
            if (oldValue.License is null && newValue.License is not null)
            {
                oldValue.License = newValue.License;
                oldValue.LicenseInformationOrigin = newValue.LicenseInformationOrigin;
            }
            return oldValue;
        }

        private async Task ValidateLicenseByMetadataAsync(IPackageMetadata info,
                                                          string context,
                                                          ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult> result,
                                                          CancellationToken token)
        {
            switch (info.LicenseMetadata)
            {
                case LicenseMetadata.Expression expression:
                    await ValidateExpressionLicenseAsync(info, expression.License, LicenseInformationOrigin.Expression, context, result, token);
                    break;
                case LicenseMetadata.Overwrite overwrite:
                    await ValidateExpressionLicenseAsync(info, overwrite.License, LicenseInformationOrigin.Overwrite, context, result, token);
                    break;
                case LicenseMetadata.File file:
                    await ValidateFileLicenseAsync(info, file, context, result, token);
                    break;
                default:
                    AddOrUpdateLicense(result,
                                       info,
                                       LicenseInformationOrigin.Unknown,
                                       new ValidationError($"Validation for licenses of type {info.LicenseMetadata?.GetType().Name} not yet supported", context));
                    break;
            }
        }

        private async Task ValidateExpressionLicenseAsync(IPackageMetadata info,
                                                          string licenseId,
                                                          LicenseInformationOrigin origin,
                                                          string context,
                                                          ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult> result,
                                                          CancellationToken token)
        {
            SpdxExpression? licenseExpression = ParseSpdxExpression(licenseId);
            if (IsValidLicenseExpression(licenseExpression))
            {
                await DownloadLicenseAsync(GetLicenseUrl(licenseId), info.Identity, context, token);
                AddOrUpdateLicense(result, info, origin, licenseId);
            }
            else
            {
                AddOrUpdateLicense(result, info, origin, new ValidationError(GetLicenseNotAllowedMessage(licenseId), context), licenseId);
            }
        }

        private async Task ValidateFileLicenseAsync(IPackageMetadata info,
                                                    LicenseMetadata.File file,
                                                    string context,
                                                    ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult> result,
                                                    CancellationToken token)
        {
            await fileDownloader.StoreFileAsync(file.LicenseText ?? string.Empty, GetFileName(info.Identity), token);

            string matchedLicense = fileLicenseMatcher.Match(file.LicenseText ?? string.Empty);

            if (string.IsNullOrEmpty(matchedLicense))
            {
                if (!allowedLicenses.Any())
                {
                    AddOrUpdateLicense(result, info, LicenseInformationOrigin.File, file.FileLocation);
                }
                else
                {
                    AddOrUpdateLicense(result, info, LicenseInformationOrigin.File,
                        new ValidationError("Unable to determine license from the given license file", context),
                        file.FileLocation);
                }
                return;
            }

            SpdxExpression? licenseExpression = ParseSpdxExpression(matchedLicense);
            if (IsValidLicenseExpression(licenseExpression))
            {
                AddOrUpdateLicense(result, info, LicenseInformationOrigin.File, matchedLicense);
            }
            else
            {
                AddOrUpdateLicense(result, info, LicenseInformationOrigin.File,
                    new ValidationError(GetLicenseNotAllowedMessage(matchedLicense), context),
                    matchedLicense);
            }
        }

        private bool IsValidLicenseExpression(SpdxExpression? expression) => expression switch
        {
            SpdxAndExpression and => IsValidLicenseExpression(and.Left) && IsValidLicenseExpression(and.Right),
            SpdxOrExpression or => IsValidLicenseExpression(or.Left) || IsValidLicenseExpression(or.Right),
            SpdxWithExpression or SpdxLicenseExpression or SpdxLicenseReference => IsLicenseValid(expression.ToString()),
            _ => false,
        };

        private async Task ValidateLicenseByUrl(IPackageMetadata info,
                                                Uri licenseUrl,
                                                string context,
                                                ConcurrentDictionary<LicenseNameAndVersion, LicenseValidationResult> result,
                                                CancellationToken token)
        {
            if (licenseUrl.IsAbsoluteUri)
            {
                await DownloadLicenseAsync(licenseUrl, info.Identity, context, token);
            }

            if (licenseMapping.TryGetValue(licenseUrl, out string? licenseId))
            {
                SpdxExpression? licenseExpression = ParseSpdxExpression(licenseId);

                if (IsValidLicenseExpression(licenseExpression))
                {
                    AddOrUpdateLicense(result,
                                       info,
                                       LicenseInformationOrigin.Url,
                                       licenseId);
                }
                else
                {
                    AddOrUpdateLicense(result,
                                       info,
                                       LicenseInformationOrigin.Url,
                                       new ValidationError(GetLicenseNotAllowedMessage(licenseId), context),
                                       licenseId);
                }
            }
            else if (!allowedLicenses.Any())
            {
                AddOrUpdateLicense(result,
                                   info,
                                   LicenseInformationOrigin.Url,
                                   licenseUrl.ToString());
            }
            else
            {
                AddOrUpdateLicense(result,
                                   info,
                                   LicenseInformationOrigin.Url,
                                   new ValidationError($"Cannot determine License type for url {licenseUrl}", context),
                                   licenseUrl.ToString());
            }
        }

        private static Uri FixupLicenseUrl(Uri licenseUrl)
        {
            if ((licenseUrl.Host == "github.com" || licenseUrl.Host == "www.github.com")
                && licenseUrl is { Query: "", Segments: [_, _, _, "blob/", _, ..] })
            {
                return new Uri($"{licenseUrl}?raw=true");
            }
            return licenseUrl;
        }

        private async Task DownloadLicenseAsync(Uri licenseUrl, PackageIdentity identity, string context, CancellationToken token)
        {
            licenseUrl = FixupLicenseUrl(licenseUrl);
            try
            {
                await fileDownloader.DownloadFile(licenseUrl, GetFileName(identity), token);
            }
            catch (OperationCanceledException)
            {
                // swallow cancellation
            }
            catch (Exception e)
            {
                throw new LicenseDownloadException(e, context, licenseUrl, identity);
            }
        }

        private bool IsLicenseValid(string licenseId)
        {
            if (!allowedLicenses.Any())
            {
                return true;
            }

            return allowedLicenses.Any(allowedLicense => allowedLicense.Equals(licenseId));
        }

        private static string GetLicenseNotAllowedMessage(string license) => $"License \"{license}\" not found in list of supported licenses";

        private static Uri GetLicenseUrl(string spdxIdentifier) => new($"https://licenses.nuget.org/({spdxIdentifier})");

        private static string GetFileName(PackageIdentity identity) => $"{identity.Id}__{identity.Version}";

        private static SpdxExpression? ParseSpdxExpression(string expression) =>
            SpdxExpressionParser.Parse(expression, id => !SpdxExceptionIds.Contains(id), SpdxExceptionIds.Contains);

        private sealed record LicenseNameAndVersion(string LicenseName, INuGetVersion Version);
    }
}
