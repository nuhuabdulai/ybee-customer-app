using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using YbeeShopManager.Services;

namespace YbeeShopManager.Views;

public static class CustomerNav
{
    public static Action? GoBook;
    public static Action? GoTrack;
    public static Action? GoPrices;
}

public sealed class CustomerMainPage : ContentPage
{
    /// <summary>Section to reopen on after a theme-toggle rebuild.</summary>
    public static int ResumeIndex;
    // Phase 2 shell: left sidebar on wide windows, compact top tab bar on narrow ones.
    private const double WideThreshold = 900;

    private readonly ContentView _host = new();
    private readonly Button[] _tabs;
    private readonly Button[] _navItems;
    private readonly Label[] _navIcons;
    private readonly Label[] _navTexts;
    private readonly View _sidebar;
    private readonly View _topTabs;
    // Lazily constructed on first visit (Phase 7: faster cold start).
    private readonly ContentPage?[] _pages = new ContentPage?[7];

    private ContentPage PageAt(int index) => _pages[index] ??= index switch
    {
        0 => new CustomerDealsPage(),
        1 => new CustomerShopPage(),
        2 => new CustomerPricesPage(),
        3 => new CustomerBookPage(),
        4 => new CustomerTrackPage(),
        5 => new CustomerContactPage(),
        _ => new UpdatePage(),
    };
    private int _current = -1;
    private bool _modeSet;
    private bool _wide = true;
    private readonly Frame _alertBanner = new() { IsVisible = false };
    private readonly Label _alertText = new() { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center };
    private readonly Label _brandSubtitle = new() { Text = "REPAIRS · TECH DEALS · ASOKORE", FontSize = 10, FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };

    public CustomerMainPage()
    {
        Title = "Ybee & DP Repairs";
        BackgroundColor = Theme.PageBg;

        CustomerNav.GoBook = () => SwitchTo(3);
        CustomerNav.GoPrices = () => SwitchTo(2);
        CustomerNav.GoTrack = () => SwitchTo(4);

        string[] labels = { "Deals", "Shop", "Prices", "Book", "Track", "Contact", "Update" };
        // Segoe MDL2 Assets glyphs exist only on Windows; other platforms use
        // emoji/symbols that render everywhere (MDL2 shows as boxes on Android).
        string[] icons = OperatingSystem.IsWindows()
            ? new[] { "\uE80F", "\uE7EE", "\uE8EC", "\uE787", "\uE721", "\uE717", "\uE72C" }
            : new[] { "🏷️", "🛍️", "💲", "🛠️", "🔍", "☎️", "🔄" };

        // ---- Compact top tabs (narrow windows / phones) ----
        _tabs = new Button[labels.Length];
        var tabRow = new HorizontalStackLayout { Spacing = 8, Padding = new Thickness(4, 2) };
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            var btn = new Button
            {
                Text = labels[i],
                FontSize = 13,
                Padding = new Thickness(14, 8),
                CornerRadius = 999,
            };
            btn.Clicked += (_, _) => SwitchTo(idx);
            _tabs[i] = btn;
            tabRow.Children.Add(btn);
        }
        var tabScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = tabRow,
        };
        _topTabs = tabScroll;

        // ---- Left sidebar (wide windows) ----
        _navItems = new Button[labels.Length];
        _navIcons = new Label[labels.Length];
        _navTexts = new Label[labels.Length];
        var menu = new VerticalStackLayout { Spacing = 6, Padding = new Thickness(12, 14, 12, 6) };
        menu.Children.Add(new Label
        {
            Text = "MENU",
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            TextColor = Theme.TextSecondary,
            Margin = new Thickness(8, 0, 0, 4),
        });
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            var icon = new Label
            {
                Text = icons[i],
                FontFamily = OperatingSystem.IsWindows() ? "Segoe MDL2 Assets" : null,
                FontSize = 16,
                WidthRequest = 26,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
            };
            var text = new Label
            {
                Text = labels[i],
                FontSize = 14,
                VerticalTextAlignment = TextAlignment.Center,
            };
            // Focusable Button under a tap-transparent label overlay (MAUI 8 Button has no
            // Content property) — keyboard-focusable with a visible focus ring, same visuals.
            var item = new Button
            {
                CornerRadius = 12,
                BorderWidth = 0,
                Background = Theme.Brush(Colors.Transparent),
                Padding = new Thickness(0),
                HorizontalOptions = LayoutOptions.Fill,
            };
            var overlay = new Frame
            {
                CornerRadius = 12,
                HasShadow = false,
                BorderColor = Colors.Transparent,
                Background = Theme.Brush(Colors.Transparent),
                Padding = new Thickness(12, 10),
                InputTransparent = true,
                Content = new HorizontalStackLayout
                {
                    Spacing = 10,
                    Children = { icon, text },
                },
            };
            var cell = new Grid { Children = { item, overlay } };
            item.Clicked += async (_, _) =>
            {
                SwitchTo(idx);
                await cell.ScaleTo(.98, 80, Easing.CubicOut);
                await cell.ScaleTo(1.0, 150, Easing.CubicOut);
            };
            _navIcons[i] = icon;
            _navTexts[i] = text;
            _navItems[i] = item;
            menu.Children.Add(cell);
        }

        var footer = new Frame
        {
            Margin = new Thickness(12, 6, 12, 14),
            Padding = new Thickness(14, 12),
            CornerRadius = 12,
            HasShadow = false,
            BorderColor = Theme.Border,
            Background = Theme.Brush(Theme.PageBg),
            Content = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label { Text = "☎ 054 272 2170", FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = Theme.BrandDark },
                    new Label { Text = "Asokore · Mon–Sat 8am–7pm", FontSize = 12, TextColor = Theme.TextSecondary },
                    new Label { Text = "Customer app v" + UpdateService.CurrentVersion, FontSize = 11, TextColor = Theme.TextSecondary },
                },
            },
        };
        footer.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await Launcher.OpenAsync("tel:+233542722170"))
        });

        var sidebarGrid = new Grid
        {
            RowDefinitions = new RowDefinitionCollection
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
            },
            Children = { menu, footer },
        };
        Grid.SetRow(footer, 2);

        _sidebar = new Frame
        {
            Padding = new Thickness(0),
            CornerRadius = 0,
            HasShadow = false,
            BorderColor = Theme.Border,
            Background = Theme.Brush(Theme.CardBg),
            WidthRequest = 228,
            Content = sidebarGrid,
        };

        // ---- Brand / title bar (always visible) ----
        // Grid (Auto|Star) so the title text truncates inside its cell on
        // narrow screens instead of overflowing under the theme/call buttons.
        _brandSubtitle.TextColor = Theme.Brand;
        var brandText = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Spacing = 1,
            Children =
            {
                new Label { Text = "Ybee & DP Repairs", FontAttributes = FontAttributes.Bold, FontSize = 17, TextColor = Theme.BrandDark, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 },
                _brandSubtitle,
            }
        };
        var brandRow = new Grid
        {
            Padding = new Thickness(16, 10, 8, 2),
            ColumnSpacing = 10,
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
            },
            Children =
            {
                new Image { Source = "logo_dark.png", HeightRequest = 38, WidthRequest = 38, VerticalOptions = LayoutOptions.Center },
                brandText,
            }
        };
        brandRow.SetColumn(brandRow.Children[0], 0);
        brandRow.SetColumn(brandText, 1);
        var callBtn = new Button
        {
            Text = "☎ Call: 054 272 2170",
            FontSize = 12,
            Padding = new Thickness(12, 7),
            CornerRadius = 999,
            Background = Theme.Brush(Theme.CardBg),
            BorderColor = Theme.Brand,
            BorderWidth = 1.5,
            TextColor = Theme.BrandDark,
            HorizontalOptions = LayoutOptions.End,
        };
        callBtn.Clicked += async (_, _) => await Launcher.OpenAsync("tel:+233542722170");

        var themeBtn = new Button
        {
            Text = Theme.ThemeGlyph,
            FontSize = 15,
            Padding = new Thickness(0),
            WidthRequest = 38,
            HeightRequest = 38,
            CornerRadius = 19,
            Background = Theme.Brush(Theme.CardBg),
            BorderColor = Theme.Brand,
            BorderWidth = 1.5,
            TextColor = Theme.BrandDark,
            VerticalOptions = LayoutOptions.Center,
        };
        ToolTipProperties.SetText(themeBtn, "Theme: " + Theme.ThemeModePref + " (tap to change)");
        themeBtn.Clicked += (_, _) =>
        {
            Theme.CycleThemeMode();
            ResumeIndex = _current;
            Application.Current!.MainPage = new CustomerMainPage();
        };

        var brandGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 8,
            Padding = new Thickness(0, 6, 16, 0),
        };
        brandGrid.Children.Add(brandRow);
        brandGrid.Children.Add(themeBtn);
        brandGrid.Children.Add(callBtn);
        brandGrid.SetColumn(themeBtn, 1);
        brandGrid.SetColumn(callBtn, 2);

        var body = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
            },
            Children = { _sidebar, _host },
        };
        Grid.SetColumn(_sidebar, 0);
        Grid.SetColumn(_host, 1);

        // Repair-ready alert banner (Phase 9): hidden until polling spots a
        // saved job whose status becomes ready/finished.
        _alertBanner.Padding = new Thickness(14, 10);
        _alertBanner.Margin = new Thickness(16, 4, 16, 2);
        _alertBanner.Background = Theme.Brush(Theme.Success);
        _alertBanner.CornerRadius = 12;
        _alertBanner.HasShadow = false;
        _alertBanner.BorderColor = Colors.Transparent;
        _alertBanner.Content = new HorizontalStackLayout
        {
            Spacing = 10,
            Children =
            {
                new Label { Text = "✓", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center },
                _alertText,
                new Label { Text = "Tap to view ›", FontSize = 12, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center },
            }
        };
        _alertBanner.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => { _alertBanner.IsVisible = false; SwitchTo(4); })
        });

        Content = new Grid
        {
            RowDefinitions = new RowDefinitionCollection
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
            },
            Children =
            {
                brandGrid,
                tabScroll,
                _alertBanner,
                body,
            }
        };
        var root = (Grid)Content;
        root.SetRow(brandGrid, 0);
        root.SetRow(tabScroll, 1);
        root.SetRow(_alertBanner, 2);
        root.SetRow(body, 3);

        root.SizeChanged += (_, _) =>
        {
            if (root.Width > 0) ApplyMode(root.Width >= WideThreshold);
        };

        StyleTabs();
        SwitchTo(0);
        if (ResumeIndex != 0) SwitchTo(ResumeIndex);
        ApplyMode(true);
        _ = PollAlertsAsync(); // Phase 9 repair-ready alerts (background, best-effort)

        // Keyboard shortcuts are attached in OnHandlerChanged (WinUI accelerators):
        // Ctrl+K focus search, Ctrl+R refresh, Alt+1..7 switch section.
    }

    private bool _accelsAttached;

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        TryAttachAccelerators();
        _ = AttachDelayedAsync();
    }

    private async Task AttachDelayedAsync()
    {
        await Task.Delay(400);
        MainThread.BeginInvokeOnMainThread(TryAttachAccelerators);
    }

    private void TryAttachAccelerators()
    {
#if WINDOWS
        if (_accelsAttached || Content is not Microsoft.Maui.Controls.Grid grid) return;
        try
        {
            var platformRoot = (grid.Handler?.PlatformView as Microsoft.UI.Xaml.FrameworkElement)
                ?? (Handler as Microsoft.Maui.IViewHandler)?.ContainerView as Microsoft.UI.Xaml.FrameworkElement;
            if (platformRoot is null) return;
            _accelsAttached = true;

            void AddAccel(Windows.System.VirtualKey key, Windows.System.VirtualKeyModifiers mods, Action act)
            {
                var acc = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = key, Modifiers = mods };
                acc.Invoked += (_, _) => MainThread.BeginInvokeOnMainThread(act);
                platformRoot.KeyboardAccelerators.Add(acc);
            }

            AddAccel(Windows.System.VirtualKey.K, Windows.System.VirtualKeyModifiers.Control,
                () => { if (PageAt(_current) is CustomerCatalogPage c) c.FocusSearchBar(); });
            AddAccel(Windows.System.VirtualKey.R, Windows.System.VirtualKeyModifiers.Control,
                () => { if (PageAt(_current) is CustomerCatalogPage c) c.Reload(); });
            for (int i = 0; i < _pages.Length; i++)
            {
                int idx = i;
                var vk = (Windows.System.VirtualKey)Enum.Parse(
                    typeof(Windows.System.VirtualKey), "Number" + (i + 1));
                AddAccel(vk, Windows.System.VirtualKeyModifiers.Menu,
                    () => SwitchTo(idx));
            }
        }
        catch { /* shortcuts are progressive enhancement */ }
#endif
    }

    private void ApplyMode(bool wide)
    {
        if (_modeSet && wide == _wide) return;
        _modeSet = true;
        _wide = wide;
        _sidebar.IsVisible = wide;
        _topTabs.IsVisible = !wide;
        _brandSubtitle.IsVisible = wide; // narrow/phone: keep the title bar uncluttered
    }

    private void StyleTabs()
    {
        var ink = Theme.TextPrimary;
        for (int i = 0; i < _tabs.Length; i++)
        {
            bool selected = i == _current;
            // Top tab pills (narrow mode)
            _tabs[i].Background = Theme.Brush(selected ? Theme.Brand : Theme.CardBg);
            _tabs[i].BorderColor = Theme.Border;
            _tabs[i].BorderWidth = selected ? 0 : 1.5;
            _tabs[i].TextColor = selected ? Colors.White : ink;
            _tabs[i].FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;

            // Sidebar items (wide mode)
            _navItems[i].Background = Theme.Brush(selected ? Theme.Brand : Colors.Transparent);
            _navIcons[i].TextColor = selected ? Colors.White : Theme.BrandDark;
            _navTexts[i].TextColor = selected ? Colors.White : ink;
            _navTexts[i].FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        }
    }

    private void SwitchTo(int index)
    {
        if (index == _current) return;
        _current = index;
        _host.Content = PageAt(index).Content;
        StyleTabs();
        // Phase 5 page transition: fade + gentle rise on every switch.
        // (Skipped during construction — no handler/animation manager yet.)
        if (_host.Handler is not null)
        {
            try
            {
                _host.Opacity = 0;
                _host.TranslationY = 10;
                _ = _host.FadeTo(1, 220, Easing.CubicOut);
                _ = _host.TranslateTo(0, 0, 220, Easing.CubicOut);
            }
            catch { /* animation is polish, never block navigation */ }
        }
    }

    /// <summary>
    /// Phase 9: poll the server for saved jobs; when one becomes ready/finished
    /// and hasn't been announced yet, show the banner and remember that.
    /// Best-effort only — any failure just waits for the next tick.
    /// </summary>
    private async Task PollAlertsAsync()
    {
        await Task.Delay(5000);
        while (true)
        {
            try
            {
                var mine = OfflineCache.LoadMyJobs();
                foreach (var saved in mine)
                {
                    if (saved.ReadyNotified || string.IsNullOrWhiteSpace(saved.Code)) continue;
                    var res = await App.Api.TrackJobAsync(saved.Code, saved.Phone4);
                    string st = (res.job?.status ?? "").Trim().ToLowerInvariant();
                    if (st.Contains("ready") || st == "done" || st == "completed")
                    {
                        OfflineCache.MarkReadyNotified(saved.Code);
                        string device = string.IsNullOrWhiteSpace(res.job!.device) ? saved.Device : res.job.device;
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            _alertText.Text = string.IsNullOrWhiteSpace(device)
                                ? $"Your repair {saved.Code} is ready for collection!"
                                : $"Your {device} repair ({saved.Code}) is ready for collection!";
                            _alertBanner.IsVisible = true;
                        });
                    }
                }
            }
            catch { /* offline etc. — try again next tick */ }
            await Task.Delay(60000);
        }
    }
}
