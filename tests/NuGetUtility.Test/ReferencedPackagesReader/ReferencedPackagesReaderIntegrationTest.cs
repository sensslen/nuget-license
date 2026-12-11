// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Runtime.InteropServices;
using NuGetUtility.ReferencedPackagesReader;
using NuGetUtility.Wrapper.MsBuildWrapper;
using NuGetUtility.Wrapper.NuGetWrapper.Frameworks;
using NuGetUtility.Wrapper.NuGetWrapper.Packaging.Core;
using NuGetUtility.Wrapper.NuGetWrapper.ProjectModel;

namespace NuGetUtility.Test.ReferencedPackagesReader
{
    public class ReferencedPackagesReaderIntegrationTest
    {
        private readonly IMsBuildAbstraction? _msBuild;
        private readonly ReferencedPackageReader? _uut;
        private readonly bool _canRun;

        public ReferencedPackagesReaderIntegrationTest()
        {
            IPackagesConfigReader packagesConfigReader = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? new WindowsPackagesConfigReader() : new FailingPackagesConfigReader();

            try
            {
                _msBuild = new MsBuildAbstraction();
                _uut = new ReferencedPackageReader(
                    _msBuild,
                    new LockFileFactory(),
                    new NuGetFrameworkUtility(),
                    new AssetsPackageDependencyReader(new NuGetFrameworkUtility()),
                    packagesConfigReader);
                _canRun = true;
            }
            catch
            {
                _canRun = false;
            }
        }

        private bool CannotRun() => !_canRun || _uut is null;

        [Test]
        public async Task SdkPublishExclusionsShould_CollectWindowsFrameworkReferences()
        {
            if (_msBuild is not { } msBuild)
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/WindowsPublishExclusions/WindowsPublishExclusions.csproj");
            IProject project = msBuild.GetProject(path);
            bool hasSdkExclusions = project.TryGetSdkPublishExclusions("net10.0-windows", null, out HashSet<string>? exclusions);

            await Assert.That(hasSdkExclusions && exclusions?.Contains("Newtonsoft.Json") == true).IsTrue();
        }

        [Test]
        [Arguments("net8.0", false)]
        [Arguments("net10.0", true)]
        [Arguments("net10-alias", false)]
        public async Task GetInstalledPackagesShould_UseSdkPublishExclusionsForRestoredTargets(string framework, bool includesNSubstitute)
        {
            if (_uut is not { } reader)
            {
                return;
            }

            string project = Path.GetFullPath("../../../../targets/PublishExclusions/PublishExclusions.csproj");
            string[] packages = reader.GetInstalledPackages(project, true, framework, excludePublishFalse: true)
                .ReferencedPackages.Select(package => package.Id).ToArray();

            await Assert.That(packages.Contains("NSubstitute")).IsEqualTo(includesNSubstitute);
            await Assert.That(packages.Contains("Castle.Core")).IsEqualTo(includesNSubstitute);
            await Assert.That(packages.Contains("System.Diagnostics.EventLog")).IsTrue();
            await Assert.That(packages.Contains("NSubstitute.Analyzers.CSharp")).IsFalse();
            await Assert.That(packages.Contains("Microsoft.NET.ILLink.Tasks")).IsFalse();
            await Assert.That(packages.Contains("Newtonsoft.Json")).IsTrue();
            await Assert.That(packages.Contains("Serilog")).IsTrue();
            await Assert.That(packages.Contains("Humanizer.Core")).IsTrue();
            await Assert.That(packages.Contains("TinyCsvParser")).IsTrue();
        }

        [Test]
        public async Task GetInstalledPackagesShould_ReturnPackagesForActualProjectCorrectly()
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/PackageReferenceProject/PackageReferenceProject.csproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, false).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(1);
        }

        [Test]
        public async Task GetInstalledPackagesShould_ReturnTransitivePackages()
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath(
                "../../../../targets/ProjectWithTransitiveReferences/ProjectWithTransitiveReferences.csproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, true).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(2);
        }

        [Test]
        public async Task GetInstalledPackagesShould_ReturnTransitiveNuGet()
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath(
                "../../../../targets/ProjectWithTransitiveNuget/ProjectWithTransitiveNuget.csproj");

            PackageIdentity[] result = _uut!.GetInstalledPackages(path, true).ReferencedPackages.ToArray();

            await Assert.That(result.Length).IsEqualTo(3);
            string[] titles = result.Select(metadata => metadata.Id).ToArray();
            await Assert.That(titles.Contains("NSubstitute")).IsTrue();
            await Assert.That(titles.Contains("Castle.Core")).IsTrue();
            await Assert.That(titles.Contains("System.Diagnostics.EventLog")).IsTrue();
        }

        [Test]
        public async Task GetInstalledPackagesShould_ReturnEmptyEnumerable_For_ProjectsWithoutPackages()
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath(
                "../../../../targets/ProjectWithoutNugetReferences/ProjectWithoutNugetReferences.csproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, false).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(0);
        }

        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task GetInstalledPackagesShould_ReturnResolvedDependency_For_ProjectWithRangedDependencies(bool includeTransitive)
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath(
                "../../../../targets/VersionRangesProject/VersionRangesProject.csproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, includeTransitive).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(includeTransitive ? 3 : 1);
        }

        [Test]
        public async Task GetInstalledPackagesShould_ReturnPackages_For_PackagesConfigProject()
        {
            if (CannotRun() || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/PackagesConfigProject/PackagesConfigProject.csproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, false).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(1);
        }

        [Test]
        public async Task GetInstalledPackagesShould_ThrowError_PackagesConfigProject()
        {
            if (CannotRun() || RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/PackagesConfigProject/PackagesConfigProject.csproj");

            await Assert.That(() => _uut!.GetInstalledPackages(path, false))
                .Throws<PackagesConfigReaderException>()
                .WithMessage($"Invalid project structure detected. Currently packages.config projects are only supported on Windows (Project: {path})");
        }

#if NETFRAMEWORK
        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task GetInstalledPackagesShould_ReturnPackages_For_NativeCppProject_With_References(bool includeTransitive)
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/SimpleCppProject/SimpleCppProject.vcxproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, includeTransitive).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(2);
        }
#else
        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task GetInstalledPackagesShould_ThrowError_For_PackagesForNativeCppProject_With_References(bool includeTransitive)
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/SimpleCppProject/SimpleCppProject.vcxproj");

            await Assert.That(() => _uut!.GetInstalledPackages(path, includeTransitive))
                .Throws<MsBuildAbstractionException>()
                .WithMessage($"Please use the .net Framework version to analyze c++ projects (Project: {path})");
        }
#endif

#if NETFRAMEWORK
        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task GetInstalledPackagesShould_ReturnPackages_For_NativeCppProject_Without_References(bool includeTransitive)
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/EmptyCppProject/EmptyCppProject.vcxproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, includeTransitive).ReferencedPackages;

            await Assert.That(result.Count()).IsEqualTo(0);
        }
#else
        [Test]
        [Arguments(true)]
        [Arguments(false)]
        public async Task GetInstalledPackagesShould_ThrowError_For_PackagesForNativeCppProject_Without_References(bool includeTransitive)
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/EmptyCppProject/EmptyCppProject.vcxproj");

            await Assert.That(() => _uut!.GetInstalledPackages(path, includeTransitive))
                .Throws<MsBuildAbstractionException>()
                .WithMessage($"Please use the .net Framework version to analyze c++ projects (Project: {path})");
        }
#endif

        [Test]
        [Arguments("net9.0", false, new[] { "TinyCsvParser" })]
        [Arguments("net8.0", false, new[] { "Microsoft.Extensions.Logging.Abstractions" })]
        [Arguments("net8.0-browser", false, new[] { "Microsoft.Extensions.Logging.Abstractions" })]
        [Arguments("net9.0", true, new[] { "System.IO.Pipelines", "TinyCsvParser" })]
        [Arguments("net8.0", true, new[] { "Microsoft.Extensions.Logging.Abstractions", "Microsoft.Extensions.DependencyInjection.Abstractions", "System.Diagnostics.DiagnosticSource" })]
        [Arguments("net8.0-browser", true, new[] { "Microsoft.Extensions.Logging.Abstractions", "Microsoft.Extensions.DependencyInjection.Abstractions", "System.Diagnostics.DiagnosticSource" })]
        public async Task GetInstalledPackagesShould_OnlyReturn_PackagesPackagesReferencedByRequestedFramework(string framework, bool includeTransitive, string[] packages)
        {
            if (CannotRun())
            {
                return;
            }

            string path = Path.GetFullPath("../../../../targets/MultiTargetProjectWithDifferentDependencies/MultiTargetProjectWithDifferentDependencies.csproj");

            IEnumerable<PackageIdentity> result = _uut!.GetInstalledPackages(path, includeTransitive, framework).ReferencedPackages;

            await Assert.That(result.Select(p => p.Id)).IsEquivalentTo(packages);
        }
    }
}
