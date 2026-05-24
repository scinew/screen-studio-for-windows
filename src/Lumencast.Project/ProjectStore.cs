using Lumencast.Project.Editing;
using Lumencast.Project.IO;
using Lumencast.Project.Model;

namespace Lumencast.Project;

/// <summary>
/// Mutable wrapper around <see cref="ProjectModel"/> with undo/redo and autosave wired in.
/// The project is mutated only via <see cref="Execute"/>; direct mutation bypasses undo/redo.
/// </summary>
public sealed class ProjectStore : IAsyncDisposable
{
    public ProjectModel Project { get; }
    public string ProjectDirectory { get; }
    public string ProjectJsonPath => Path.Combine(ProjectDirectory, "project.json");

    public UndoRedoStack History { get; } = new();
    public AutosaveService Autosave { get; }

    public event Action? ProjectChanged;

    private ProjectStore(ProjectModel project, string projectDirectory)
    {
        Project = project;
        ProjectDirectory = projectDirectory;
        Autosave = new AutosaveService(() => Project, ProjectJsonPath);
        History.Changed += () =>
        {
            ProjectChanged?.Invoke();
            Autosave.MarkDirty();
        };
    }

    public static ProjectStore CreateNew(string projectDirectory, string? name = null)
    {
        Directory.CreateDirectory(projectDirectory);
        var p = new ProjectModel
        {
            Name = name ?? "Untitled recording",
        };
        ProjectSerializer.SaveAtomic(p, Path.Combine(projectDirectory, "project.json"));
        return new ProjectStore(p, projectDirectory);
    }

    public static ProjectStore Load(string projectDirectory)
    {
        var path = Path.Combine(projectDirectory, "project.json");
        var p = ProjectSerializer.Load(path);
        return new ProjectStore(p, projectDirectory);
    }

    public void Execute(IProjectCommand cmd) => History.Execute(cmd, Project);
    public bool Undo() => History.Undo(Project);
    public bool Redo() => History.Redo(Project);

    public async ValueTask DisposeAsync()
    {
        await Autosave.DisposeAsync().ConfigureAwait(false);
    }
}
