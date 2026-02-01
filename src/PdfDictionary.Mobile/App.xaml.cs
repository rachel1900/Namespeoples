using Microsoft.Extensions.DependencyInjection;

namespace PdfDictionary.Mobile;

public partial class App : Application
{
    public App(IServiceProvider services)
    {
        InitializeComponent();
        MainPage = services.GetRequiredService<MainPage>();
    }
}
