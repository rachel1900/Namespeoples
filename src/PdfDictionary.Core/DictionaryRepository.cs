using Microsoft.EntityFrameworkCore;

namespace PdfDictionary.Core;

/// <summary>
/// Repository for dictionary lookups: foreign -> Chinese and Chinese -> foreign.
/// </summary>
public class DictionaryRepository
{
    private readonly DictionaryDbContext _context;

    public DictionaryRepository(DictionaryDbContext context)
    {
        _context = context;
    }

    /// <summary>Foreign -> Chinese: exact match on normalized headword.</summary>
    public List<DictionaryEntry> SearchByHeadword(string? userInput)
    {
        var norm = TextNormalizer.NormalizeHeadword(userInput);
        if (string.IsNullOrEmpty(norm)) return new List<DictionaryEntry>();

        return _context.Entries
            .Where(e => e.HeadwordNormalized == norm)
            .OrderBy(e => e.Page)
            .ThenBy(e => e.ColumnIndex)
            .ThenBy(e => e.LineIndex)
            .ToList();
    }

    /// <summary>Chinese -> Foreign: contains match on normalized Chinese.</summary>
    public List<DictionaryEntry> SearchByChinese(string? userInput)
    {
        var norm = TextNormalizer.NormalizeChinese(userInput);
        if (string.IsNullOrEmpty(norm)) return new List<DictionaryEntry>();

        return _context.Entries
            .Where(e => e.ChineseNormalized.Contains(norm))
            .OrderBy(e => e.Page)
            .ThenBy(e => e.ColumnIndex)
            .ThenBy(e => e.LineIndex)
            .ToList();
    }

    /// <summary>Async: Foreign -> Chinese.</summary>
    public async Task<List<DictionaryEntry>> SearchByHeadwordAsync(string? userInput, CancellationToken cancellationToken = default)
    {
        var norm = TextNormalizer.NormalizeHeadword(userInput);
        if (string.IsNullOrEmpty(norm)) return new List<DictionaryEntry>();

        return await _context.Entries
            .Where(e => e.HeadwordNormalized == norm)
            .OrderBy(e => e.Page)
            .ThenBy(e => e.ColumnIndex)
            .ThenBy(e => e.LineIndex)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Async: Chinese -> Foreign.</summary>
    public async Task<List<DictionaryEntry>> SearchByChineseAsync(string? userInput, CancellationToken cancellationToken = default)
    {
        var norm = TextNormalizer.NormalizeChinese(userInput);
        if (string.IsNullOrEmpty(norm)) return new List<DictionaryEntry>();

        return await _context.Entries
            .Where(e => e.ChineseNormalized.Contains(norm))
            .OrderBy(e => e.Page)
            .ThenBy(e => e.ColumnIndex)
            .ThenBy(e => e.LineIndex)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
