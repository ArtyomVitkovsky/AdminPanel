namespace Task_5.Services;

public static class TimeAgo
{
    // Note: returns a human-readable relative time for the "Last seen" column.
    // Important: the input must be in UTC; the exact date is shown in a tooltip.
    public static string Format(DateTime? utc)
    {
        if (utc is null)
        {
            return "never";
        }

        var span = DateTime.UtcNow - utc.Value;

        if (span.TotalSeconds < 60)
        {
            return "less than a minute ago";
        }

        if (span.TotalMinutes < 60)
        {
            return Plural((int)span.TotalMinutes, "minute");
        }

        if (span.TotalHours < 24)
        {
            return Plural((int)span.TotalHours, "hour");
        }

        if (span.TotalDays < 7)
        {
            return Plural((int)span.TotalDays, "day");
        }

        if (span.TotalDays < 30)
        {
            return Plural((int)(span.TotalDays / 7), "week");
        }

        if (span.TotalDays < 365)
        {
            return Plural((int)(span.TotalDays / 30), "month");
        }

        return Plural((int)(span.TotalDays / 365), "year");
    }

    // Nota bene: simple English pluralization is enough for this table.
    private static string Plural(int value, string unit)
    {
        var suffix = value == 1 ? string.Empty : "s";
        return $"{value} {unit}{suffix} ago";
    }
}