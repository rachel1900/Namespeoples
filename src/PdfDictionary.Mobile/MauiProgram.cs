using PdfDictionary.Mobile;
using PdfDictionary.Core;

namespace PdfDictionary.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>();

        var dbPath = DbHelper.GetDatabasePath();
        builder.Services.AddSingleton(_ => new DictionaryDbContext(dbPath));
        builder.Services.AddSingleton<DictionaryRepository>();
        builder.Services.AddTransient<MainPage>();

        var app = builder.Build();
        return app;
    }
}
