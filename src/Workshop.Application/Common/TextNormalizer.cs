using System.Diagnostics.CodeAnalysis;

namespace Workshop.Application.Common;

/// <summary>
/// The only place where text is normalized: Arabic Yeh and Kaf become Persian Yeh and Keheh,
/// and surrounding white space is removed. Used on save and on search.
/// </summary>
public static class TextNormalizer
{
    private const char ArabicYeh = '\u064A';
    private const char ArabicAlefMaksura = '\u0649';
    private const char ArabicKaf = '\u0643';
    private const char PersianYeh = '\u06CC';
    private const char PersianKeheh = '\u06A9';

    [return: NotNullIfNotNull(nameof(text))]
    public static string? Normalize(string? text)
    {
        if (text is null)
        {
            return null;
        }

        return text
            .Replace(ArabicYeh, PersianYeh)
            .Replace(ArabicAlefMaksura, PersianYeh)
            .Replace(ArabicKaf, PersianKeheh)
            .Trim();
    }
}
