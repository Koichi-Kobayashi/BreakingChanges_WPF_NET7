using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.ObjectModel;
using System.Windows;

namespace ComboBoxToolTipContainerVsTemplate;

public partial class MainWindow : Window
{
    public ObservableCollection<Item> Items { get; } = new();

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

        Items.Add(new Item("Home", "This is a tooltip for Home"));
        Items.Add(new Item("Work", "This is a tooltip for Work"));
        Items.Add(new Item("Hobby", "This is a tooltip for Hobby"));
        Items.Add(new Item("日本語", "日本語のツールチップも確認できます"));
        Items.Add(new Item("Emoji 😀", "Tooltip with emoji 😀"));

        DataContext = this;

        Append("Ready. Open dropdown and hover items to see tooltip behavior.");
    }

    private void Append(string s)
    {
        Log.AppendText(s + Environment.NewLine);
        Log.ScrollToEnd();
    }

    public sealed record Item(string Name, string Description);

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
