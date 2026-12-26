using Schemathena.Core;

namespace Schemathena.Components.Dialogs;

/// <summary>Création, propriétés, renommage et suppression des diagrammes par popup, communs à l'éditeur et à l'administration.</summary>
public class DiagramDialogs(IDialogs dialogs, ModelStore store)
{
    private Task<string?> Show(string title, DiagramDef d, bool isNew) => dialogs.Show<DiagramDialog, string>(new() { ["Title"] = title, ["Diagram"] = d, ["New"] = isNew });

    /// <summary>Code du diagramme créé, ou null si annulé.</summary>
    public Task<string?> Create(string? category = null) => Show(Texts.Tr("common.newDiagram"), new() { Category = category, View = new() }, true);

    /// <summary>Copie d'un diagramme (qui peut avoir des modifications non enregistrées).</summary>
    public Task<string?> Copy(DiagramDef source)
    {
        var copy = DiagramEditing.Clone(source);
        copy.Code += Texts.Tr("editor.copySuffix");
        return Show(Texts.Tr("editor.duplicateDiagram"), copy, true);
    }

    public Task<string?> Properties(DiagramDef d) => Show(Texts.Tr("admin.diagramTitle", d.Code), DiagramEditing.Clone(d), false);

    /// <summary>Nouveau code, ou null s'il n'a pas changé.</summary>
    public Task<string?> Rename(string code) => dialogs.Show<RenameDiagramDialog, string>(new() { ["Code"] = code });

    public async Task<bool> Delete(string code)
    {
        if (!await dialogs.Confirm(Texts.Tr("manage.deleteDiagramTitle", code), Texts.Tr("manage.deleteDiagramText"), Texts.Tr("common.delete"), danger: true)) return false;
        DiagramEditing.Delete(store, code);
        return true;
    }
}
