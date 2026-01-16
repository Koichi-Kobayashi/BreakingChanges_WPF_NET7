using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace DragDropTextFormats;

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

        Append("Ready. Select text in left TextBox and drag to Drop Area.");
    }

    private void DropArea_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void DropArea_Drop(object sender, DragEventArgs e)
    {
        bool fix = Fix.IsChecked == true;

        Append("---- DROP ----");
        Append("Formats: " + string.Join(", ", e.Data.GetFormats()));

        string? s = null;

        if (!fix)
        {
            // BAD: StringFormat だけ前提
            if (e.Data.GetDataPresent(DataFormats.StringFormat))
                s = e.Data.GetData(DataFormats.StringFormat) as string;

            Append("BAD mode: DataFormats.StringFormat only");
        }
        else
        {
            // FIX: UnicodeText/Text/StringFormat の順で拾う
            if (e.Data.GetDataPresent(DataFormats.UnicodeText))
                s = e.Data.GetData(DataFormats.UnicodeText) as string;
            else if (e.Data.GetDataPresent(DataFormats.Text))
                s = e.Data.GetData(DataFormats.Text) as string;
            else if (e.Data.GetDataPresent(DataFormats.StringFormat))
                s = e.Data.GetData(DataFormats.StringFormat) as string;

            Append("FIX mode: UnicodeText/Text/StringFormat");
        }

        Append(s is null ? "Result: <null>" : "Result: " + s.Replace("\n", "\\n"));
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
