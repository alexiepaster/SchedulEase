using MySql.Data.MySqlClient;

namespace SchedulEase.Data;

/// <summary>Single place for the MySQL connection. Change the values here if your setup is different.</summary>
public static class Db
{
    // XAMPP default: user "root", empty password. Put your MySQL password after Pwd= if you set one.
    public const string ConnectionString =
        "Server=localhost;Port=3306;Database=schedulease_db;Uid=root;Pwd=;";

    public static MySqlConnection Open()
    {
        var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        return conn;
    }

    /// <summary>Runs a SELECT and maps every row with <paramref name="map"/>.</summary>
    public static List<T> Query<T>(string sql, Func<MySqlDataReader, T> map, params (string Name, object Value)[] args)
    {
        using var conn = Open();
        using var cmd = new MySqlCommand(sql, conn);
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);

        var list = new List<T>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(map(r));
        return list;
    }
}

