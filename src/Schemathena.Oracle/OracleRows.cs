using System.Globalization;
using Oracle.ManagedDataAccess.Client;

namespace Schemathena.Oracle;

using Row = Dictionary<string, string>;

/// <summary>Lecture directe d'Oracle (driver managé, mode thin : aucun client Oracle à installer). Lecture seule.</summary>
public sealed class OracleRows : IRowSource
{
    private readonly OracleConnection _conn;
    public string ServerVersion => _conn.ServerVersion;

    public OracleRows(string user, string password, string connect)
    {
        var b = new OracleConnectionStringBuilder { UserID = user, Password = password, DataSource = connect };
        _conn = new OracleConnection(b.ConnectionString);
        _conn.Open();
    }

    public static readonly Dictionary<string, string> Sql = new()
    {
        ["tables"] = @"select t.table_name, c.comments as table_comment from all_tables t
            left join all_tab_comments c on c.owner = t.owner and c.table_name = t.table_name
            where t.owner = :o and t.table_name not like 'BIN$%' order by 1",
        ["columns"] = @"select c.table_name, c.column_name, c.data_type, c.data_length, c.char_length, c.char_used,
            c.data_precision, c.data_scale, c.nullable, c.column_id, m.comments as column_comment
            from all_tab_columns c join all_tables t on t.owner = c.owner and t.table_name = c.table_name
            left join all_col_comments m on m.owner = c.owner and m.table_name = c.table_name and m.column_name = c.column_name
            where c.owner = :o and c.table_name not like 'BIN$%' order by c.table_name, c.column_id",
        ["pk"] = @"select k.table_name, k.constraint_name, k.column_name, k.position from all_constraints c
            join all_cons_columns k on k.owner = c.owner and k.constraint_name = c.constraint_name
            where c.owner = :o and c.constraint_type = 'P' order by k.table_name, k.position",
        ["fk"] = @"select c.table_name as child_table, c.constraint_name, k.column_name as child_column, k.position,
            p.owner as parent_owner, p.table_name as parent_table, pk.column_name as parent_column, c.delete_rule
            from all_constraints c
            join all_cons_columns k on k.owner = c.owner and k.constraint_name = c.constraint_name
            join all_constraints p on p.owner = c.r_owner and p.constraint_name = c.r_constraint_name
            join all_cons_columns pk on pk.owner = p.owner and pk.constraint_name = p.constraint_name and pk.position = k.position
            where c.owner = :o and c.constraint_type = 'R' order by c.table_name, c.constraint_name, k.position",
        ["indexes"] = @"select i.table_name, i.index_name, i.uniqueness, ic.column_name, ic.column_position
            from all_indexes i join all_ind_columns ic on ic.index_owner = i.owner and ic.index_name = i.index_name
            where i.owner = :o and i.table_name not like 'BIN$%' order by i.table_name, i.index_name, ic.column_position",
    };

    public List<Row> Rows(string query, string owner)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = Sql[query];
        cmd.BindByName = true;
        cmd.Parameters.Add(new OracleParameter("o", owner));
        cmd.FetchSize = 4 * 1024 * 1024;
        using var r = cmd.ExecuteReader();
        var names = Enumerable.Range(0, r.FieldCount).Select(i => r.GetName(i).ToLowerInvariant()).ToArray();
        var list = new List<Row>();
        while (r.Read())
        {
            var row = new Row(names.Length);
            for (int i = 0; i < names.Length; i++)
                row[names[i]] = r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture) ?? "";
            list.Add(row);
        }
        return list;
    }

    public void Dispose() => _conn.Dispose();
}
