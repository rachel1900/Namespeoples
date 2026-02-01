using PdfDictionary.Core;

namespace PdfDictionary.App;

public partial class MainPage : ContentPage
{
    private readonly DictionaryRepository _repo;

    public MainPage(DictionaryRepository repo)
    {
        InitializeComponent();
        _repo = repo;
    }

    private void OnSearchRequested(object? sender, EventArgs e) => DoSearch();

    private async void SearchButton_Clicked(object? sender, EventArgs e) => DoSearch();

    private async void DoSearch()
    {
        var input = SearchEntry?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            await DisplayAlert("译名手册", "请输入查询内容。", "确定");
            return;
        }

        try
        {
            var isChineseToForeign = ModePicker?.SelectedIndex == 1;
            var results = isChineseToForeign
                ? await _repo.SearchByChineseAsync(input).ConfigureAwait(false)
                : await _repo.SearchByHeadwordAsync(input).ConfigureAwait(false);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                ResultsView.ItemsSource = results;
                if (results.Count == 0)
                    DisplayAlert("译名手册", "未找到对应译名。", "确定");
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("错误", $"查询出错：{ex.Message}", "确定");
        }
    }
}
