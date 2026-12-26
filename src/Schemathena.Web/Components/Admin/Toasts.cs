namespace Schemathena.Components.Admin;

/// <summary>Message bref en bas de page.</summary>
public class Toasts
{
    public string Message { get; private set; } = "";
    public bool Error { get; private set; }
    public event Action? Changed;

    public void Show(string message, bool error = false) { (Message, Error) = (message, error); Changed?.Invoke(); }

    /// <summary>Exécute une action ; un échec prévu s'affiche au lieu d'interrompre la page.</summary>
    public async Task Try(Func<Task> action)
    {
        try { await action(); }
        catch (Exception e) when (Expected.Is(e)) { Show(e.Message, true); }
    }
}
