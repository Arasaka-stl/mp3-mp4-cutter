using System.Globalization;

namespace MediaEditor.Core;

/// <summary>Parses numbers typed by the user with either a comma or a dot as decimal separator.
/// Empty text means 0. Thousands separators, NaN and infinity are rejected.</summary>
public static class NumberText
{
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        var t = (text ?? "").Trim();
        if (t.Length == 0) return true;
        if (t.Contains(',') && t.Contains('.')) return false;
        return double.TryParse(t.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture, out value)
               && double.IsFinite(value);
    }
}
