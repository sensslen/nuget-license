// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Build.Evaluation;
using Microsoft.Build.Execution;
using Microsoft.Build.Framework;

namespace NuGetUtility.Wrapper.MsBuildWrapper
{
    internal class ProjectWrapper(Project project) : IProject
    {
        private const string ProjectAssetsFile = "ProjectAssetsFile";
        private const string PackageReferenceItemType = "PackageReference";
        private const string TargetFrameworkProperty = "TargetFramework";
        private const string ComputePackageReferencePublish = "_ComputePackageReferencePublish";
#if NET9_0_OR_GREATER
        private static readonly System.Threading.Lock s_publishBuildLock = new();
#else
        private static readonly object s_publishBuildLock = new();
#endif

        public bool TryGetAssetsPath([NotNullWhen(true)] out string assetsFile)
        {
            assetsFile = project.GetPropertyValue(ProjectAssetsFile);
            if (string.IsNullOrEmpty(assetsFile))
            {
                return false;
            }

            if (!File.Exists(assetsFile))
            {
                throw new MsBuildAbstractionException(
                    $"Failed to get the project assets file for project {project.FullPath} ({assetsFile})");
            }

            return true;
        }

        public IEnumerable<string> GetEvaluatedIncludes()
        {
            return project.AllEvaluatedItems.Select(projectItem => projectItem.EvaluatedInclude);
        }

        public IEnumerable<PackageReferenceMetadata> GetPackageReferences()
        {
            return project.GetItems(PackageReferenceItemType)
                .Select(item => new PackageReferenceMetadata(item.EvaluatedInclude, CreateMetadata(item)));
        }

        public IEnumerable<PackageReferenceMetadata> GetPackageReferencesForTarget(string targetFramework)
        {
            // Re-evaluate the project for a specific target framework to read conditional references.
            Dictionary<string, string> properties = new(project.GlobalProperties, StringComparer.OrdinalIgnoreCase)
            {
                [TargetFrameworkProperty] = targetFramework
            };

            using ProjectCollection projectCollection = new();
            Project targetProject = new(project.FullPath, properties, project.ToolsVersion, projectCollection);
            try
            {
                return targetProject.GetItems(PackageReferenceItemType)
                    .Select(item => new PackageReferenceMetadata(item.EvaluatedInclude, CreateMetadata(item)))
                    .ToArray();
            }
            finally
            {
                projectCollection.UnloadProject(targetProject);
            }
        }

        public bool TryGetSdkPublishExclusions(string targetFramework, string? runtimeIdentifier, [NotNullWhen(true)] out HashSet<string>? packageIds)
        {
            packageIds = null;
            var properties = new Dictionary<string, string>(project.GlobalProperties, StringComparer.OrdinalIgnoreCase)
            {
                [TargetFrameworkProperty] = targetFramework
            };
            if (runtimeIdentifier is { Length: > 0 })
            {
                properties["RuntimeIdentifier"] = runtimeIdentifier;
            }

            using var projectCollection = new ProjectCollection();
            var instance = new ProjectInstance(project.FullPath, properties, project.ToolsVersion, projectCollection);
            if (!instance.Targets.ContainsKey(ComputePackageReferencePublish))
            {
                return false;
            }

            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows) &&
                string.Equals(instance.GetPropertyValue("TargetPlatformIdentifier"), "Windows", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(instance.GetPropertyValue("EnableWindowsTargeting"), "true", StringComparison.OrdinalIgnoreCase))
            {
                properties["EnableWindowsTargeting"] = "true";
                instance = new ProjectInstance(project.FullPath, properties, project.ToolsVersion, projectCollection);
            }

            var logger = new BuildErrorLogger();
            var parameters = new BuildParameters(projectCollection) { EnableNodeReuse = false, Loggers = [logger] };
            string[] targets = instance.Targets.ContainsKey("CollectPackageReferences")
                ? ["CollectPackageReferences", ComputePackageReferencePublish]
                : [ComputePackageReferencePublish];
            var request = new BuildRequestData(instance, targets, null, BuildRequestDataFlags.ProvideProjectStateAfterBuild);
            BuildResult result;
            lock (s_publishBuildLock)
            {
                result = BuildManager.DefaultBuildManager.Build(parameters, request);
            }
            if (result.OverallResult != BuildResultCode.Success || result.ProjectStateAfterBuild is null)
            {
                string message = $"Failed to compute SDK publish exclusions for {project.FullPath} ({targetFramework}, {instance.GetPropertyValue("RuntimeIdentifier")}).";
                if (result.Exception is { } exception)
                {
                    throw new MsBuildAbstractionException(message, exception);
                }

                throw new MsBuildAbstractionException(string.Join(Environment.NewLine, new[] { message }.Concat(logger.Errors)));
            }

            packageIds = new HashSet<string>(
                result.ProjectStateAfterBuild.GetItems("_ExcludeFromPublishPackageReference").Select(item => item.EvaluatedInclude),
                StringComparer.OrdinalIgnoreCase);
            return true;
        }

        private sealed class BuildErrorLogger : ILogger
        {
            public List<string> Errors { get; } = [];
            public LoggerVerbosity Verbosity { get; set; } = LoggerVerbosity.Quiet;
            public string? Parameters { get; set; }

            public void Initialize(IEventSource eventSource) =>
                eventSource.ErrorRaised += (_, error) => Errors.Add($"{error.Code} {error.Message}");

            public void Shutdown() { }
        }

        public string FullPath => project.FullPath;

        private static IReadOnlyDictionary<string, string> CreateMetadata(ProjectItem item)
        {
            Dictionary<string, string> metadata = new(StringComparer.OrdinalIgnoreCase);
            foreach (ProjectMetadata projectMetadata in item.Metadata)
            {
                metadata[projectMetadata.Name] = projectMetadata.EvaluatedValue;
            }

            return metadata;
        }
    }
}
