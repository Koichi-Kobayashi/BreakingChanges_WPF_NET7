using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ContextMenuDetachedOwner;

public partial class MainWindow : Window
{
    private Button? _lastRowButton;
    private ContextMenu? _detachedMenuSnapshot;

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

        List.ItemsSource = Enumerable.Range(1, 500).Select(i => $"Item {i}").ToArray();
        Append("Ready.");
    }

    private void OpenPopup_Click(object sender, RoutedEventArgs e)
    {
        P.IsOpen = true;
        Append("Popup opened. (Try right-click row button)");
    }

    private void ClosePopup_Click(object sender, RoutedEventArgs e)
    {
        P.IsOpen = false;
        Append("Popup closed. (Owner elements are detached from VisualTree)");
    }

    private void RowButton_Loaded(object sender, RoutedEventArgs e)
    {
        _lastRowButton = (Button)sender;

        // Owner にぶら下がるメニューを作って保持
        _lastRowButton.ContextMenu = new ContextMenu
        {
            Items =
            {
                new MenuItem { Header = "Hello" },
                new MenuItem { Header = "World" },
            }
        };
        _detachedMenuSnapshot = _lastRowButton.ContextMenu;
    }

    private void RowButton_RightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is Button b && b.ContextMenu != null)
        {
            b.ContextMenu.PlacementTarget = b;
            b.ContextMenu.IsOpen = true;
            Append("Opened ContextMenu from inside Popup (normal case).");
        }
    }

    private void OpenDetachedMenu_Click(object sender, RoutedEventArgs e)
    {
        if (_lastRowButton is null || _detachedMenuSnapshot is null)
        {
            Append("Row button not captured yet. Open the popup first.");
            return;
        }

        bool fix = Fix.IsChecked == true;

        Append($"Try open detached menu. Fix={fix}. Owner.IsLoaded={_lastRowButton.IsLoaded} Owner.IsVisible={_lastRowButton.IsVisible} Popup.IsOpen={P.IsOpen}");

        try
        {
            if (!fix)
            {
                // BAD: ツリー外の Owner に紐づいたメニューを無理やり開く
                _detachedMenuSnapshot.PlacementTarget = _lastRowButton;
                _detachedMenuSnapshot.Placement = PlacementMode.Bottom;
                _detachedMenuSnapshot.IsOpen = true;
                Append("BAD: ContextMenu.IsOpen=true on detached PlacementTarget.");
                return;
            }

            // FIX: Owner がツリー外なら、新しいメニューを作って Window を target にする
            if (!_lastRowButton.IsLoaded || !P.IsOpen)
            {
                var cm = new ContextMenu
                {
                    Items =
                    {
                        new MenuItem { Header = "FIX: Menu created fresh" },
                        new MenuItem { Header = "PlacementTarget = Window" },
                    }
                };
                cm.PlacementTarget = this;
                cm.Placement = PlacementMode.MousePoint;
                cm.IsOpen = true;
                Append("FIX: Opened fresh ContextMenu with PlacementTarget=Window (MousePoint).");
                return;
            }

            // まだツリー内なら普通に
            _detachedMenuSnapshot.PlacementTarget = _lastRowButton;
            _detachedMenuSnapshot.Placement = PlacementMode.Bottom;
            _detachedMenuSnapshot.IsOpen = true;
            Append("FIX: Owner is in tree -> opened normally.");
        }
        catch (Exception ex)
        {
            Append("EX: " + ex.GetType().Name + " / " + ex.Message);
        }
    }

    private void Append(string s)
    {
        Log.AppendText(s + Environment.NewLine);
        Log.ScrollToEnd();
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
