using PdfDictionary.App;
using PdfDictionary.App.Services;
using PdfDictionary.Core;
using Microsoft.Extensions.DependencyInjection;

namespace PdfDictionary.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        var dbService = new DatabaseService();
        var dbPath = dbService.DatabasePath;
        builder.Services.AddSingleton(dbService);
        builder.Services.AddSingleton(_ => new DictionaryDbContext(dbPath));
        builder.Services.AddSingleton<DictionaryRepository>();
        builder.Services.AddTransient<MainPage>();

        return builder.Build();
    }
}
