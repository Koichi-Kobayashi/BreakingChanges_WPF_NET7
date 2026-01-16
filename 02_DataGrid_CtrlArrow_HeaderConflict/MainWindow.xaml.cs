using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace DataGridCtrlArrowHeaderConflict;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<Row> _items = new();
    private static bool _classHandlerRegistered;
    private static bool _fixEnabledShared;

    public MainWindow()
    {
        InitializeComponent();

        LogFrameworkInfo();

        try
        {
            var tfa = Assembly.GetExecutingAssembly().GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>();
            var tfm = tfa?.FrameworkName ?? "(unknown)";
            this.Title = $"{this.Title} [{tfm}]";
        }
        catch
        {
            // ignore
        }

        for (int i = 1; i <= 200; i++)
            _items.Add(new Row { Name = $"Item {i}", Group = (i % 5).ToString(), Value = i * 10 });

        Grid.ItemsSource = _items;

        AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(Window_PreviewKeyDown), true);

        EnsureHeaderClassHandler();
        Append("Ready. Use Tab to focus ColumnHeader then press Ctrl+Left/Right.");
    }

    private void EnsureHeaderClassHandler()
    {
        if (_classHandlerRegistered) return;
        _classHandlerRegistered = true;

        EventManager.RegisterClassHandler(
            typeof(DataGridColumnHeader),
            Keyboard.PreviewKeyDownEvent,
            new KeyEventHandler(ColumnHeader_PreviewKeyDown),
            true);
    }

    private void ColumnHeader_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_fixEnabledShared) return;

        if (Keyboard.Modifiers == ModifierKeys.Control && (e.Key == Key.Left || e.Key == Key.Right))
        {
            Append($"[Header FIX] Ctrl+{e.Key} caught. Header='{((DataGridColumnHeader)sender).Content}'");
            e.Handled = true;
        }
    }

    private void Grid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        _fixEnabledShared = Fix.IsChecked == true;

        if (Keyboard.Modifiers == ModifierKeys.Control && (e.Key == Key.Left || e.Key == Key.Right))
        {
            Append($"[Grid PreviewKeyDown] Ctrl+{e.Key} caught. Handled(before)={e.Handled}. OriginalSource={e.OriginalSource.GetType().Name}");
            // アプリ側ショートカット想定
            e.Handled = true;
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && (e.Key == Key.Left || e.Key == Key.Right))
        {
            Append($"[Window PreviewKeyDown] saw Ctrl+{e.Key} Handled={e.Handled} OriginalSource={e.OriginalSource.GetType().Name}");
        }
    }

    private void FocusGrid_Click(object sender, RoutedEventArgs e)
    {
        Grid.Focus();
        Append("Focus -> Grid");
    }

    private void FocusHeader_Click(object sender, RoutedEventArgs e)
    {
        Grid.UpdateLayout();
        var header = FindFirstHeader(Grid);
        if (header != null)
        {
            header.Focus();
            Append("Focus -> 1st ColumnHeader");
        }
        else
        {
            Append("Header not found. Click a header once and retry.");
        }
    }

    private static DataGridColumnHeader? FindFirstHeader(DataGrid grid)
    {
        var presenter = FindVisualChild<DataGridColumnHeadersPresenter>(grid);
        if (presenter is null) return null;
        return FindVisualChild<DataGridColumnHeader>(presenter);
    }

    private static T? FindVisualChild<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T t) return t;
            var nested = FindVisualChild<T>(child);
            if (nested != null) return nested;
        }
        return null;
    }

    private void Append(string s)
    {
        Log.AppendText(s + Environment.NewLine);
        Log.ScrollToEnd();
    }

    public sealed class Row
    {
        public string Name { get; set; } = "";
        public string Group { get; set; } = "";
        public int Value { get; set; }
    }

    private void LogFrameworkInfo()
    {
        try
        {
            var tfa = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>();

            var tfm = tfa?.FrameworkName ?? "(unknown)";

            Append($"[Framework] TFM={tfm}  Runtime={RuntimeInformation.FrameworkDescription}  OS={RuntimeInformation.OSDescription}");
        }
        catch
        {
            // ignore
        }
    }
}
