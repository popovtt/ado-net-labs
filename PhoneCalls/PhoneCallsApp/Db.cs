using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace PhoneCallsApp;

/// <summary>Доступ до бази даних через ADO.NET (SqlConnection / SqlCommand / SqlDataAdapter).</summary>
internal static class Db
{
    private const string Server = @"(localdb)\MSSQLLocalDB";
    private const string DatabaseName = "PhoneCalls";

    private static string ConnectionString(string database) =>
        new SqlConnectionStringBuilder
        {
            DataSource = Server,
            InitialCatalog = database,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
        }.ConnectionString;

    /// <summary>Чи існує база PhoneCalls на сервері.</summary>
    public static bool Exists()
    {
        using var conn = new SqlConnection(ConnectionString("master"));
        conn.Open();
        using var cmd = new SqlCommand("SELECT DB_ID(@name)", conn);
        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = DatabaseName;
        return cmd.ExecuteScalar() is not DBNull;
    }

    /// <summary>Створює (або перестворює) базу, виконуючи SQL-скрипт пакетами, розділеними GO.</summary>
    public static void Recreate()
    {
        SqlConnection.ClearAllPools();

        var path = Path.Combine(AppContext.BaseDirectory, "Database", "PhoneCalls.sql");
        var script = File.ReadAllText(path);
        var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        using var conn = new SqlConnection(ConnectionString("master"));
        conn.Open();
        foreach (var batch in batches.Where(b => !string.IsNullOrWhiteSpace(b)))
        {
            using var cmd = new SqlCommand(batch, conn) { CommandTimeout = 120 };
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Виконує SELECT і повертає результат як DataTable.</summary>
    public static DataTable Query(string sql, params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(ConnectionString(DatabaseName));
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(cmd);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }
}
