using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using PdfDictionary.Core;

namespace PdfDictionary.Wpf;

public partial class MainWindow : Window
{
    private readonly DictionaryDbContext _db;
    private readonly DictionaryRepository _repo;

    public MainWindow()
    {
        InitializeComponent();
        var dbPath = Path.Combine(AppContext.BaseDirectory, "data", "dict.db");
        if (!File.Exists(dbPath))
        {
            MessageBox.Show(
                $"未找到数据库文件：{dbPath}\n请先使用 Importer 从 PDF 导入数据。",
                "译名手册",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        _db = new DictionaryDbContext(dbPath);
        _repo = new DictionaryRepository(_db);
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        DoSearch();
    }

    private void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            DoSearch();
    }

    private void DirectionComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        // Optional: clear results when switching direction
    }

    private void DoSearch()
    {
        var input = SearchTextBox?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            MessageBox.Show("请输入查询内容。", "译名手册", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            List<DictionaryEntry> results;
            if (DirectionComboBox?.SelectedIndex == 1)
                results = _repo.SearchByChinese(input);
            else
                results = _repo.SearchByHeadword(input);

            ResultsGrid.ItemsSource = results;
            if (results.Count == 0)
                MessageBox.Show("未找到对应译名。", "译名手册", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"查询出错：{ex.Message}", "译名手册", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
