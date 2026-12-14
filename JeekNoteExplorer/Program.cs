using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using JeekTools;
using JeekTools.Update;

namespace JeekNoteExplorer;

sealed class Program : Application
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (SelfUpdateApplier.TryHandleApplyUpdate(args, out var code, path => IsPayload(args[1], path))) return code;
        try { return AppBuilder.Configure<Program>().UsePlatformDetect().StartWithClassicDesktopLifetime(args); }
        finally { LogManager.Shutdown(); }
    }

    private static bool IsPayload(string target, string path)
    {
        var relative = path.Replace('\\', '/');
        return SelfUpdateApplier.IsDefaultPayloadFile(relative)
            && !relative.StartsWith("Config/", StringComparison.OrdinalIgnoreCase)
            && !relative.StartsWith("Logs/", StringComparison.OrdinalIgnoreCase)
            && !(relative.StartsWith("NewFiles/", StringComparison.OrdinalIgnoreCase)
                 && File.Exists(Path.Combine(target, relative)));
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        AppTheme.Register(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            AppSettings.Load();
            var window = new MainWindow();
            desktop.MainWindow = window;
            var exit = new NativeMenuItem("Exit");
            exit.Click += (_, _) => desktop.Shutdown();
            var tray = new TrayIcon
            {
                Icon = window.Icon, ToolTipText = "Jeek Note",
                Menu = new NativeMenu { Items = { exit } }, IsVisible = true,
            };
            tray.Clicked += (_, _) => window.ShowApp();
            TrayIcon.SetIcons(this, [tray]);
            var servers = McpServers.Start(window);
            desktop.Exit += (_, _) =>
            {
                window.SaveSelection();
                RootFolder.Stop();
                AppSettings.StopRoamingWatcher();
                foreach (var host in servers) host.Stop();
                tray.Dispose();
                window.Stop();
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}
