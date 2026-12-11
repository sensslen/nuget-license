// Licensed to the project contributors.
// The license conditions are provided in the LICENSE file located in the project root

using NuGetUtility.Wrapper.NuGetWrapper.Frameworks;

namespace NuGetUtility.Wrapper.NuGetWrapper.ProjectModel
{
    public interface ITargetFrameworkInformation
    {
        INuGetFramework FrameworkName { get; }
        string? TargetAlias { get; }
        IEnumerable<ILibraryDependency> Dependencies { get; }
    }
}
