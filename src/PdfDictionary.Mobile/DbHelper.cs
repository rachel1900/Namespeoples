namespace PdfDictionary.Mobile;

/// <summary>
/// Locates or copies the bundled dict.db to a writable folder (ApplicationData).
/// Bundle dict.db as MauiAsset in Resources/Raw (or similar) and set Build Action to MauiAsset.
/// On first run we copy it to local app data and use that path for DictionaryDbContext.
/// </summary>
public static class DbHelper
{
    private const string DbFileName = "dict.db";
    private static string? _cachedPath;

    public static string GetDatabasePath()
    {
        if (_cachedPath != null)
            return _cachedPath;

        var appData = FileSystem.AppDataDirectory;
        var localPath = Path.Combine(appData, DbFileName);

        if (File.Exists(localPath))
        {
            _cachedPath = localPath;
            return _cachedPath;
        }

        // First run: try to copy from bundled asset
        try
        {
            using var stream = FileSystem.OpenAppPackageFileAsync(DbFileName).GetAwaiter().GetResult();
            if (stream != null)
            {
                using var fileStream = File.Create(localPath);
                stream.CopyTo(fileStream);
                _cachedPath = localPath;
                return _cachedPath;
            }
        }
        catch (Exception)
        {
            // No bundled DB or copy failed; use empty path so EF will create a new DB on first use
            // In production you would require the bundled DB and show an error.
        }

        _cachedPath = localPath;
        return _cachedPath;
    }
}
