using System.ComponentModel;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DbfViewer.Core;
using Microsoft.Win32;

namespace DbfViewer.UI;

public partial class MainWindow : Window
{
    private DbfTable? _currentTable;
    private DataTable? _dataTable;
    private DataView? _dataView;
    private string _searchText = string.Empty;
    private readonly DispatcherTimer _searchTimer;
    private readonly List<string> _recentFiles = new();
    private const int MaxRecentFiles = 10;
    private static readonly string RecentFilesPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DbfViewer", "recent.txt");

    public ICommand OpenCommand { get; }
    public ICommand SearchCommand { get; }

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        OpenCommand = new RelayCommand(_ => OpenFileDialog());
        SearchCommand = new RelayCommand(_ => ToggleSearch());

        _searchTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _searchTimer.Tick += SearchTimer_Tick;

        LoadRecentFiles();
        UpdateRecentFilesMenu();

        // Check command-line arguments
        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && File.Exists(args[1]))
        {
            Loaded += (_, _) => LoadDbfFile(args[1]);
        }
    }

    private void OpenFile_Click(object sender, RoutedEventArgs e) => OpenFileDialog();

    private void Quit_Click(object sender, RoutedEventArgs e) => Close();

    private void OpenFileDialog()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Fichiers dBASE (*.dbf)|*.dbf|Tous les fichiers (*.*)|*.*",
            Title = "Ouvrir un fichier DBF"
        };

        if (dialog.ShowDialog() == true)
        {
            LoadDbfFile(dialog.FileName);
        }
    }

    private void LoadDbfFile(string filePath)
    {
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;

            _currentTable = DbfReader.Read(filePath);
            _dataTable = _currentTable.ToDataTable();

            _dataView = _dataTable.DefaultView;
            MainDataGrid.ItemsSource = _dataView;
            MainDataGrid.Visibility = Visibility.Visible;
            PlaceholderPanel.Visibility = Visibility.Collapsed;

            // Update status bar
            StatusFileName.Text = $"Fichier: {Path.GetFileName(filePath)}";
            StatusRecordCount.Text = $"{_currentTable.Records.Count} lignes";
            StatusColumnCount.Text = $"{_currentTable.Fields.Count} colonnes";
            StatusEncoding.Text = $"Encodage: {_currentTable.Header.Encoding.EncodingName}";

            Title = $"DBF Viewer - {Path.GetFileName(filePath)}";

            // Reset search
            _searchText = string.Empty;
            SearchTextBox.Text = string.Empty;
            SearchCountText.Text = string.Empty;

            AddRecentFile(filePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erreur lors de l'ouverture du fichier:\n\n{ex.Message}",
                "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void ApplyFilter()
    {
        if (_dataView == null || _dataTable == null)
            return;

        if (string.IsNullOrEmpty(_searchText))
        {
            _dataView.RowFilter = string.Empty;
            return;
        }

        var escapedSearch = _searchText.Replace("'", "''").Replace("%", "[%]").Replace("*", "[*]");
        var conditions = _dataTable.Columns
            .Cast<DataColumn>()
            .Select(c => $"CONVERT([{c.ColumnName}], 'System.String') LIKE '%{escapedSearch}%'");

        _dataView.RowFilter = string.Join(" OR ", conditions);
    }

    // --- Search ---

    private void ToggleSearch()
    {
        if (SearchBar.Visibility == Visibility.Visible)
        {
            CloseSearch();
        }
        else
        {
            SearchBar.Visibility = Visibility.Visible;
            SearchTextBox.Focus();
            SearchTextBox.SelectAll();
        }
    }

    private void CloseSearch()
    {
        SearchBar.Visibility = Visibility.Collapsed;
        _searchText = string.Empty;
        SearchTextBox.Text = string.Empty;
        SearchCountText.Text = string.Empty;
        ApplyFilter();
        UpdateSearchCount();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void SearchTimer_Tick(object? sender, EventArgs e)
    {
        _searchTimer.Stop();
        _searchText = SearchTextBox.Text;
        ApplyFilter();
        UpdateSearchCount();
    }

    private void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CloseSearch();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            _searchTimer.Stop();
            _searchText = SearchTextBox.Text;
            ApplyFilter();
            UpdateSearchCount();
            e.Handled = true;
        }
    }

    private void CloseSearch_Click(object sender, RoutedEventArgs e) => CloseSearch();

    private void UpdateSearchCount()
    {
        if (_currentTable == null || _dataView == null)
        {
            SearchCountText.Text = string.Empty;
            return;
        }

        if (string.IsNullOrEmpty(_searchText))
        {
            SearchCountText.Text = string.Empty;
            StatusRecordCount.Text = $"{_currentTable.Records.Count} lignes";
            return;
        }

        int filteredCount = _dataView.Count;
        int totalCount = _currentTable.Records.Count;
        SearchCountText.Text = $"{filteredCount}/{totalCount} lignes";
        StatusRecordCount.Text = $"{filteredCount}/{totalCount} lignes";
    }

    // --- Drag & Drop ---

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            e.Effects = files.Length == 1 && files[0].EndsWith(".dbf", StringComparison.OrdinalIgnoreCase)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length >= 1 && files[0].EndsWith(".dbf", StringComparison.OrdinalIgnoreCase))
            {
                LoadDbfFile(files[0]);
            }
        }
    }

    // --- Recent Files ---

    private void LoadRecentFiles()
    {
        try
        {
            if (File.Exists(RecentFilesPath))
            {
                _recentFiles.AddRange(
                    File.ReadAllLines(RecentFilesPath)
                        .Where(f => !string.IsNullOrWhiteSpace(f))
                        .Take(MaxRecentFiles));
            }
        }
        catch { }
    }

    private void SaveRecentFiles()
    {
        try
        {
            var dir = Path.GetDirectoryName(RecentFilesPath);
            if (dir != null)
                Directory.CreateDirectory(dir);
            File.WriteAllLines(RecentFilesPath, _recentFiles);
        }
        catch { }
    }

    private void AddRecentFile(string filePath)
    {
        _recentFiles.Remove(filePath);
        _recentFiles.Insert(0, filePath);
        if (_recentFiles.Count > MaxRecentFiles)
            _recentFiles.RemoveAt(_recentFiles.Count - 1);
        SaveRecentFiles();
        UpdateRecentFilesMenu();
    }

    private void UpdateRecentFilesMenu()
    {
        RecentFilesMenu.Items.Clear();

        if (_recentFiles.Count == 0)
        {
            var empty = new MenuItem { Header = "(aucun)", IsEnabled = false };
            RecentFilesMenu.Items.Add(empty);
            return;
        }

        foreach (var file in _recentFiles)
        {
            var item = new MenuItem { Header = file, Tag = file };
            item.Click += (s, _) =>
            {
                if (s is MenuItem mi && mi.Tag is string path && File.Exists(path))
                    LoadDbfFile(path);
            };
            RecentFilesMenu.Items.Add(item);
        }
    }
}

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}
