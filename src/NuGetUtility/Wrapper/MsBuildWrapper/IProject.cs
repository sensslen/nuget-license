// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Diagnostics.CodeAnalysis;

namespace NuGetUtility.Wrapper.MsBuildWrapper
{
    public interface IProject
    {
        public string FullPath { get; }

        bool TryGetAssetsPath([NotNullWhen(true)] out string assetsFile);

        IEnumerable<string> GetEvaluatedIncludes();

        IEnumerable<PackageReferenceMetadata> GetPackageReferences();

        IEnumerable<PackageReferenceMetadata> GetPackageReferencesForTarget(string targetFramework);
        bool TryGetSdkPublishExclusions(string targetFramework, string? runtimeIdentifier, [NotNullWhen(true)] out HashSet<string>? packageIds);
    }
}
