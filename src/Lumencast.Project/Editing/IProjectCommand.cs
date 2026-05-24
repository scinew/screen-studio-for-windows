using Lumencast.Project.Model;

namespace Lumencast.Project.Editing;

/// <summary>
/// Command pattern for undo/redo. Each user-facing edit becomes a command that knows how to
/// apply itself to a project and how to reverse it. Commands must capture enough state to undo
/// without re-reading the project.
/// </summary>
public interface IProjectCommand
{
    string Description { get; }
    void Apply(ProjectModel project);
    void Revert(ProjectModel project);
}
