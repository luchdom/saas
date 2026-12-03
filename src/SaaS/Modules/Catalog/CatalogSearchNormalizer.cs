using System.Globalization;
using System.Text;

namespace SaaS.Modules.Catalog;

public static class CatalogSearchNormalizer
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var pendingWhitespace = false;
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(character))
            {
                if (pendingWhitespace && builder.Length > 0) builder.Append(' ');
                builder.Append(char.ToLowerInvariant(character));
                pendingWhitespace = false;
            }
            else if (char.IsWhiteSpace(character))
            {
                pendingWhitespace = true;
            }
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
