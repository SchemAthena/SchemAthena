using System.Text.Json;
using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>Création, enregistrement, renommage et suppression d'un diagramme (l'équivalent de TableEditing).</summary>
public static class DiagramEditing
{
    // lettres (accents compris), chiffres, espace, . _ -
    private static readonly Regex Code = new(@"^[\p{L}\p{N}][\p{L}\p{N} ._-]{0,79}$");

    private static void Check(string code)
    {
        if (!Code.IsMatch(code)) throw new ArgumentException(Texts.Tr("err.invalidCode"));
    }

    private static DiagramDef Existing(ModelStore store, string code) =>
        store.Diagram(code) ?? throw new ArgumentException(Texts.Tr("diagram.notFound", code));

    /// <summary>Copie indépendante : le modèle en mémoire ne doit changer qu'à l'enregistrement.</summary>
    public static DiagramDef Clone(DiagramDef d) => JsonSerializer.Deserialize<DiagramDef>(JsonSerializer.Serialize(d, ModelStore.Json), ModelStore.Json)!;

    /// <summary>Enregistre un diagramme, nouveau ou existant (dont la casse du code est gardée).</summary>
    /// <exception cref="ArgumentException">Code invalide.</exception>
    public static void Save(ModelStore store, string code, DiagramDef d)
    {
        Check(code);
        d.Code = store.Diagram(code)?.Code ?? code;
        store.SaveDiagram(d);
    }

    /// <exception cref="ArgumentException">Code invalide ou déjà pris.</exception>
    public static void Create(ModelStore store, DiagramDef d)
    {
        Check(d.Code);
        if (store.Diagram(d.Code) is { } other) throw new ArgumentException(Texts.Tr("err.diagramExists", other.Code));
        store.SaveDiagram(d);
    }

    /// <exception cref="ArgumentException">Diagramme absent, nouveau code invalide ou déjà pris.</exception>
    public static void Rename(ModelStore store, string code, string to)
    {
        var d = Existing(store, code);
        Check(to);
        if (!code.Equals(to, StringComparison.OrdinalIgnoreCase) && store.Diagram(to) != null) throw new ArgumentException(Texts.Tr("err.diagramExists", to));
        store.RenameDiagram(d.Code, to);
    }

    /// <exception cref="ArgumentException">Diagramme absent.</exception>
    public static void Delete(ModelStore store, string code) => store.DeleteDiagram(Existing(store, code).Code);
}
