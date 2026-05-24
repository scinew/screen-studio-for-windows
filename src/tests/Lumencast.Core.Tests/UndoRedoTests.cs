using Lumencast.Project.Editing;
using Lumencast.Project.Model;
using Xunit;

namespace Lumencast.Core.Tests;

public class UndoRedoTests
{
    [Fact]
    public void ExecuteThenUndoRevertsField()
    {
        var p = new ProjectModel();
        var history = new UndoRedoStack();
        history.Execute(new SetCompositionFieldCommand<double>(
            "Padding", c => c.PaddingPct, (c, v) => c.PaddingPct = v, 0.12), p);
        Assert.Equal(0.12, p.Composition.PaddingPct);
        Assert.True(history.Undo(p));
        Assert.NotEqual(0.12, p.Composition.PaddingPct);
    }

    [Fact]
    public void RedoReplaysCommand()
    {
        var p = new ProjectModel();
        var history = new UndoRedoStack();
        history.Execute(new SetCompositionFieldCommand<double>(
            "Padding", c => c.PaddingPct, (c, v) => c.PaddingPct = v, 0.20), p);
        history.Undo(p);
        Assert.True(history.Redo(p));
        Assert.Equal(0.20, p.Composition.PaddingPct);
    }

    [Fact]
    public void NewCommandClearsRedoStack()
    {
        var p = new ProjectModel();
        var history = new UndoRedoStack();
        history.Execute(new SetCompositionFieldCommand<double>("A", c => c.PaddingPct, (c, v) => c.PaddingPct = v, 0.1), p);
        history.Undo(p);
        history.Execute(new SetCompositionFieldCommand<double>("B", c => c.PaddingPct, (c, v) => c.PaddingPct = v, 0.2), p);
        Assert.False(history.CanRedo);
    }
}
