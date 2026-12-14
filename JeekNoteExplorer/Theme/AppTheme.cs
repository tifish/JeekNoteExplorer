using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;

namespace JeekNoteExplorer;

internal static class AppTheme
{
    public const string WindowMicaBg = "AppWindowMicaBg";
    public const string WindowFallbackBg = "AppWindowFallbackBg";
    public const string CardSurfaceBg = "AppCardSurfaceBg";
    public const string ElevatedSurfaceBg = "AppElevatedSurfaceBg";
    public const string SubtleSurfaceBg = "AppSubtleSurfaceBg";
    public const string BorderSubtleBrush = "AppBorderSubtleBrush";
    public const string DividerBrush = "AppDividerBrush";
    public const string IndentGuideBrush = "AppIndentGuideBrush";

    public const string ItemHoverBg = "AppItemHoverBg";
    public const string ItemSelectedBg = "AppItemSelectedBg";
    public const string ItemSelectedHoverBg = "AppItemSelectedHoverBg";
    public const string ItemSelectedInactiveBg = "AppItemSelectedInactiveBg";

    public const string AccentBrush = "AppAccentBrush";
    public const string AccentHoverBg = "AppAccentHoverBg";
    public const string AccentSoftBg = "AppAccentSoftBg";
    public const string AccentForegroundBrush = "AppAccentForegroundBrush";

    public const string TextPrimaryBrush = "AppTextPrimaryBrush";
    public const string TextSecondaryBrush = "AppTextSecondaryBrush";
    public const string TextMutedBrush = "AppTextMutedBrush";

    public const string MatchHighlightBg = "AppMatchHighlightBg";
    public const string MatchHighlightFg = "AppMatchHighlightFg";
    public const string PinyinBadgeBg = "AppPinyinBadgeBg";
    public const string PinyinBadgeFg = "AppPinyinBadgeFg";

    public const string IconFolderBrush = "AppIconFolderBrush";
    public const string IconFolderLinkBrush = "AppIconFolderLinkBrush";
    public const string IconMarkdownBrush = "AppIconMarkdownBrush";
    public const string IconTextBrush = "AppIconTextBrush";
    public const string IconCodeBrush = "AppIconCodeBrush";
    public const string IconImageBrush = "AppIconImageBrush";
    public const string IconPdfBrush = "AppIconPdfBrush";
    public const string IconFileBrush = "AppIconFileBrush";

    public const string InfoFg = "AppInfoFg";
    public const string InfoBg = "AppInfoBg";
    public const string SuccessFg = "AppSuccessFg";
    public const string SuccessBg = "AppSuccessBg";
    public const string WarningFg = "AppWarningFg";
    public const string WarningBg = "AppWarningBg";
    public const string WarningBorder = "AppWarningBorder";
    public const string ErrorFg = "AppErrorFg";
    public const string ErrorBg = "AppErrorBg";
    public const string ErrorBorder = "AppErrorBorder";
    public const string DangerButtonBg = "AppDangerButtonBg";
    public const string DangerButtonHoverBg = "AppDangerButtonHoverBg";
    public const string DangerButtonFg = "AppDangerButtonFg";

    public static readonly FontFamily UiFont = new("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI, sans-serif");

    public static void Register(Application app)
    {
        app.Resources.ThemeDictionaries[ThemeVariant.Light] = CreateLightDictionary();
        app.Resources.ThemeDictionaries[ThemeVariant.Dark] = CreateDarkDictionary();

        AddCardStyles(app.Styles);
        AddListBoxStyles(app.Styles);
        AddScopePillStyles(app.Styles);
        AddButtonStyles(app.Styles);
        AddInputStyles(app.Styles);
        AddBadgeStyles(app.Styles);
    }

    public static void ApplyWindowChrome(Window window)
    {
        window.FontFamily = UiFont;
        window.TransparencyLevelHint =
        [
            WindowTransparencyLevel.Mica,
            WindowTransparencyLevel.AcrylicBlur,
            WindowTransparencyLevel.None,
        ];
        window[!Window.TransparencyBackgroundFallbackProperty] = Dyn(WindowFallbackBg);
        window[!TemplatedControl.BackgroundProperty] = Dyn(WindowMicaBg);
        window[!TemplatedControl.ForegroundProperty] = Dyn(TextPrimaryBrush);
    }

    public static DynamicResourceExtension Dyn(string key) => new(key);

    private static SolidColorBrush Brush(string hex) => new(Color.Parse(hex));

    private static ResourceDictionary CreateLightDictionary() => new()
    {
        // High-clarity frosted tint: allows subtle Win11 Mica warmth while keeping RenderTargetBitmap crisp.
        [WindowMicaBg] = Brush("#EEF3F6FA"),
        [WindowFallbackBg] = Brush("#F3F6FA"),
        [CardSurfaceBg] = Brush("#FFFFFF"),
        [ElevatedSurfaceBg] = Brush("#F8FAFD"),
        [SubtleSurfaceBg] = Brush("#EDF1F7"),
        [BorderSubtleBrush] = Brush("#DCE2EC"),
        [DividerBrush] = Brush("#E6EBF2"),
        [IndentGuideBrush] = Brush("#E3E8F0"),

        [ItemHoverBg] = Brush("#F1F5FB"),
        [ItemSelectedBg] = Brush("#E4EFFD"),
        [ItemSelectedHoverBg] = Brush("#D9E8FC"),
        [ItemSelectedInactiveBg] = Brush("#ECEFF5"),

        [AccentBrush] = Brush("#0F6CBD"),
        [AccentHoverBg] = Brush("#115EA3"),
        [AccentSoftBg] = Brush("#E6F2FC"),
        [AccentForegroundBrush] = Brush("#FFFFFF"),

        [TextPrimaryBrush] = Brush("#18202C"),
        [TextSecondaryBrush] = Brush("#526075"),
        [TextMutedBrush] = Brush("#7A889E"),

        [MatchHighlightBg] = Brush("#FFF0A6"),
        [MatchHighlightFg] = Brush("#1C1706"),
        [PinyinBadgeBg] = Brush("#E8F2FE"),
        [PinyinBadgeFg] = Brush("#0F6CBD"),

        [IconFolderBrush] = Brush("#D88918"),
        [IconFolderLinkBrush] = Brush("#0E8A7D"),
        [IconMarkdownBrush] = Brush("#1B6AC9"),
        [IconTextBrush] = Brush("#5A6B82"),
        [IconCodeBrush] = Brush("#7B4CE2"),
        [IconImageBrush] = Brush("#1C8A56"),
        [IconPdfBrush] = Brush("#C93B3B"),
        [IconFileBrush] = Brush("#6A788E"),

        [InfoFg] = Brush("#0F6CBD"),
        [InfoBg] = Brush("#EBF5FF"),
        [SuccessFg] = Brush("#107C41"),
        [SuccessBg] = Brush("#E8F7EE"),
        [WarningFg] = Brush("#9A5E00"),
        [WarningBg] = Brush("#FFF6E0"),
        [WarningBorder] = Brush("#E8C478"),
        [ErrorFg] = Brush("#C42B1C"),
        [ErrorBg] = Brush("#FDECEC"),
        [ErrorBorder] = Brush("#E8A099"),
        [DangerButtonBg] = Brush("#C42B1C"),
        [DangerButtonHoverBg] = Brush("#A82316"),
        [DangerButtonFg] = Brush("#FFFFFF"),
    };

    private static ResourceDictionary CreateDarkDictionary() => new()
    {
        [WindowMicaBg] = Brush("#EE181B21"),
        [WindowFallbackBg] = Brush("#181B21"),
        [CardSurfaceBg] = Brush("#21252E"),
        [ElevatedSurfaceBg] = Brush("#262B35"),
        [SubtleSurfaceBg] = Brush("#2C323E"),
        [BorderSubtleBrush] = Brush("#343B49"),
        [DividerBrush] = Brush("#2E3440"),
        [IndentGuideBrush] = Brush("#323947"),

        [ItemHoverBg] = Brush("#2A303C"),
        [ItemSelectedBg] = Brush("#243752"),
        [ItemSelectedHoverBg] = Brush("#2A4161"),
        [ItemSelectedInactiveBg] = Brush("#2B303B"),

        [AccentBrush] = Brush("#58A6FF"),
        [AccentHoverBg] = Brush("#74B6FF"),
        [AccentSoftBg] = Brush("#1E334D"),
        [AccentForegroundBrush] = Brush("#0C131C"),

        [TextPrimaryBrush] = Brush("#EDF2F7"),
        [TextSecondaryBrush] = Brush("#A5B2C4"),
        [TextMutedBrush] = Brush("#78859A"),

        [MatchHighlightBg] = Brush("#5B4712"),
        [MatchHighlightFg] = Brush("#FFE694"),
        [PinyinBadgeBg] = Brush("#213854"),
        [PinyinBadgeFg] = Brush("#7CC0FF"),

        [IconFolderBrush] = Brush("#EBB04A"),
        [IconFolderLinkBrush] = Brush("#4DD0C1"),
        [IconMarkdownBrush] = Brush("#66B0FF"),
        [IconTextBrush] = Brush("#9AA8BC"),
        [IconCodeBrush] = Brush("#B589FF"),
        [IconImageBrush] = Brush("#52C98A"),
        [IconPdfBrush] = Brush("#F27676"),
        [IconFileBrush] = Brush("#8F9CB0"),

        [InfoFg] = Brush("#66B0FF"),
        [InfoBg] = Brush("#1B2F47"),
        [SuccessFg] = Brush("#57D188"),
        [SuccessBg] = Brush("#183626"),
        [WarningFg] = Brush("#F2B84B"),
        [WarningBg] = Brush("#3B2D14"),
        [WarningBorder] = Brush("#6E5221"),
        [ErrorFg] = Brush("#FF7B72"),
        [ErrorBg] = Brush("#3E1D1F"),
        [ErrorBorder] = Brush("#7A3636"),
        [DangerButtonBg] = Brush("#D13428"),
        [DangerButtonHoverBg] = Brush("#E3473B"),
        [DangerButtonFg] = Brush("#FFFFFF"),
    };

    private static void AddCardStyles(Styles styles)
    {
        styles.Add(new Style(x => x.OfType<Border>().Class("card"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Dyn(CardSurfaceBg)),
                new Setter(Border.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1)),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(10)),
            },
        });

        styles.Add(new Style(x => x.OfType<Border>().Class("subtle-surface"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Dyn(SubtleSurfaceBg)),
                new Setter(Border.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1)),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(6)),
            },
        });

        styles.Add(new Style(x => x.OfType<Border>().Class("error-banner"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Dyn(ErrorBg)),
                new Setter(Border.BorderBrushProperty, Dyn(ErrorBorder)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1)),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(8)),
                new Setter(Border.PaddingProperty, new Thickness(12, 8)),
            },
        });
    }

    private static void AddListBoxStyles(Styles styles)
    {
        styles.Add(new Style(x => x.OfType<ListBox>().Class("note-tree"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(4)),
            },
        });

        var itemTemplate = new FuncControlTemplate<ListBoxItem>((item, scope) =>
        {
            var accentBar = new Border
            {
                Name = "PART_AccentBar",
                Width = 3,
                Height = 16,
                CornerRadius = new CornerRadius(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 0, 0),
            };
            scope.Register(accentBar.Name, accentBar);

            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                Margin = new Thickness(7, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            presenter[!ContentPresenter.ContentProperty] = new TemplateBinding(ContentControl.ContentProperty);
            presenter[!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentControl.ContentTemplateProperty);
            scope.Register(presenter.Name, presenter);

            var border = new Border
            {
                Name = "PART_ItemBorder",
                CornerRadius = new CornerRadius(6),
                Child = new Grid { Children = { accentBar, presenter } },
            };
            scope.Register(border.Name, border);
            return border;
        });

        var itemTheme = new ControlTheme(typeof(ListBoxItem))
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, 30.0),
                new Setter(Layoutable.HeightProperty, 30.0),
                new Setter(Layoutable.MarginProperty, new Thickness(0, 1)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(0)),
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
                new Setter(TemplatedControl.TemplateProperty, itemTemplate),
            },
            Children =
            {
                new Style(x => x.Nesting().Template().OfType<Border>().Name("PART_ItemBorder"))
                {
                    Setters = { new Setter(Border.BackgroundProperty, Brushes.Transparent) },
                },
                new Style(x => x.Nesting().Template().OfType<Border>().Name("PART_AccentBar"))
                {
                    Setters =
                    {
                        new Setter(Visual.IsVisibleProperty, false),
                        new Setter(Border.BackgroundProperty, Dyn(AccentBrush)),
                    },
                },
                new Style(x => x.Nesting().Class(":pointerover").Template().OfType<Border>().Name("PART_ItemBorder"))
                {
                    Setters = { new Setter(Border.BackgroundProperty, Dyn(ItemHoverBg)) },
                },
                new Style(x => x.Nesting().Class(":selected").Template().OfType<Border>().Name("PART_ItemBorder"))
                {
                    Setters = { new Setter(Border.BackgroundProperty, Dyn(ItemSelectedBg)) },
                },
                new Style(x => x.Nesting().Class(":selected").Class(":pointerover").Template().OfType<Border>().Name("PART_ItemBorder"))
                {
                    Setters = { new Setter(Border.BackgroundProperty, Dyn(ItemSelectedHoverBg)) },
                },
                new Style(x => x.Nesting().Class(":selected").Template().OfType<Border>().Name("PART_AccentBar"))
                {
                    Setters =
                    {
                        new Setter(Visual.IsVisibleProperty, true),
                        new Setter(Border.BackgroundProperty, Dyn(AccentBrush)),
                    },
                },
            },
        };

        styles.Add(new Style(x => x.OfType<ListBox>().Class("note-tree"))
        {
            Setters =
            {
                new Setter(ItemsControl.ItemContainerThemeProperty, itemTheme),
            },
        });

        // De-emphasize selection when the tree does not have keyboard focus.
        styles.Add(new Style(x => x.OfType<ListBox>().Class("note-tree").Not(s => s.Class(":focus-within"))
            .Descendant().OfType<ListBoxItem>().Class(":selected").Template().OfType<Border>().Name("PART_ItemBorder"))
        {
            Setters = { new Setter(Border.BackgroundProperty, Dyn(ItemSelectedInactiveBg)) },
        });

        styles.Add(new Style(x => x.OfType<ListBox>().Class("note-tree").Not(s => s.Class(":focus-within"))
            .Descendant().OfType<ListBoxItem>().Class(":selected").Template().OfType<Border>().Name("PART_AccentBar"))
        {
            Setters = { new Setter(Border.BackgroundProperty, Dyn(TextMutedBrush)) },
        });
    }

    private static void AddScopePillStyles(Styles styles)
    {
        var pillTemplate = new FuncControlTemplate<CheckBox>((cb, scope) =>
        {
            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            presenter[!ContentPresenter.ContentProperty] = new TemplateBinding(ContentControl.ContentProperty);
            presenter[!ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentControl.ContentTemplateProperty);
            scope.Register(presenter.Name, presenter);

            var border = new Border
            {
                Name = "PART_PillBorder",
                CornerRadius = new CornerRadius(17),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(11, 0),
                MinHeight = 34,
                Height = 34,
                Child = presenter,
            };
            border[!Border.BackgroundProperty] = new TemplateBinding(TemplatedControl.BackgroundProperty);
            border[!Border.BorderBrushProperty] = new TemplateBinding(TemplatedControl.BorderBrushProperty);
            scope.Register(border.Name, border);
            return border;
        });

        styles.Add(new Style(x => x.OfType<CheckBox>().Class("scope-pill"))
        {
            Setters =
            {
                new Setter(TemplatedControl.TemplateProperty, pillTemplate),
                new Setter(TemplatedControl.BackgroundProperty, Dyn(SubtleSurfaceBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(TextSecondaryBrush)),
                new Setter(TemplatedControl.FontSizeProperty, 12.5),
                new Setter(TemplatedControl.FontWeightProperty, FontWeight.Medium),
                new Setter(Layoutable.MinWidthProperty, 72.0),
                new Setter(InputElement.CursorProperty, new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)),
            },
        });

        styles.Add(new Style(x => x.OfType<CheckBox>().Class("scope-pill").Class(":pointerover"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(ItemHoverBg)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(TextPrimaryBrush)),
            },
        });

        styles.Add(new Style(x => x.OfType<CheckBox>().Class("scope-pill").Class(":checked"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(AccentSoftBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(AccentBrush)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(AccentBrush)),
            },
        });

        styles.Add(new Style(x => x.OfType<CheckBox>().Class("scope-pill").Class(":checked").Class(":pointerover"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(ItemSelectedBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(AccentBrush)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(AccentBrush)),
            },
        });
    }

    private static void AddButtonStyles(Styles styles)
    {
        // Borderless ghost icon button (toolbar, clear button, hotkey actions, open dir).
        styles.Add(new Style(x => x.OfType<Button>().Class("icon-ghost"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderBrushProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(TextSecondaryBrush)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(5)),
                new Setter(Layoutable.MinWidthProperty, 28.0),
                new Setter(Layoutable.MinHeightProperty, 28.0),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(ContentControl.VerticalContentAlignmentProperty, VerticalAlignment.Center),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("icon-ghost").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Dyn(ItemHoverBg)),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(TextPrimaryBrush)),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("icon-ghost").Class(":pressed")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters = { new Setter(ContentPresenter.BackgroundProperty, Dyn(ItemSelectedBg)) },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("icon-ghost").Class(":disabled"))
        {
            Setters = { new Setter(Visual.OpacityProperty, 0.36) },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("icon-ghost").Class(":disabled")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Brushes.Transparent),
                new Setter(ContentPresenter.BorderBrushProperty, Brushes.Transparent),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(TextMutedBrush)),
            },
        });

        // Compact inline chevron button for tree folders.
        styles.Add(new Style(x => x.OfType<Button>().Class("tree-chevron"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderBrushProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(4)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(0)),
                new Setter(Layoutable.WidthProperty, 20.0),
                new Setter(Layoutable.HeightProperty, 20.0),
                new Setter(Layoutable.MinWidthProperty, 20.0),
                new Setter(Layoutable.MinHeightProperty, 20.0),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(ContentControl.VerticalContentAlignmentProperty, VerticalAlignment.Center),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("tree-chevron").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters = { new Setter(ContentPresenter.BackgroundProperty, Dyn(SubtleSurfaceBg)) },
        });

        // Primary accent action button.
        styles.Add(new Style(x => x.OfType<Button>().Class("primary"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(AccentBrush)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(AccentForegroundBrush)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(AccentBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(14, 6)),
                new Setter(TemplatedControl.FontWeightProperty, FontWeight.SemiBold),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("primary").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Dyn(AccentHoverBg)),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(AccentForegroundBrush)),
            },
        });

        // Secondary bordered surface button.
        styles.Add(new Style(x => x.OfType<Button>().Class("secondary"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(CardSurfaceBg)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(TextPrimaryBrush)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(12, 6)),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("secondary").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Dyn(ItemHoverBg)),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(TextPrimaryBrush)),
            },
        });

        // Destructive danger button.
        styles.Add(new Style(x => x.OfType<Button>().Class("danger"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(DangerButtonBg)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(DangerButtonFg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(DangerButtonBg)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(14, 6)),
                new Setter(TemplatedControl.FontWeightProperty, FontWeight.SemiBold),
                new Setter(ContentControl.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("danger").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Dyn(DangerButtonHoverBg)),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(DangerButtonFg)),
            },
        });

        // Compact status-bar hotkey badge button.
        styles.Add(new Style(x => x.OfType<Button>().Class("hotkey-badge"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(SubtleSurfaceBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(TextSecondaryBrush)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(11)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(8, 2)),
                new Setter(Layoutable.MinHeightProperty, 22.0),
                new Setter(TemplatedControl.FontSizeProperty, 11.5),
                new Setter(InputElement.CursorProperty, new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("hotkey-badge").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Dyn(ItemHoverBg)),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(TextPrimaryBrush)),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("hotkey-badge").Class("warning"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(WarningBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(WarningBorder)),
                new Setter(TemplatedControl.ForegroundProperty, Dyn(WarningFg)),
            },
        });

        styles.Add(new Style(x => x.OfType<Button>().Class("hotkey-badge").Class("warning").Class(":pointerover")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Dyn(WarningBg)),
                new Setter(ContentPresenter.BorderBrushProperty, Dyn(WarningFg)),
                new Setter(ContentPresenter.ForegroundProperty, Dyn(WarningFg)),
            },
        });
    }

    private static void AddInputStyles(Styles styles)
    {
        styles.Add(new Style(x => x.OfType<TextBox>().Class("search-box"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(CardSurfaceBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(8)),
                new Setter(Layoutable.MinHeightProperty, 34.0),
                new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center),
                new Setter(TemplatedControl.FontSizeProperty, 13.0),
            },
        });

        styles.Add(new Style(x => x.OfType<TextBox>().Class("field-input"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(ElevatedSurfaceBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(Layoutable.MinHeightProperty, 32.0),
                new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center),
            },
        });

        styles.Add(new Style(x => x.OfType<ComboBox>().Class("field-input"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(ElevatedSurfaceBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(6)),
                new Setter(Layoutable.MinHeightProperty, 32.0),
            },
        });

        styles.Add(new Style(x => x.OfType<TextBox>().Class("input-error"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(ErrorFg)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1.5)),
            },
        });

        styles.Add(new Style(x => x.OfType<TextBox>().Class("input-error").Class(":focus")
            .Template().OfType<Border>().Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BorderBrushProperty, Dyn(ErrorFg)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1.5)),
            },
        });

        styles.Add(new Style(x => x.OfType<TextBox>().Class("recording"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Dyn(AccentSoftBg)),
                new Setter(TemplatedControl.BorderBrushProperty, Dyn(AccentBrush)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1.5)),
            },
        });

        styles.Add(new Style(x => x.OfType<TextBox>().Class("recording").Class(":focus")
            .Template().OfType<Border>().Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Dyn(AccentSoftBg)),
                new Setter(Border.BorderBrushProperty, Dyn(AccentBrush)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1.5)),
            },
        });
    }

    private static void AddBadgeStyles(Styles styles)
    {
        styles.Add(new Style(x => x.OfType<Border>().Class("pill-badge"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Dyn(SubtleSurfaceBg)),
                new Setter(Border.BorderBrushProperty, Dyn(BorderSubtleBrush)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1)),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(10)),
                new Setter(Border.PaddingProperty, new Thickness(6, 1)),
            },
        });
    }
}
