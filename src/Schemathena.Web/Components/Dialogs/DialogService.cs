using Microsoft.AspNetCore.Components;

namespace Schemathena.Components.Dialogs;

/// <summary>Popups ouvertes du visiteur, de la plus ancienne à la plus récente ; DialogHost les dessine.</summary>
public sealed class DialogService : IDialogs
{
    private readonly List<DialogEntry> _open = [];
    public IReadOnlyList<DialogEntry> Open => _open;
    public event Action? Changed;

    public async Task<TResult?> Show<TDialog, TResult>(Dictionary<string, object?> parameters) where TDialog : IComponent
    {
        var entry = new DialogEntry(typeof(TDialog), parameters, e => { _open.Remove(e); Changed?.Invoke(); });
        _open.Add(entry);
        Changed?.Invoke();
        return await entry.Result is TResult r ? r : default;
    }
}
