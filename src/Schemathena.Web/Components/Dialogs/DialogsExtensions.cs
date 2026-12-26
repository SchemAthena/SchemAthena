namespace Schemathena.Components.Dialogs;

public static class DialogsExtensions
{
    /// <summary>Question à confirmer ; danger : l'action supprime ou remplace.</summary>
    public static Task<bool> Confirm(this IDialogs dialogs, string title, string text, string? ok = null, bool danger = false) =>
        dialogs.Show<ConfirmDialog, bool>(new() { ["Title"] = title, ["Text"] = text, ["Ok"] = ok ?? Core.Texts.Tr("common.confirm"), ["Danger"] = danger });

    /// <summary>Message sans choix.</summary>
    public static Task Inform(this IDialogs dialogs, string title, string text = "") =>
        dialogs.Show<ConfirmDialog, bool>(new() { ["Title"] = title, ["Text"] = text, ["Ok"] = "OK", ["Cancel"] = false });
}
