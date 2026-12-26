namespace Schemathena.Oracle;

using Row = Dictionary<string, string>;

/// <summary>Source des lignes du catalogue Oracle (une requête = une liste de lignes, clés en minuscules).</summary>
public interface IRowSource : IDisposable
{
    List<Row> Rows(string query, string owner);
}
