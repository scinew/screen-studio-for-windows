using Lumencast.Project.Model;

namespace Lumencast.Project.Editing;

public sealed class SetCompositionFieldCommand<T> : IProjectCommand
{
    private readonly Func<CompositionSettings, T> _getter;
    private readonly Action<CompositionSettings, T> _setter;
    private readonly T _newValue;
    private T _oldValue = default!;

    public SetCompositionFieldCommand(string field, Func<CompositionSettings, T> getter, Action<CompositionSettings, T> setter, T newValue)
    {
        Description = $"Change {field}";
        _getter = getter;
        _setter = setter;
        _newValue = newValue;
    }

    public string Description { get; }

    public void Apply(ProjectModel project)
    {
        _oldValue = _getter(project.Composition);
        _setter(project.Composition, _newValue);
    }

    public void Revert(ProjectModel project) => _setter(project.Composition, _oldValue);
}

public sealed class AddManualKeyframeCommand : IProjectCommand
{
    private readonly ManualKeyframeOverride _kf;
    public AddManualKeyframeCommand(ManualKeyframeOverride kf) => _kf = kf;
    public string Description => "Add manual keyframe";
    public void Apply(ProjectModel project) => project.ManualKeyframes.Add(_kf);
    public void Revert(ProjectModel project) => project.ManualKeyframes.Remove(_kf);
}

public sealed class RemoveManualKeyframeCommand : IProjectCommand
{
    private readonly ManualKeyframeOverride _kf;
    private int _index;
    public RemoveManualKeyframeCommand(ManualKeyframeOverride kf) => _kf = kf;
    public string Description => "Remove manual keyframe";
    public void Apply(ProjectModel project)
    {
        _index = project.ManualKeyframes.IndexOf(_kf);
        if (_index >= 0) project.ManualKeyframes.RemoveAt(_index);
    }
    public void Revert(ProjectModel project)
    {
        if (_index >= 0) project.ManualKeyframes.Insert(_index, _kf);
    }
}

public sealed class SetTrimCommand : IProjectCommand
{
    private readonly TrimRange _range;
    private List<TrimRange>? _previous;
    public SetTrimCommand(TrimRange range) => _range = range;
    public string Description => "Set trim";
    public void Apply(ProjectModel project)
    {
        _previous = new List<TrimRange>(project.Trims);
        project.Trims.Clear();
        project.Trims.Add(_range);
    }
    public void Revert(ProjectModel project)
    {
        project.Trims.Clear();
        if (_previous != null) project.Trims.AddRange(_previous);
    }
}
