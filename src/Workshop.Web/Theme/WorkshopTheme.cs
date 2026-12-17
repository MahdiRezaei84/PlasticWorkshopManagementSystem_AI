using MudBlazor;

namespace Workshop.Web.Theme
{
    public static class WorkshopTheme
    {
        public const int SpacingUnitPx = 8;

        public const string ControlRadius = "8px";

        public const string SurfaceRadius = "12px";

        private const int ShadowLevels = 26;

        private static readonly string[] FontFamily = ["Vazirmatn", "Tahoma", "sans-serif"];

        public static MudTheme Theme { get; } = new()
        {
            PaletteLight = CreateLightPalette(),
            PaletteDark = CreateDarkPalette(),
            Typography = CreateTypography(),
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = ControlRadius,
                DrawerWidthRight = "264px",
                DrawerMiniWidthRight = "72px",
                AppbarHeight = "64px",
            },
            Shadows = CreateShadows(),
        };

        // Primary = recycling green, Warning = unfinalized only, Error = delete, errors and "they are owed" balances,
        // Success = "we are owed" balances.
        private static PaletteLight CreateLightPalette() => new()
        {
            Primary = "#059669",
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#475569",
            Tertiary = "#7C3AED",
            Info = "#0284C7",
            Success = "#059669",
            Warning = "#D97706",
            Error = "#DC2626",
            Dark = "#0F172A",
            Background = "#F4F6F8",
            BackgroundGray = "#EEF1F4",
            Surface = "#FFFFFF",
            DrawerBackground = "#1E293B",
            DrawerText = "#CBD5E1",
            DrawerIcon = "#94A3B8",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#1F2937",
            TextPrimary = "#1F2937",
            TextSecondary = "#6B7280",
            TextDisabled = "#9CA3AF",
            ActionDefault = "#6B7280",
            LinesDefault = "#E5E7EB",
            LinesInputs = "#D1D5DB",
            TableLines = "#E5E7EB",
            TableHover = "#F0FDF4",
            TableStriped = "#F9FAFB",
            Divider = "#E5E7EB",
            DividerLight = "#F3F4F6",
            Skeleton = "#E5E7EB",
            OverlayDark = "rgba(15,23,42,0.5)",
        };

        private static PaletteDark CreateDarkPalette() => new()
        {
            Primary = "#34D399",
            PrimaryContrastText = "#062C21",
            Secondary = "#94A3B8",
            Tertiary = "#A78BFA",
            Info = "#38BDF8",
            Success = "#34D399",
            Warning = "#FBBF24",
            Error = "#F87171",
            Dark = "#0A0F1A",
            Background = "#0B1220",
            BackgroundGray = "#0F1726",
            Surface = "#111827",
            DrawerBackground = "#0A0F1A",
            DrawerText = "#CBD5E1",
            DrawerIcon = "#94A3B8",
            AppbarBackground = "#111827",
            AppbarText = "#E5E7EB",
            TextPrimary = "#E5E7EB",
            TextSecondary = "#9CA3AF",
            TextDisabled = "#6B7280",
            ActionDefault = "#9CA3AF",
            LinesDefault = "#1F2937",
            LinesInputs = "#374151",
            TableLines = "#1F2937",
            TableHover = "#13251F",
            TableStriped = "#0F1726",
            Divider = "#1F2937",
            DividerLight = "#182032",
            Skeleton = "#1F2937",
            OverlayDark = "rgba(0,0,0,0.6)",
        };

        // Fixed scale: H5 = page title, H6 = card title, Body1/Body2 = body, Caption = small text.
        private static Typography CreateTypography() => new()
        {
            Default = new DefaultTypography { FontFamily = FontFamily, FontSize = "0.875rem", LineHeight = "1.7" },
            H5 = new H5Typography { FontFamily = FontFamily, FontSize = "1.375rem", FontWeight = "700", LineHeight = "1.5" },
            H6 = new H6Typography { FontFamily = FontFamily, FontSize = "1.0625rem", FontWeight = "600", LineHeight = "1.6" },
            Subtitle1 = new Subtitle1Typography { FontFamily = FontFamily, FontSize = "0.9375rem", FontWeight = "600" },
            Subtitle2 = new Subtitle2Typography { FontFamily = FontFamily, FontSize = "0.875rem", FontWeight = "600" },
            Body1 = new Body1Typography { FontFamily = FontFamily, FontSize = "0.9375rem", LineHeight = "1.75" },
            Body2 = new Body2Typography { FontFamily = FontFamily, FontSize = "0.875rem", LineHeight = "1.7" },
            Button = new ButtonTypography { FontFamily = FontFamily, FontSize = "0.875rem", FontWeight = "600", TextTransform = "none" },
            Caption = new CaptionTypography { FontFamily = FontFamily, FontSize = "0.75rem", LineHeight = "1.6" },
            Overline = new OverlineTypography { FontFamily = FontFamily, FontSize = "0.75rem", FontWeight = "600", TextTransform = "none" },
        };

        // Soft, minimal shadows: surfaces are separated mostly by background color and borders.
        private static Shadow CreateShadows()
        {
            var elevation = new string[ShadowLevels];
            elevation[0] = "none";
            for (var level = 1; level < ShadowLevels; level++)
            {
                elevation[level] = $"0 {level}px {level * 3}px rgba(15,23,42,0.06), 0 1px 2px rgba(15,23,42,0.04)";
            }

            return new Shadow { Elevation = elevation };
        }
    }
}
