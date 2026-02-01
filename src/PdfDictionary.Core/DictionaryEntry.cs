namespace PdfDictionary.Core;

/// <summary>
/// A single dictionary entry: foreign headword and Chinese translation.
/// </summary>
public class DictionaryEntry
{
    public int Id { get; set; }

    /// <summary>Original foreign headword, e.g. "Aarikka".</summary>
    public string Headword { get; set; } = string.Empty;

    /// <summary>Normalized foreign headword, e.g. "aarikka".</summary>
    public string HeadwordNormalized { get; set; } = string.Empty;

    /// <summary>Chinese translation, e.g. "阿 里 卡 [芬]".</summary>
    public string Chinese { get; set; } = string.Empty;

    /// <summary>Normalized Chinese, e.g. "阿里卡[芬]" or "阿里卡".</summary>
    public string ChineseNormalized { get; set; } = string.Empty;

    public int? Page { get; set; }
    public int? ColumnIndex { get; set; }
    public int? LineIndex { get; set; }

    /// <summary>Original full line text from OCR.</summary>
    public string RawText { get; set; } = string.Empty;
}
