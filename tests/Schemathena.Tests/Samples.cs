using Schemathena.Core;

// SchemaNames et Conventions sont des réglages globaux, rechargés à chaque ouverture d'un ModelStore
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Schemathena.Tests;

internal static class Samples
{
    public static FolderDocumentStore DemoFolder => new(Path.Combine(AppContext.BaseDirectory, "demo-model"));

    public static ModelStore Demo()
    {
        var store = new ModelStore(new MemoryDocumentStore());
        store.Import(DemoFolder, replace: true);
        return store;
    }

    public static ModelStore Empty(string? schemaNames = null, string? conventions = null)
    {
        var docs = new MemoryDocumentStore();
        if (schemaNames != null) docs.Put(Collections.Settings, SchemaNames.Setting, schemaNames);
        if (conventions != null) docs.Put(Collections.Settings, Conventions.Setting, conventions);
        return new ModelStore(docs);
    }

    public static TableDef Table(string schema, string code, params string[] columns) => new()
    {
        Schema = schema,
        Code = code,
        Columns = columns.Select(c => new ColumnDef { Code = c, Type = "NUMBER" }).ToList(),
    };
}
