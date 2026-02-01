I want to build a .NET solution to handle a scanned dictionary PDF, create a SQLite database, and provide both a desktop WPF app and an iOS mobile app for lookup.

0. Overall architecture

Please create a solution using modern .NET (e.g. .NET 8) with four projects:

PdfDictionary.Core — class library shared by all other projects

PdfDictionary.Importer — console app to build/update the SQLite database from a scanned PDF

PdfDictionary.Wpf — WPF desktop app (Windows)

PdfDictionary.Mobile — .NET MAUI app targeting iOS (you can also make it cross-platform, but iOS support is required)

The main functional goals:

I have a scanned PDF dictionary. Each entry looks like:
Aarikka 阿 里 卡 [芬]

I want to:

Run OCR on the PDF and store entries into a SQLite database.

Support two kinds of lookups in both apps:

Foreign → Chinese: input foreign name like A a r i k k a, return 阿 里 卡 [芬].

Chinese → Foreign: input Chinese translation like 阿里卡, return all matching foreign headwords.

1. Shared core library: PdfDictionary.Core

Target: net8.0 class library.

1.1 Entity and DbContext

Define an EF Core entity DictionaryEntry:

public class DictionaryEntry
{
    public int Id { get; set; }

    public string Headword { get; set; }              // Original foreign headword, e.g. "Aarikka"
    public string HeadwordNormalized { get; set; }    // Normalized foreign headword, e.g. "aarikka"

    public string Chinese { get; set; }               // Chinese translation, e.g. "阿 里 卡 [芬]"
    public string ChineseNormalized { get; set; }     // Normalized Chinese, e.g. "阿里卡[芬]" or "阿里卡"

    public int? Page { get; set; }
    public int? ColumnIndex { get; set; }
    public int? LineIndex { get; set; }
    public string RawText { get; set; }
}


Define DictionaryDbContext using EF Core + SQLite:

DbSet<DictionaryEntry> Entries

Database path: by default ./data/dict.db relative to the application base directory (allow overriding via constructor parameter).

Add indexes on:

HeadwordNormalized

ChineseNormalized

public class DictionaryDbContext : DbContext
{
    public DbSet<DictionaryEntry> Entries { get; set; }

    public string DbPath { get; }

    public DictionaryDbContext(string dbPath = null)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            var folder = Path.Combine(AppContext.BaseDirectory, "data");
            Directory.CreateDirectory(folder);
            DbPath = Path.Combine(folder, "dict.db");
        }
        else
        {
            DbPath = dbPath;
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DictionaryEntry>()
            .HasIndex(e => e.HeadwordNormalized);

        modelBuilder.Entity<DictionaryEntry>()
            .HasIndex(e => e.ChineseNormalized);
    }
}

1.2 Normalization helper (foreign and Chinese)

Create a static helper class TextNormalizer shared by all projects:

public static class TextNormalizer
{
    // Normalize foreign headwords, e.g. "A a r i k k a" -> "aarikka"
    public static string NormalizeHeadword(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        input = input.ToLowerInvariant();
        var noSpaces = new string(input.Where(c => !char.IsWhiteSpace(c)).ToArray());
        return noSpaces;
    }

    // Normalize Chinese text, used for reverse lookup.
    // Basic rules:
    // - Trim
    // - Remove common whitespace
    // - Optionally remove some punctuation like spaces and full-width spaces
    public static string NormalizeChinese(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        input = input.Trim();
        // remove whitespace characters
        var chars = input.Where(c => !char.IsWhiteSpace(c)).ToArray();
        return new string(chars);
    }
}


Also add a small repository/service class DictionaryRepository that both WPF and MAUI can use:

public class DictionaryRepository
{
    private readonly DictionaryDbContext _context;

    public DictionaryRepository(DictionaryDbContext context)
    {
        _context = context;
    }

    // Foreign -> Chinese
    public List<DictionaryEntry> SearchByHeadword(string userInput)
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

    // Chinese -> Foreign
    public List<DictionaryEntry> SearchByChinese(string userInput)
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
}

2. Importer console app: PdfDictionary.Importer

Target: net8.0.

Purpose:
Read the scanned dictionary PDF, run OCR, parse entries, populate SQLite database using PdfDictionary.Core.

Requirements:

Reference PdfDictionary.Core.

Use a PDF rendering library that works with .NET 8 (for example, PdfiumViewer or any library you prefer) to render each page to a Bitmap.

Use Tesseract OCR via the C# wrapper (Tesseract NuGet package) with languages "eng+chi_sim".

For each page:

Render the page to a bitmap.

Run Tesseract.

Iterate line by line using the page iterator at TextLine level and get the text of each line.

For each line, try to parse it into:

Headword: leading continuous Latin letters (and maybe dots or hyphens).

Chinese: the remaining part of the line.

Use a regex like:

var m = Regex.Match(lineText, @"^([A-Za-z\.\-]+)\s+(.*)$");


and skip lines where parsing fails or either part is empty.

For each parsed line:

Compute HeadwordNormalized = TextNormalizer.NormalizeHeadword(Headword).

Compute ChineseNormalized = TextNormalizer.NormalizeChinese(Chinese).

Fill Page, ColumnIndex, LineIndex if you can (or leave them null / 0 initially).

Store the original full line in RawText.

Use DictionaryDbContext from the core project:

Call Database.EnsureCreated() on startup.

Optionally clear existing entries before inserting (configurable or simple behavior).

Insert each new DictionaryEntry.

Program.cs:

Accept command line args:

PdfDictionary.Importer.exe input.pdf


If no argument, show usage.

If the database path can be customized, allow optional second arg, otherwise use default.

For Tesseract, provide a configurable tessdata path (could be an appsetting or a constant with a comment explaining where to adjust).

Add comments listing NuGet packages needed for this project:

Tesseract

EF Core packages and SQLite provider

PDF rendering library (e.g. PdfiumViewer or another you choose)

Provide clear error handling and logging (simple console logging is enough).

3. WPF desktop app: PdfDictionary.Wpf

Target: .NET 8 WPF app (Windows).

Purpose:
Provide a desktop UI with two-way lookup:

Foreign → Chinese

Chinese → Foreign

Requirements:

Reference PdfDictionary.Core.

Use DictionaryDbContext and DictionaryRepository.

Assume the database is located at ./data/dict.db relative to the executable (with simple error handling if it is missing).

3.1 Main window UI

Design a simple MainWindow with:

A TextBox (SearchTextBox) for user input.

A way to choose direction:

e.g. a ComboBox or RadioButton group with two options:

"外文 → 中文" (ForeignToChinese)

"中文 → 外文" (ChineseToForeign)

A Button (SearchButton) labeled "查询".

A DataGrid (ResultsGrid) to display results with at least:

Column: Headword

Column: Chinese

Use clean and readable XAML.

3.2 Code-behind logic

In MainWindow.xaml.cs:

Create a DictionaryDbContext and DictionaryRepository on startup.

In SearchButton_Click:

Read input from SearchTextBox.

Check which direction is selected (foreign→Chinese or Chinese→foreign).

For foreign→Chinese:

Call repository.SearchByHeadword(input).

For Chinese→foreign:

Call repository.SearchByChinese(input).

Bind the List<DictionaryEntry> to ResultsGrid.ItemsSource.

If no results, show a MessageBox like "未找到对应译名".

Handle exceptions (e.g. missing db, SQLite errors) using MessageBox.Show.

4. iOS mobile app: PdfDictionary.Mobile (.NET MAUI)

Target: .NET 8 MAUI app, at least supporting iOS (you can also configure it for Android, but iOS is mandatory).

Purpose:
Provide a mobile UI with the same two-way lookup (foreign<->Chinese).

Requirements:

Use .NET MAUI single project pattern, target iOS.

Reference PdfDictionary.Core so that it can reuse:

DictionaryDbContext

DictionaryEntry

TextNormalizer

DictionaryRepository

Bundle the dict.db SQLite file with the app (e.g. as an embedded resource or content file) and, on first run:

Copy it to a writable local folder (ApplicationData or similar),

Use that path to initialize DictionaryDbContext.

Add a small helper (in the MAUI project) to locate or copy the DB.

Create a simple main page UI (for example, using XAML + MVVM or simple code-behind is fine):

UI elements:

Entry (SearchEntry) for user input.

Segmented control or Picker (ModePicker or similar) with two options:

"外文 → 中文"

"中文 → 外文"

Button (SearchButton) labeled "查询".

CollectionView or ListView (ResultsView) showing a list of results, each item displaying at least:

Foreign headword

Chinese translation

Logic:

On button click:

Read text from SearchEntry.

Determine the selected mode.

For foreign→Chinese: use repository.SearchByHeadword.

For Chinese→foreign: use repository.SearchByChinese.

Bind the resulting list to ResultsView.ItemsSource.

Show a simple alert if no results are found.

Make sure database access is done on a background thread or using async EF Core methods to avoid blocking the UI.

Add basic error handling for missing DB file, first-run copy errors, etc., using simple dialogs/alerts.

5. NuGet packages and configuration

In your generated code and project files, please:

List required NuGet packages for each project as comments, for example:

Microsoft.EntityFrameworkCore

Microsoft.EntityFrameworkCore.Sqlite

Tesseract

PDF rendering library (e.g. PdfiumViewer or another you choose)

.NET MAUI default packages for the mobile project

Clearly mark where I need to set:

The Tesseract tessdata path and language ("eng+chi_sim") in the importer.

The path or mechanism to locate/copy dict.db on iOS in the MAUI project.

6. Deliverables

Please generate:

The solution and project structure (as code files, not actual .sln XML).

All C# code files for:

PdfDictionary.Core (entities, DbContext, normalizers, repository).

PdfDictionary.Importer (Program + OCR/import pipeline).

PdfDictionary.Wpf (MainWindow XAML + code-behind).

PdfDictionary.Mobile (.NET MAUI app with MainPage XAML/code-behind and DB bootstrap code).

Use clear comments and a clean structure so I can easily modify normalization rules, UI, and query logic later.

Make sure the code is syntactically correct and consistent across all projects.
