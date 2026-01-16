using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace FocusVisualGlobalOverride;

public partial class MainWindow : Window
{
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

        ApplyMode();
        Append("Ready. Press Tab to move focus; watch focus visuals.");
    }

    private void ApplyMode_Click(object sender, RoutedEventArgs e) => ApplyMode();

    private void ApplyMode()
    {
        bool fix = Fix.IsChecked == true;

        Resources.Clear();

        // A) BAD: "system key override" only (期待: 全部変わる)
        if (!fix)
        {
            // グローバル上書きのつもり
            Resources[SystemParameters.FocusVisualStyleKey] = CreateFocusAdornerStyle(borderThickness: 0); // none
            Append("BAD: Overrode SystemParameters.FocusVisualStyleKey to 'none'.");

            // しかし B は explicit style で FocusVisualStyle を明示しているので残る
            Resources["ExplicitFocusStyle"] = CreateExplicitControlStyleWithOwnFocusVisual();
            Append("BAD: ExplicitFocusStyle sets its own FocusVisualStyle -> ignores global override.");
            return;
        }

        // B) FIX: implicit Control style forces FocusVisualStyle for most controls
        var implicitControl = new Style(typeof(Control));
        implicitControl.Setters.Add(new Setter(Control.FocusVisualStyleProperty, CreateFocusAdornerStyle(borderThickness: 0))); // none
        Resources.Add(typeof(Control), implicitControl);
        Append("FIX: Implicit Style(typeof(Control)) forces FocusVisualStyle = none.");

        // FIX: explicit style should also follow policy (no focus visual here)
        Resources["ExplicitFocusStyle"] = CreateExplicitControlStyleFollowingPolicy();
        Append("FIX: ExplicitFocusStyle also follows policy (no focus visual).");
    }

    private static Style CreateExplicitControlStyleWithOwnFocusVisual()
    {
        var s = new Style(typeof(Control));
        s.Setters.Add(new Setter(Control.FocusVisualStyleProperty, CreateFocusAdornerStyle(borderThickness: 2))); // visible
        return s;
    }

    private static Style CreateExplicitControlStyleFollowingPolicy()
    {
        var s = new Style(typeof(Control));
        s.Setters.Add(new Setter(Control.FocusVisualStyleProperty, CreateFocusAdornerStyle(borderThickness: 0))); // none
        return s;
    }

    private static Style CreateFocusAdornerStyle(int borderThickness)
    {
        // FocusVisualStyle is a Style for Control (applies as an adorner template)
        var s = new Style(typeof(Control));

        var template = new ControlTemplate(typeof(Control));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(borderThickness));
        border.SetValue(Border.BorderBrushProperty, SystemColors.HighlightBrush);
        border.SetValue(Border.MarginProperty, new Thickness(1));
        template.VisualTree = border;

        s.Setters.Add(new Setter(Control.TemplateProperty, template));
        return s;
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
