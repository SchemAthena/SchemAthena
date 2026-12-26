using Schemathena.Core;

namespace Schemathena.Components.Dialogs;

/// <summary>Saisie et suppression des tables par popup, communes à l'éditeur et à l'administration.</summary>
public class TableDialogs(IDialogs dialogs, ModelStore store)
{
    /// <summary>Identifiant enregistré, ou null si annulé. id null : création.</summary>
    public Task<string?> Edit(string? id, string? schema = null) => dialogs.Show<TableDialog, string>(new() { ["Id"] = id, ["Schema"] = schema });

    public async Task<bool> Delete(string id)
    {
        static string List(List<string> names) => string.Join(", ", names.Take(8)) + (names.Count > 8 ? $" … ({names.Count})" : "");
        var diagrams = store.DiagramsOf(id).Select(d => d.Code).ToList();
        var children = store.ReferencedBy(id).Select(x => x.Child.Id).Distinct().ToList();
        var text = (diagrams.Count > 0 ? Texts.Tr("manage.deleteFromDiagrams", List(diagrams)) + " " : "")
            + (children.Count > 0 ? Texts.Tr("manage.deleteFks", List(children)) + " " : "") + Texts.Tr("manage.deleteFinal");
        if (!await dialogs.Confirm(Texts.Tr("manage.deleteTableTitle", id), text, Texts.Tr("common.delete"), danger: true)) return false;
        TableEditing.Delete(store, id);
        return true;
    }
}
