namespace SmartParking.Models;

/// <summary>Size of a vehicle or a parking spot.</summary>
public enum Size
{
    Compact,
    Large
}

public static class SizeParser
{
    /// <summary>
    /// Parses "compact" or "large" (any letter case). Anything else, including
    /// numbers that Enum.TryParse would normally accept, is rejected.
    /// </summary>
    public static bool TryParse(string? text, out Size size)
    {
        size = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string trimmed = text.Trim();
        bool isKnownName = Enum.GetNames<Size>()
            .Any(name => name.Equals(trimmed, StringComparison.OrdinalIgnoreCase));

        return isKnownName && Enum.TryParse(trimmed, ignoreCase: true, out size);
    }
}
