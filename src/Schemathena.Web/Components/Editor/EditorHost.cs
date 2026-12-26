using System.Text.Json;
using Microsoft.JSInterop;
using Schemathena.Components.Dialogs;
using Schemathena.Core;

namespace Schemathena.Components.Editor;

/// <summary>
/// Ce que le canevas (editor.js) demande au serveur par popup : choix de tables, saisies, versions, confirmations.
/// Le dessin en cours reste dans le navigateur ; chaque réponse lui dit seulement ce qui a été choisi ou enregistré.
/// </summary>
public class EditorHost(IDialogs dialogs, TableDialogs tables, DiagramDialogs diagrams)
{
    // un échec prévu arrive au script avec son message ; les autres exceptions gardent le comportement de Blazor
    private static async Task<T> Run<T>(Func<Task<T>> action)
    {
        try { return await action(); }
        catch (Exception e) when (Expected.Is(e)) { throw new JSException(e.Message); }
    }

    [JSInvokable] public Task<bool> Confirm(string title, string text, string ok, bool danger) => dialogs.Confirm(title, text, ok, danger);

    [JSInvokable] public Task<string?> EditTable(string? id) => Run(() => tables.Edit(id));
    [JSInvokable] public Task<bool> DeleteTable(string id) => Run(() => tables.Delete(id));

    /// <param name="present">Tables déjà dans le diagramme.</param>
    [JSInvokable]
    public async Task<TablePick?> AddTables(string[] present)
    {
        var pick = await dialogs.Show<AddTablesDialog, AddTablesResult>(new() { ["Present"] = present.ToHashSet(StringComparer.OrdinalIgnoreCase) });
        if (pick == null) return null;
        if (!pick.NewTable) return new(pick.Ids);
        return await Run(() => tables.Edit(null, pick.Schema)) is { } id ? new([id], id) : null;
    }

    [JSInvokable]
    public async Task<TablePick?> RelatedTables(string[] from, string[] present) =>
        await dialogs.Show<RelatedTablesDialog, List<string>>(new() { ["From"] = from, ["Present"] = present.ToHashSet(StringComparer.OrdinalIgnoreCase) }) is { } ids ? new(ids) : null;

    [JSInvokable] public Task<string?> NewDiagram(string? category) => Run(() => diagrams.Create(category));
    [JSInvokable] public Task<string?> CopyDiagram(string json) => Run(() => diagrams.Copy(JsonSerializer.Deserialize<DiagramDef>(json, ModelStore.Json)!));
    [JSInvokable] public Task<string?> RenameDiagram(string code) => Run(() => diagrams.Rename(code));
    [JSInvokable] public Task<bool> DeleteDiagram(string code) => Run(() => diagrams.Delete(code));

    /// <param name="canvas">Rappel du script, dont saveIfDirty enregistre le diagramme avant d'en faire une version.</param>
    [JSInvokable]
    public Task<VersionRestore?> Versions(string code, IJSObjectReference canvas) =>
        dialogs.Show<DiagramVersionsDialog, VersionRestore>(new() { ["Code"] = code, ["Save"] = () => canvas.InvokeVoidAsync("saveIfDirty").AsTask() });
}
