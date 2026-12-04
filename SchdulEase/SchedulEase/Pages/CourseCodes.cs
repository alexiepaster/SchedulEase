namespace SchedulEase.Pages;

public record CourseCode(string Code, int Minutes, bool IsMajor);

/// <summary>The class code decides the duration. 1818 = minor subject = 1 hour only.</summary>
public static class CourseCodes
{
    static readonly List<CourseCode> Items = new()
    {
        new("1818", 60,  false),
        new("1819", 60,  false),
        new("1820", 90,  false),
        new("1010", 120, true),
        new("2020", 180, true),
        new("2021", 180, true),
    };

    public static CourseCode Find(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        return Items.FirstOrDefault(c => c.Code.Equals(code.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static string Format(int minutes)
    {
        int h = minutes / 60, m = minutes % 60;
        if (h > 0 && m > 0) return $"{h} hr {m} min";
        if (h > 0) return h == 1 ? "1 hr" : $"{h} hrs";
        return $"{m} min";
    }
}
