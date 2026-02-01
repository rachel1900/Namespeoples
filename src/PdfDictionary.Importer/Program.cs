using Microsoft.EntityFrameworkCore;
using PdfDictionary.Core;
using PdfiumViewer;
using System.Text.RegularExpressions;
using Tesseract;

namespace PdfDictionary.Importer;

/// <summary>
/// Console app: reads a scanned dictionary PDF, runs OCR, parses entries, populates SQLite.
/// Usage: PdfDictionary.Importer.exe input.pdf [dbPath]
/// </summary>
/// <remarks>
/// Configure Tesseract: set TessDataPath and language ("eng+chi_sim") below or via env/appsettings.
/// </remarks>
class Program
{
    // ========== Configure Tesseract here ==========
    // Path to tessdata folder containing eng.traineddata, chi_sim.traineddata, etc.
    // Example: @"C:\Program Files\Tesseract-OCR\tessdata" or /usr/share/tesseract-ocr/4.00/tessdata on Linux
    private static string GetTessDataPath()
    {
        var env = Environment.GetEnvironmentVariable("TESSDATA_PREFIX");
        if (!string.IsNullOrWhiteSpace(env))
            return Path.Combine(env, "tessdata");
        // Default: common Windows path; adjust for your machine or use TESSDATA_PREFIX env var
        return @"C:\Program Files\Tesseract-OCR\tessdata";
    }

    private const string TessLanguage = "eng+chi_sim";

    private static readonly Regex EntryRegex = new(@"^([A-Za-z\.\-]+)\s+(.*)$", RegexOptions.Compiled);

    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: PdfDictionary.Importer.exe <input.pdf> [dbPath]");
            Console.WriteLine("  input.pdf : path to the scanned dictionary PDF");
            Console.WriteLine("  dbPath    : optional path for SQLite DB (default: ./data/dict.db)");
            return 1;
        }

        var pdfPath = args[0];
        var dbPath = args.Length > 1 ? args[1] : null;

        if (!File.Exists(pdfPath))
        {
            Console.WriteLine($"Error: PDF file not found: {pdfPath}");
            return 1;
        }

        var tessDataPath = GetTessDataPath();
        if (!Directory.Exists(tessDataPath))
        {
            Console.WriteLine($"Error: Tesseract tessdata folder not found: {tessDataPath}");
            Console.WriteLine("Set TESSDATA_PREFIX environment variable or adjust GetTessDataPath() in Program.cs.");
            return 1;
        }

        try
        {
            RunImport(pdfPath, dbPath, tessDataPath);
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    static void RunImport(string pdfPath, string? dbPath, string tessDataPath)
    {
        using var db = new DictionaryDbContext(dbPath);
        db.Database.EnsureCreated();

        // Optional: clear existing entries before import (set to false to append)
        var clearFirst = true;
        if (clearFirst)
        {
            db.Entries.ExecuteDelete();
            db.SaveChanges();
            Console.WriteLine("Cleared existing entries.");
        }

        Console.WriteLine($"Processing PDF: {pdfPath}");
        Console.WriteLine($"Tesseract: {tessDataPath}, language: {TessLanguage}");

        using var doc = PdfDocument.Load(pdfPath);
        int totalEntries = 0;
        const int dpi = 300;

        for (int pageIndex = 0; pageIndex < doc.PageCount; pageIndex++)
        {
            Console.WriteLine($"Page {pageIndex + 1}/{doc.PageCount}...");
            using var image = doc.Render(pageIndex, dpi, dpi, false);
            if (image == null) continue;
            // Render() returns Image; Tesseract needs Bitmap. Copy to Bitmap to avoid double-dispose.
            using var bitmap = new System.Drawing.Bitmap(image);
            var entries = OcrPage(bitmap, pageIndex + 1, tessDataPath);
            foreach (var entry in entries)
            {
                db.Entries.Add(entry);
                totalEntries++;
            }
        }

        db.SaveChanges();
        Console.WriteLine($"Done. Imported {totalEntries} entries.");
    }

    static List<DictionaryEntry> OcrPage(System.Drawing.Bitmap bitmap, int pageNumber, string tessDataPath)
    {
        var entries = new List<DictionaryEntry>();
        using var engine = new TesseractEngine(tessDataPath, TessLanguage, EngineMode.Default);
        using var pix = PixConverter.ToPix(bitmap);
        using var page = engine.Process(pix);

        using var iter = page.GetIterator();
        iter.Begin();

        int lineIndex = 0;
        do
        {
            var lineText = iter.GetText(PageIteratorLevel.TextLine)?.Trim();
            if (string.IsNullOrWhiteSpace(lineText))
            {
                lineIndex++;
                continue;
            }

            var m = EntryRegex.Match(lineText);
            if (!m.Success)
            {
                lineIndex++;
                continue;
            }

            var headword = m.Groups[1].Value.Trim();
            var chinese = m.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(headword) || string.IsNullOrEmpty(chinese))
            {
                lineIndex++;
                continue;
            }

            var entry = new DictionaryEntry
            {
                Headword = headword,
                HeadwordNormalized = TextNormalizer.NormalizeHeadword(headword),
                Chinese = chinese,
                ChineseNormalized = TextNormalizer.NormalizeChinese(chinese),
                Page = pageNumber,
                ColumnIndex = 0,
                LineIndex = lineIndex,
                RawText = lineText
            };
            entries.Add(entry);
            lineIndex++;
        } while (iter.Next(PageIteratorLevel.TextLine));

        return entries;
    }
}
