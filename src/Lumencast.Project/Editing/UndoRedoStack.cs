using Lumencast.Project.Model;

namespace Lumencast.Project.Editing;

public sealed class UndoRedoStack
{
    private readonly Stack<IProjectCommand> _undo = new();
    private readonly Stack<IProjectCommand> _redo = new();
    private readonly int _capacity;

    public UndoRedoStack(int capacity = 200) => _capacity = capacity;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public event Action? Changed;

    public void Execute(IProjectCommand cmd, ProjectModel project)
    {
        cmd.Apply(project);
        _undo.Push(cmd);
        _redo.Clear();
        TrimToCapacity();
        Changed?.Invoke();
    }

    public bool Undo(ProjectModel project)
    {
        if (!_undo.TryPop(out var cmd)) return false;
        cmd.Revert(project);
        _redo.Push(cmd);
        Changed?.Invoke();
        return true;
    }

    public bool Redo(ProjectModel project)
    {
        if (!_redo.TryPop(out var cmd)) return false;
        cmd.Apply(project);
        _undo.Push(cmd);
        Changed?.Invoke();
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke();
    }

    private void TrimToCapacity()
    {
        if (_undo.Count <= _capacity) return;
        // Stack<T> has no trim-from-bottom; rebuild.
        var kept = _undo.Take(_capacity).Reverse().ToArray();
        _undo.Clear();
        foreach (var c in kept) _undo.Push(c);
    }
}
