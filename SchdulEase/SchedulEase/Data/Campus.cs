using MySql.Data.MySqlClient;

namespace SchedulEase.Data;

/// <summary>Buildings, classrooms and class sessions, now stored in MySQL (schedulease_db).</summary>
public static class Campus
{
    // ---------- Lists (read from the database every time, so the UI always sees fresh data) ----------
    public static List<Building> Buildings => Db.Query(
        "SELECT building_id, name FROM buildings ORDER BY building_id",
        MapBuilding);

    public static List<Classroom> Rooms => Db.Query(
        "SELECT room_id, building_id, name, capacity, equipment, status FROM classrooms ORDER BY building_id, name",
        MapRoom);

    /// <summary>Active sessions only (end_time IS NULL).</summary>
    public static List<ClassSession> Sessions => Db.Query(
        SessionSql + " WHERE s.end_time IS NULL ORDER BY s.start_time",
        MapSession);

    const string SessionSql = @"
        SELECT s.class_code, s.subject, s.section, s.duration_minutes, s.start_time,
               s.room_id, s.teacher_id, u.name AS teacher_name
        FROM class_sessions s
        JOIN users u ON u.user_id = s.teacher_id";

    // ---------- Row mappers ----------
    static Building MapBuilding(MySqlDataReader r) => new Building
    {
        Id = r.GetInt32("building_id"),
        Name = r.GetString("name"),
    };

    static Classroom MapRoom(MySqlDataReader r) => new Classroom
    {
        Id = r.GetString("room_id"),
        BuildingId = r.GetInt32("building_id"),
        Name = r.GetString("name"),
        Capacity = r.GetInt32("capacity"),
        Equipment = r.GetString("equipment"),
        Status = Enum.Parse<RoomStatus>(r.GetString("status")),
    };

    static ClassSession MapSession(MySqlDataReader r) => new ClassSession
    {
        ClassCode = r.GetString("class_code"),
        Subject = r.GetString("subject"),
        Section = r.GetString("section"),
        DurationMinutes = r.GetInt32("duration_minutes"),
        StartTime = r.GetDateTime("start_time"),
        RoomId = r.GetString("room_id"),
        TeacherId = r.GetString("teacher_id"),
        TeacherName = r.GetString("teacher_name"),
    };

    // ---------- Queries ----------
    public static Building FindBuilding(int id) =>
        Db.Query("SELECT building_id, name FROM buildings WHERE building_id = @id",
                 MapBuilding, ("@id", id)).First();

    public static Classroom FindRoom(string id) =>
        Db.Query("SELECT room_id, building_id, name, capacity, equipment, status FROM classrooms WHERE room_id = @id",
                 MapRoom, ("@id", id)).First();

    public static ClassSession SessionOfRoom(string roomId) =>
        Db.Query(SessionSql + " WHERE s.room_id = @id AND s.end_time IS NULL LIMIT 1",
                 MapSession, ("@id", roomId)).FirstOrDefault();

    public static ClassSession SessionOfTeacher(string teacherId) =>
        Db.Query(SessionSql + " WHERE s.teacher_id = @id AND s.end_time IS NULL LIMIT 1",
                 MapSession, ("@id", teacherId)).FirstOrDefault();

    /// <summary>buildingId = 0 means the whole campus.</summary>
    public static (int Total, int Available, int Occupied, int Reserved) Stats(int buildingId = 0)
    {
        const string sql = @"
            SELECT COUNT(*),
                   COALESCE(SUM(status = 'Available'), 0),
                   COALESCE(SUM(status = 'Occupied'), 0),
                   COALESCE(SUM(status = 'Reserved'), 0)
            FROM classrooms
            WHERE @b = 0 OR building_id = @b";

        using var conn = Db.Open();
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@b", buildingId);
        using var r = cmd.ExecuteReader();
        r.Read();
        return (Convert.ToInt32(r.GetValue(0)), Convert.ToInt32(r.GetValue(1)),
                Convert.ToInt32(r.GetValue(2)), Convert.ToInt32(r.GetValue(3)));
    }

    // ---------- Commands (return an error message, or null when OK) ----------
    public static string UpdateRoom(string roomId, string name, int capacity, string equipment, RoomStatus status)
    {
        var room = FindRoom(roomId);
        if (room.Status == RoomStatus.Occupied) return "This room is occupied, so it can't be edited.";
        if (status == RoomStatus.Occupied) return "Use Class Session to occupy a room.";
        if (string.IsNullOrWhiteSpace(name)) return "Room name is required.";
        if (capacity < 1 || capacity > 500) return "Capacity must be between 1 and 500.";

        using var conn = Db.Open();

        using (var dup = new MySqlCommand(
            "SELECT COUNT(*) FROM classrooms WHERE room_id <> @id AND building_id = @b AND LOWER(name) = LOWER(@n)", conn))
        {
            dup.Parameters.AddWithValue("@id", room.Id);
            dup.Parameters.AddWithValue("@b", room.BuildingId);
            dup.Parameters.AddWithValue("@n", name.Trim());
            if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                return "Another room in this building already uses that name.";
        }

        using var upd = new MySqlCommand(
            "UPDATE classrooms SET name = @n, capacity = @c, equipment = @e, status = @s WHERE room_id = @id", conn);
        upd.Parameters.AddWithValue("@n", name.Trim());
        upd.Parameters.AddWithValue("@c", capacity);
        upd.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(equipment) ? "None" : equipment.Trim());
        upd.Parameters.AddWithValue("@s", status.ToString());
        upd.Parameters.AddWithValue("@id", room.Id);
        upd.ExecuteNonQuery();
        return null;
    }

    public static string StartSession(User teacher, string code, string subject, string section, int minutes, string roomId)
    {
        if (SessionOfTeacher(teacher.Id) != null) return "You already have an active session.";
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(section))
            return "Please fill in class code, subject and section.";

        using var conn = Db.Open();
        using var tx = conn.BeginTransaction();

        // Atomic claim: only succeeds if the room is still Available (prevents two teachers taking the same room).
        using (var claim = new MySqlCommand(
            "UPDATE classrooms SET status = 'Occupied' WHERE room_id = @r AND status = 'Available'", conn, tx))
        {
            claim.Parameters.AddWithValue("@r", roomId);
            if (claim.ExecuteNonQuery() == 0)
            {
                tx.Rollback();
                return "That room is no longer available.";
            }
        }

        using (var ins = new MySqlCommand(@"
            INSERT INTO class_sessions (room_id, teacher_id, class_code, subject, section, duration_minutes, start_time)
            VALUES (@r, @t, @code, @sub, @sec, @min, @start)", conn, tx))
        {
            ins.Parameters.AddWithValue("@r", roomId);
            ins.Parameters.AddWithValue("@t", teacher.Id);
            ins.Parameters.AddWithValue("@code", code.Trim());
            ins.Parameters.AddWithValue("@sub", subject.Trim());
            ins.Parameters.AddWithValue("@sec", section.Trim());
            ins.Parameters.AddWithValue("@min", minutes);
            ins.Parameters.AddWithValue("@start", DateTime.Now);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
        return null;
    }

    public static void EndSession(string teacherId)
    {
        var s = SessionOfTeacher(teacherId);
        if (s == null) return;

        using var conn = Db.Open();
        using var tx = conn.BeginTransaction();

        using (var end = new MySqlCommand(
            "UPDATE class_sessions SET end_time = @now WHERE teacher_id = @t AND end_time IS NULL", conn, tx))
        {
            end.Parameters.AddWithValue("@now", DateTime.Now);
            end.Parameters.AddWithValue("@t", teacherId);
            end.ExecuteNonQuery();
        }

        using (var free = new MySqlCommand(
            "UPDATE classrooms SET status = 'Available' WHERE room_id = @r", conn, tx))
        {
            free.Parameters.AddWithValue("@r", s.RoomId);
            free.ExecuteNonQuery();
        }

        tx.Commit();
    }
}
