namespace PdfDictionary.App.Services;

/// <summary>
/// Locates or copies the bundled dict.db to a writable app data folder.
/// Bundle dict.db in Resources/Raw/dict.db and add MauiAsset so it is copied on first run.
/// </summary>
public sealed class DatabaseService
{
    private const string DbFileName = "dict.db";
    private string? _dbPath;

    public string DatabasePath
    {
        get
        {
            if (_dbPath != null)
                return _dbPath;

            var appData = FileSystem.AppDataDirectory;
            var localPath = Path.Combine(appData, DbFileName);

            if (File.Exists(localPath))
            {
                _dbPath = localPath;
                return _dbPath;
            }

            try
            {
                using var stream = FileSystem.OpenAppPackageFileAsync(DbFileName).GetAwaiter().GetResult();
                if (stream != null)
                {
                    using var fileStream = File.Create(localPath);
                    stream.CopyTo(fileStream);
                    _dbPath = localPath;
                    return _dbPath;
                }
            }
            catch (Exception)
            {
                // No bundled DB or copy failed; use local path so EF can create an empty DB if needed.
            }

            _dbPath = localPath;
            return _dbPath;
        }
    }
}
