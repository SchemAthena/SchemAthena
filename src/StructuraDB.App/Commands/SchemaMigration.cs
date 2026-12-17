using StructuraDB.Core;

namespace StructuraDB.App.Commands;

/// <summary>Applique au modèle existant les correspondances de noms de schéma (document « schema-names »).</summary>
internal static class SchemaMigration
{
    public static int Run(ModelStore store)
    {
        int moved = 0, fks = 0;
        store.Batch(() =>
        {
            foreach (var t in store.Tables.ToList())
            {
                var changed = false;
                foreach (var fk in t.ForeignKeys)
                {
                    var parent = SchemaNames.Normalize(fk.ParentSchema);
                    if (parent != fk.ParentSchema) { fk.ParentSchema = parent; fks++; changed = true; }
                }
                var schema = SchemaNames.Normalize(t.Schema);
                if (schema != t.Schema)
                {
                    var (from, to) = (t.Id, schema + "." + t.Code);
                    if (store.Table(to) is { } other && other != t)
                        Console.WriteLine($"  ⚠ {from} conservée : {to} existe déjà.");
                    else
                    {
                        store.RemoveTable(from);
                        t.Schema = schema;
                        TableEditing.Retarget(store, from, to);
                        moved++; changed = true;
                    }
                }
                if (changed) store.SaveTable(t);
            }
        });
        Console.WriteLine($"{moved} tables déplacées, {fks} clés étrangères corrigées.");
        return 0;
    }
}
