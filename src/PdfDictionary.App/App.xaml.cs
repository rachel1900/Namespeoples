using Microsoft.Extensions.DependencyInjection;

namespace PdfDictionary.App;

public partial class App : Application
{
    public App(IServiceProvider services)
    {
        InitializeComponent();
        MainPage = services.GetRequiredService<MainPage>();
    }
}
