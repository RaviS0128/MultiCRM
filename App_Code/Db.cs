using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

public static class Db
{
    public static SqlConnection Open()
    {
        var c = new SqlConnection(ConfigurationManager.ConnectionStrings["Crm"].ConnectionString);
        c.Open();
        // Tell SQL Server which company this connection works for. Row-level security then hides every other company's rows,
        // and read_only stops later SQL on the same connection from changing it. With no company selected nothing is visible.
        var tenant = Tenancy.Current;
        if (tenant.HasValue)
            using (var cmd = new SqlCommand("EXEC sp_set_session_context @key=N'TenantId', @value=@v, @read_only=1", c))
            {
                cmd.Parameters.AddWithValue("@v", tenant.Value);
                cmd.ExecuteNonQuery();
            }
        return c;
    }

    // Parameters in pairs: "@Name", value, "@Id", 5
    public static SqlCommand Command(SqlConnection c, SqlTransaction t, string sql, params object[] p)
    {
        var cmd = new SqlCommand(sql, c, t);
        for (int i = 0; i < p.Length; i += 2)
            cmd.Parameters.AddWithValue((string)p[i], p[i + 1] ?? DBNull.Value);
        return cmd;
    }

    public static DataTable Query(string sql, params object[] p)
    {
        using (var c = Open())
        using (var cmd = Command(c, null, sql, p))
        using (var a = new SqlDataAdapter(cmd))
        {
            var t = new DataTable();
            a.Fill(t);
            return t;
        }
    }

    public static DataRow Row(string sql, params object[] p)
    {
        var t = Query(sql, p);
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    public static int Execute(string sql, params object[] p)
    {
        using (var c = Open())
        using (var cmd = Command(c, null, sql, p))
            return cmd.ExecuteNonQuery();
    }

    public static object Scalar(string sql, params object[] p)
    {
        using (var c = Open())
        using (var cmd = Command(c, null, sql, p))
            return cmd.ExecuteScalar();
    }
}
