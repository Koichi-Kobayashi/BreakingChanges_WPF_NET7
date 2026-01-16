using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DataGridRenameEditKeys;

public partial class MainWindow : Window
{
    public ObservableCollection<Row> Items { get; } = new();

    private static bool _textBoxClassHandlerRegistered;
    private static bool _fixEnabledShared;

    private bool _isRenaming;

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

        for (int i = 1; i <= 80; i++)
        {
            Items.Add(new Row
            {
                Name = i % 5 == 0 ? $".gitignore_{i}" : $"File_{i:000}.tar.gz",
                Type = "File",
                Size = (i * 1234).ToString()
            });
        }

        Grid.ItemsSource = Items;

        AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(Window_PreviewKeyDown), true);

        EnsureTextBoxClassHandler();
        Append("Ready. Select a row and press F2. Try Delete/Backspace/Arrow while editing.");
    }

    private void EnsureTextBoxClassHandler()
    {
        if (_textBoxClassHandlerRegistered) return;
        _textBoxClassHandlerRegistered = true;

        EventManager.RegisterClassHandler(
            typeof(TextBox),
            Keyboard.PreviewKeyDownEvent,
            new KeyEventHandler(EditingTextBox_PreviewKeyDown),
            true);
    }

    private void FocusGrid_Click(object sender, RoutedEventArgs e)
    {
        Grid.Focus();
        Append("Focus -> Grid");
    }

    private void Grid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        _fixEnabledShared = Fix.IsChecked == true;

        var tb = FindEditingTextBox(e.OriginalSource as DependencyObject);

        if (e.Key == Key.F2)
        {
            Append($"[Grid PreviewKeyDown] F2 (editingTextBox={(tb != null)} fix={_fixEnabledShared})");
            if (_fixEnabledShared)
            {
                BeginRename();
                e.Handled = true;
            }
            return;
        }

        if (e.Key is Key.Delete or Key.Back)
        {
            Append($"[Grid PreviewKeyDown] {e.Key} (editingTextBox={(tb != null)} fix={_fixEnabledShared})");

            if (!_fixEnabledShared) return;

            if (tb != null)
            {
                // 編集中は TextBox handler 側で処理
                return;
            }

            e.Handled = true;
            Append("  -> APP DELETE (selected rows) [demo]");
            return;
        }
    }

    private void Grid_BeginningEdit(object? sender, DataGridBeginningEditEventArgs e)
    {
        _isRenaming = e.Column.DisplayIndex == 0;
        Append($"[BeginningEdit] Column={e.Column.Header} isRenaming={_isRenaming}");
    }

    private void Grid_PreparingCellForEdit(object sender, DataGridPreparingCellForEditEventArgs e)
    {
        if (e.EditingElement is TextBox tb)
        {
            Append($"[PreparingCellForEdit] TextBox captured. Text='{tb.Text}'");

            tb.Dispatcher.InvokeAsync(() =>
            {
                tb.Focus();
                if (_fixEnabledShared)
                    SelectFileNameWithoutExtension(tb);
                else
                    tb.SelectAll();
            });
        }
    }

    private void Grid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Append($"[CellEditEnding] EditAction={e.EditAction} Column={e.Column.Header}");
        _isRenaming = false;
    }

    // =====================
    // TextBox handler (FIX)
    // =====================
    private void EditingTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_fixEnabledShared) return;
        if (sender is not TextBox tb) return;
        if (!IsDescendantOfDataGrid(tb)) return;

        // Enter/Esc は確定/キャンセル
        if (e.Key == Key.Enter)
        {
            Append("[TextBox FIX] Enter -> CommitEdit");
            e.Handled = true;
            CommitEdit();
            return;
        }
        if (e.Key == Key.Escape)
        {
            Append("[TextBox FIX] Esc -> CancelEdit");
            e.Handled = true;
            CancelEdit();
            return;
        }

        // Delete/Backspace: 自然動作（自前）
        if (e.Key == Key.Back)
        {
            e.Handled = true;
            DeleteBackspace(tb);
            return;
        }
        if (e.Key == Key.Delete)
        {
            e.Handled = true;
            DeleteDelete(tb);
            return;
        }

        // Arrow: キャレット移動（Shift/Ctrl 対応）
        if (e.Key == Key.Left)
        {
            e.Handled = true;
            MoveCaretLeft(tb);
            return;
        }
        if (e.Key == Key.Right)
        {
            e.Handled = true;
            MoveCaretRight(tb);
            return;
        }

        // Up/Down: 単一行編集では親へ誤爆しやすいので止める（要件で変更可）
        if (e.Key is Key.Up or Key.Down)
        {
            e.Handled = true;
            Append($"[TextBox FIX] {e.Key} blocked (single-line editor)");
            return;
        }

        if (e.Key == Key.Home)
        {
            e.Handled = true;
            MoveCaretHome(tb);
            return;
        }
        if (e.Key == Key.End)
        {
            e.Handled = true;
            MoveCaretEnd(tb);
            return;
        }

        if (e.Key == Key.F2)
        {
            e.Handled = true;
            Append("[TextBox FIX] F2 ignored while editing");
        }
    }

    // -------------------------
    // Text operations
    // -------------------------
    private static void DeleteBackspace(TextBox tb)
    {
        if (tb.SelectionLength > 0)
        {
            ReplaceSelection(tb, "");
            return;
        }

        int caret = tb.CaretIndex;
        if (caret <= 0) return;

        tb.Text = tb.Text.Remove(caret - 1, 1);
        tb.CaretIndex = caret - 1;
    }

    private static void DeleteDelete(TextBox tb)
    {
        if (tb.SelectionLength > 0)
        {
            ReplaceSelection(tb, "");
            return;
        }

        int caret = tb.CaretIndex;
        if (caret >= tb.Text.Length) return;

        tb.Text = tb.Text.Remove(caret, 1);
        tb.CaretIndex = caret;
    }

    private static void ReplaceSelection(TextBox tb, string replacement)
    {
        int start = tb.SelectionStart;
        int len = tb.SelectionLength;

        tb.Text = tb.Text.Remove(start, len).Insert(start, replacement);
        tb.CaretIndex = start + replacement.Length;
        tb.SelectionStart = tb.CaretIndex;
        tb.SelectionLength = 0;
    }

    private static void MoveCaretLeft(TextBox tb)
    {
        bool shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

        int caret = tb.CaretIndex;
        int newCaret = ctrl ? FindPrevWordBoundary(tb.Text, caret) : Math.Max(0, caret - 1);
        MoveCaret(tb, newCaret, shift);
    }

    private static void MoveCaretRight(TextBox tb)
    {
        bool shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

        int caret = tb.CaretIndex;
        int newCaret = ctrl ? FindNextWordBoundary(tb.Text, caret) : Math.Min(tb.Text.Length, caret + 1);
        MoveCaret(tb, newCaret, shift);
    }

    private static void MoveCaretHome(TextBox tb)
    {
        bool shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        MoveCaret(tb, 0, shift);
    }

    private static void MoveCaretEnd(TextBox tb)
    {
        bool shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        MoveCaret(tb, tb.Text.Length, shift);
    }

    private static void MoveCaret(TextBox tb, int newCaret, bool extendSelection)
    {
        newCaret = Math.Clamp(newCaret, 0, tb.Text.Length);

        if (!extendSelection)
        {
            tb.CaretIndex = newCaret;
            tb.SelectionStart = newCaret;
            tb.SelectionLength = 0;
            return;
        }

        // Shift+矢印：簡易実装（SelectionStart を anchor として拡張）
        int anchor = tb.SelectionLength == 0 ? tb.CaretIndex : (tb.CaretIndex == tb.SelectionStart ? tb.SelectionStart + tb.SelectionLength : tb.SelectionStart);
        int start = Math.Min(anchor, newCaret);
        int end = Math.Max(anchor, newCaret);

        tb.SelectionStart = start;
        tb.SelectionLength = end - start;
        tb.CaretIndex = newCaret;
    }

    private static int FindPrevWordBoundary(string text, int caret)
    {
        if (caret <= 0) return 0;
        int i = caret;
        while (i > 0 && char.IsWhiteSpace(text[i - 1])) i--;
        while (i > 0 && IsWordChar(text[i - 1])) i--;
        return i;
    }

    private static int FindNextWordBoundary(string text, int caret)
    {
        int n = text.Length;
        if (caret >= n) return n;
        int i = caret;
        while (i < n && char.IsWhiteSpace(text[i])) i++;
        while (i < n && IsWordChar(text[i])) i++;
        return i;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    // -------------------------
    // Select filename without extension
    // -------------------------
    private static void SelectFileNameWithoutExtension(TextBox tb)
    {
        var text = tb.Text ?? string.Empty;

        if (text.Length == 0)
        {
            tb.SelectionStart = 0;
            tb.SelectionLength = 0;
            return;
        }

        int dot = text.LastIndexOf('.');

        // No dot -> select all
        // Leading dot only (e.g. .gitignore) -> select all
        // Trailing dot -> select all
        if (dot < 0 || (dot == 0 && text.IndexOf('.', 1) < 0) || dot == text.Length - 1)
        {
            tb.SelectAll();
            return;
        }

        tb.SelectionStart = 0;
        tb.SelectionLength = dot;
        tb.CaretIndex = dot;
    }

    // -------------------------
    // Rename begin/commit/cancel
    // -------------------------
    private void BeginRename()
    {
        if (Grid.SelectedItem is null)
        {
            Append("BeginRename: no selection");
            return;
        }

        var col = Grid.Columns.First(c => c.DisplayIndex == 0);

        Grid.ScrollIntoView(Grid.SelectedItem, col);
        Grid.CurrentCell = new DataGridCellInfo(Grid.SelectedItem, col);
        Grid.BeginEdit();

        Append("BeginRename: BeginEdit(Name column)");
    }

    private void CommitEdit()
    {
        Grid.CommitEdit(DataGridEditingUnit.Cell, true);
        Grid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void CancelEdit()
    {
        Grid.CancelEdit(DataGridEditingUnit.Cell);
        Grid.CancelEdit(DataGridEditingUnit.Row);
    }

    // -------------------------
    // Observation
    // -------------------------
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.F2 or Key.Delete or Key.Back or Key.Left or Key.Right or Key.Up or Key.Down
            or Key.Enter or Key.Escape or Key.Home or Key.End)
        {
            Append($"[Window PreviewKeyDown] {e.Key} Handled={e.Handled} OriginalSource={e.OriginalSource.GetType().Name}");
        }
    }

    // -------------------------
    // Utilities
    // -------------------------
    private static TextBox? FindEditingTextBox(DependencyObject? src)
    {
        if (src is null) return null;
        if (src is TextBox tb) return tb;

        var cur = src;
        while (cur != null)
        {
            if (cur is TextBox t) return t;
            cur = VisualTreeHelper.GetParent(cur);
        }
        return null;
    }

    private static bool IsDescendantOfDataGrid(DependencyObject d)
    {
        var cur = d;
        while (cur != null)
        {
            if (cur is DataGrid) return true;
            cur = VisualTreeHelper.GetParent(cur);
        }
        return false;
    }

    private void Append(string s)
    {
        Log.AppendText(s + Environment.NewLine);
        Log.ScrollToEnd();
    }

    public sealed class Row
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string Size { get; set; } = "";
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
