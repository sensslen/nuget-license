// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using NuGet.ProjectModel;
using NuGetUtility.Wrapper.NuGetWrapper.Frameworks;

namespace NuGetUtility.Wrapper.NuGetWrapper.ProjectModel
{
    internal class WrappedLockFileTarget(LockFile file, LockFileTarget target) : ILockFileTarget
    {
        public INuGetFramework TargetFramework => new WrappedNuGetFramework(target.TargetFramework);
        public string? TargetAlias => target.TargetAlias is { Length: > 0 } alias
            ? alias
            : file.PackageSpec.TargetFrameworks.FirstOrDefault(framework => framework.FrameworkName.Equals(target.TargetFramework))?.TargetAlias;
        public string? RuntimeIdentifier => target.RuntimeIdentifier;

        public IEnumerable<ILockFileTargetLibrary> Libraries => target.Libraries.Select(l => new WrappedLockFileTargetLibrary(l));

        public HashSet<string> GetSdkPublishExcludedPackages(HashSet<string> excludedRoots)
        {
            if (excludedRoots.Count == 0)
            {
                return excludedRoots;
            }

            var libraries = target.Libraries.ToLookup(library => library.Name, StringComparer.OrdinalIgnoreCase);
            string framework = target.Name.Split('/')[0];
            var topLevelDependencies = file.ProjectFileDependencyGroups
                .Where(group => group.FrameworkName.Length == 0 || group.FrameworkName == framework)
                .SelectMany(group => group.Dependencies)
                .Select(dependency => dependency.Split(' ')[0]);
            var pending = new Stack<string>(topLevelDependencies.Except(excludedRoots, StringComparer.OrdinalIgnoreCase));
            var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (pending.Count > 0)
            {
                string name = pending.Pop();
                LockFileTargetLibrary? library = libraries[name].FirstOrDefault();
                if (library is not null && included.Add(name))
                {
                    foreach (var dependency in library.Dependencies)
                    {
                        pending.Push(dependency.Id);
                    }
                }
            }

            return new HashSet<string>(
                libraries.Select(group => group.Key).OfType<string>().Where(name => excludedRoots.Contains(name) || !included.Contains(name)),
                StringComparer.OrdinalIgnoreCase);
        }
    }
}
