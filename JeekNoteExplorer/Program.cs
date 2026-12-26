using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Jeek.Avalonia.Localization;
using JeekTools;
using JeekTools.Update;

namespace JeekNoteExplorer;

sealed class Program : Application
{
#if DEBUG
    internal static TrayIcon? DebugTrayIcon { get; private set; }
    internal static NativeMenuItem? DebugTrayExitItem { get; private set; }
#endif

    [STAThread]
    private static int Main(string[] args)
    {
        if (SelfUpdateApplier.TryHandleApplyUpdate(args, out var code, path => IsPayload(args[1], path))) return code;
        try { return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args); }
        finally { LogManager.Shutdown(); }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Program>()
            .UsePlatformDetect()
            .With(new Win32PlatformOptions
            {
                RenderingMode = [Win32RenderingMode.Software],
                CompositionMode = [Win32CompositionMode.RedirectionSurface],
            })
            .With(new FontManagerOptions
            {
                DefaultFamilyName = "Microsoft YaHei UI",
                FontFallbacks =
                [
                    new FontFallback { FontFamily = new FontFamily("Microsoft YaHei") },
                    new FontFallback { FontFamily = new FontFamily("Segoe UI") },
                ],
            });

    private static bool IsPayload(string target, string path)
    {
        var relative = path.Replace('\\', '/');
        return (SelfUpdateApplier.IsDefaultPayloadFile(relative)
                || relative.Equals("Data/Languages.tab", StringComparison.OrdinalIgnoreCase))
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
            Localizer.SetLocalizer(new TabLocalizer(Path.Combine(AppSettings.ExeDirectory, "Data", "Languages.tab"))
            {
                FallbackLanguage = "en",
            });
            AppSettings.ApplyLanguage(Settings.Language);
            var window = new MainWindow();
            desktop.MainWindow = window;
            var exit = new NativeMenuItem(Localizer.Get(LocKeys.TrayExit));
            exit.Click += (_, _) => desktop.Shutdown();
            var tray = new TrayIcon
            {
                Icon = window.Icon, ToolTipText = Localizer.Get(LocKeys.AppTitle),
                Menu = new NativeMenu { Items = { exit } }, IsVisible = true,
            };
            tray.Clicked += (_, _) => window.ShowApp();
            TrayIcon.SetIcons(this, [tray]);
            void RefreshTray()
            {
                tray.ToolTipText = Localizer.Get(LocKeys.AppTitle);
                exit.Header = Localizer.Get(LocKeys.TrayExit);
            }
            void OnLanguageChanged(object? sender, EventArgs args)
            {
                if (Dispatcher.UIThread.CheckAccess()) RefreshTray();
                else Dispatcher.UIThread.Post(RefreshTray);
            }
            Localizer.LanguageChanged += OnLanguageChanged;
#if DEBUG
            DebugTrayIcon = tray;
            DebugTrayExitItem = exit;
#endif
            var servers = McpServers.Start(window);
            desktop.Exit += (_, _) =>
            {
                Localizer.LanguageChanged -= OnLanguageChanged;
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
