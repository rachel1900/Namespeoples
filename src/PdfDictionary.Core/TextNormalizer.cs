namespace PdfDictionary.Core;

/// <summary>
/// Static helper for normalizing headwords and Chinese text for consistent lookup.
/// </summary>
public static class TextNormalizer
{
    /// <summary>
    /// Normalize foreign headwords, e.g. "A a r i k k a" -> "aarikka".
    /// </summary>
    public static string NormalizeHeadword(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        input = input.ToLowerInvariant();
        var noSpaces = new string(input.Where(c => !char.IsWhiteSpace(c)).ToArray());
        return noSpaces;
    }

    /// <summary>
    /// Normalize Chinese text for reverse lookup.
    /// Trims and removes whitespace; optionally adjust for punctuation as needed.
    /// </summary>
    public static string NormalizeChinese(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        input = input.Trim();
        var chars = input.Where(c => !char.IsWhiteSpace(c)).ToArray();
        return new string(chars);
    }
}
