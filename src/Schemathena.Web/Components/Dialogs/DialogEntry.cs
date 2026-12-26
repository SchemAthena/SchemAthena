namespace Schemathena.Components.Dialogs;

/// <summary>Popup ouverte, donnée en cascade à son contenu.</summary>
public sealed class DialogEntry(Type component, Dictionary<string, object?> parameters, Action<DialogEntry> closed)
{
    private readonly TaskCompletionSource<object?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Type Component { get; } = component;
    public Dictionary<string, object?> Parameters { get; } = parameters;
    public Task<object?> Result => _result.Task;

    public void Close(object? result = null)
    {
        if (_result.TrySetResult(result)) closed(this);
    }
}
