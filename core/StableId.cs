namespace Tower.Core;

/// <summary>Ordinal, ASCII content keys. Display names and translations are separate.</summary>
public static class StableId
{
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length is < 1 or > 96 || value[0] is < 'a' or > 'z')
            return false;
        bool separator = false;
        foreach (char c in value)
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
                separator = false;
            else if (c is '.' or '_' or '-')
            {
                if (separator) return false;
                separator = true;
            }
            else return false;
        }
        return !separator;
    }

    public static string Require(string? value, string field)
        => IsValid(value) ? value! : throw new ArgumentException("Invalid stable identifier.", field);
}
