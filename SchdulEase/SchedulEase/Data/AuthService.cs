using MySql.Data.MySqlClient;

namespace SchedulEase.Data;

/// <summary>
/// School accounts already exist in the users table, so there is NO sign-up.
/// Add or remove accounts directly in SQLyog.
/// </summary>
public static class AuthService
{
    const string DemoPassword = "SchedulEase2026";

    public static User Login(UserRole role, string id, string password)
    {
        // BINARY makes the password check case-sensitive (MySQL is case-insensitive by default).
        const string sql = @"
            SELECT user_id, name
            FROM users
            WHERE user_id = @id AND BINARY password = @pw AND role = @role
            LIMIT 1";

        using var conn = Db.Open();
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", (id ?? "").Trim());
        cmd.Parameters.AddWithValue("@pw", password ?? "");
        cmd.Parameters.AddWithValue("@role", role.ToString());

        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;

        string userId = r.GetString("user_id");
        string name = r.GetString("name");

        return role == UserRole.Teacher
            ? new Teacher { Id = userId, Name = name, Password = password }
            : new Student { Id = userId, Name = name, Password = password };
    }

    /// <summary>Shown under the login form so you can test quickly. Delete it for production.</summary>
    public static string DemoHint(UserRole role)
        => role == UserRole.Teacher ? $"Demo: T-2026-041 / {DemoPassword}" : $"Demo: 2025-10482 / {DemoPassword}";
}
