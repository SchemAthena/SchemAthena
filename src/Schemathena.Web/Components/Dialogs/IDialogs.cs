using Microsoft.AspNetCore.Components;

namespace Schemathena.Components.Dialogs;

/// <summary>Ouvre une popup et attend sa réponse.</summary>
public interface IDialogs
{
    /// <summary>Affiche le composant TDialog avec ces paramètres ; rend ce qu'il passe à DialogEntry.Close, ou default s'il est annulé.</summary>
    Task<TResult?> Show<TDialog, TResult>(Dictionary<string, object?> parameters) where TDialog : IComponent;
}
