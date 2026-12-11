// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using System.Diagnostics.CodeAnalysis;
using Microsoft.Build.Evaluation;
using Microsoft.Build.Execution;

namespace NuGetUtility.Wrapper.MsBuildWrapper
{
    internal class ProjectWrapper(Project project) : IProject
    {
        private const string ProjectAssetsFile = "ProjectAssetsFile";
        private const string PackageReferenceItemType = "PackageReference";
        private const string TargetFrameworkProperty = "TargetFramework";
        private const string ComputePackageReferencePublish = "_ComputePackageReferencePublish";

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
                    .ToList();
            }
            finally
            {
                projectCollection.UnloadProject(targetProject);
            }
        }

        public bool TryGetSdkPublishExclusions(string targetFramework, string runtimeIdentifier, [NotNullWhen(true)] out HashSet<string>? packageIds)
        {
            packageIds = null;
            var properties = new Dictionary<string, string>(project.GlobalProperties, StringComparer.OrdinalIgnoreCase)
            {
                [TargetFrameworkProperty] = targetFramework,
                ["RuntimeIdentifier"] = runtimeIdentifier
            };

            using var projectCollection = new ProjectCollection();
            var instance = new ProjectInstance(project.FullPath, properties, project.ToolsVersion, projectCollection);
            if (!instance.Targets.ContainsKey(ComputePackageReferencePublish))
            {
                return false;
            }

            using var buildManager = new BuildManager();
            var parameters = new BuildParameters(projectCollection) { EnableNodeReuse = false };
            var request = new BuildRequestData(instance, [ComputePackageReferencePublish], null, BuildRequestDataFlags.ProvideProjectStateAfterBuild);
            BuildResult result = buildManager.Build(parameters, request);
            if (result.OverallResult != BuildResultCode.Success || result.ProjectStateAfterBuild is null)
            {
                throw new MsBuildAbstractionException($"Failed to compute SDK publish exclusions for {project.FullPath} ({instance.GetPropertyValue(TargetFrameworkProperty)}, {runtimeIdentifier}).");
            }

            packageIds = new HashSet<string>(
                result.ProjectStateAfterBuild.GetItems("_ExcludeFromPublishPackageReference").Select(item => item.EvaluatedInclude),
                StringComparer.OrdinalIgnoreCase);
            return true;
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
