using System.Globalization;
using System.Text;

namespace AirportsAi.Infrastructure.Persistence;

/// <summary>
/// Lower-cases text and strips accents, so that "São Paulo", "SAO PAULO" and "sao paulo" match.
/// Stored search columns and search input go through the same normalisation.
/// </summary>
public static class SearchText
{
    public static string Normalise(string text)
    {
        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
