using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using YbeeShopManager.Models;

namespace YbeeShopManager.Views;

public class CustomerCatalogPage : ContentPage
{
    private readonly string? _category;
    // Phase 10: virtualized CollectionView grid (only visible cards are realized)
    // instead of the old Grid that built every card up-front.
    private readonly CollectionView _collection;
    private readonly Grid _skeletonGrid = new() { ColumnSpacing = 12, RowSpacing = 12 };
    private readonly ObservableCollection<ShopItem> _visible = new();
    private readonly Label _status;
    private List<ShopItem> _items = new();
    private string _searchText = "";
    private int _span;
    private bool _loading = true;
    private string _chipCategory = "All";
    private int _sortMode; // 0 featured · 1 price ↑ · 2 price ↓ · 3 name A–Z
    private SearchBar? _searchBar;
    private readonly HorizontalStackLayout _chipsRow = new() { Spacing = 8, Padding = new Thickness(2, 6, 2, 2) };
    private readonly List<(string Cat, Button Btn)> _chipButtons = new();
    private static Color Ink => Theme.TextPrimary;
    private static Color Muted => Theme.TextSecondary;
    private static Color BrandDark => Theme.BrandDark;

    public CustomerCatalogPage(string? category, string title, string subtitle)
    {
        _category = category;
        Title = title;
        BackgroundColor = Theme.PageBg;
        var brand = Theme.Brand;

        bool isHome = _category is not null; // Deals page doubles as the customer home

        var titleStack = new VerticalStackLayout { Spacing = 4 };
        if (isHome)
        {
            string greeting = DateTime.Now.Hour < 12 ? "Good morning" : DateTime.Now.Hour < 18 ? "Good afternoon" : "Good evening";
            titleStack.Children.Add(new Label
            {
                Text = greeting + " — welcome to Ybee & DP",
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#FFE8D5"),
            });
        }
        titleStack.Children.Add(new Label { Text = title, FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        titleStack.Children.Add(new Label { Text = subtitle, FontSize = 12, TextColor = Color.FromArgb("#FFE8D5") });

        var heroContent = new VerticalStackLayout { Spacing = 4 };
        heroContent.Children.Add(new HorizontalStackLayout
        {
            Padding = new Thickness(16, 14),
            Spacing = 12,
            Children =
            {
                new Image { Source = "logo_dark.png", HeightRequest = 48, WidthRequest = 48, VerticalOptions = LayoutOptions.Center },
                titleStack,
            },
        });

        if (isHome)
        {
            Frame Tile(string icon, string labelText, Func<Task> onTap)
            {
                var tile = new Frame
                {
                    CornerRadius = 12,
                    HasShadow = false,
                    BorderColor = Colors.Transparent,
                    Background = Theme.Brush(Theme.CardBg),
                    Padding = new Thickness(8, 10),
                    Content = new VerticalStackLayout
                    {
                        Spacing = 4,
                        Children =
                        {
                            new Label { Text = icon, FontFamily = OperatingSystem.IsWindows() ? "Segoe MDL2 Assets" : null, FontSize = 18, TextColor = Theme.BrandDark, HorizontalTextAlignment = TextAlignment.Center },
                            new Label { Text = labelText, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Theme.TextPrimary, HorizontalTextAlignment = TextAlignment.Center },
                        },
                    },
                };
                tile.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () =>
                    {
                        await tile.ScaleTo(.96, 80, Easing.CubicOut);
                        await tile.ScaleTo(1.0, 150, Easing.CubicOut);
                        await onTap();
                    })
                });
                return tile;
            }

            var tiles = new Grid
            {
                Padding = new Thickness(12, 6, 12, 0),
                ColumnSpacing = 8,
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star),
                },
            };
            string[] tileIcons = OperatingSystem.IsWindows()
                ? new[] { "\uE787", "\uE721", "\uE8F3", "\uE717" }
                : new[] { "🛠️", "🔍", "🏷️", "☎️" };
            var tileDefs = new (string Icon, string Label, Func<Task> OnTap)[]
            {
                (tileIcons[0], "Book repair", () => { CustomerNav.GoBook?.Invoke(); return Task.CompletedTask; }),
                (tileIcons[1], "Track job", () => { CustomerNav.GoTrack?.Invoke(); return Task.CompletedTask; }),
                (tileIcons[2], "Prices", () => { CustomerNav.GoPrices?.Invoke(); return Task.CompletedTask; }),
                (tileIcons[3], "Call shop", async () => await Launcher.OpenAsync("tel:+233542722170")),
            };
            for (int i = 0; i < tileDefs.Length; i++)
            {
                var t = Tile(tileDefs[i].Icon, tileDefs[i].Label, tileDefs[i].OnTap);
                tiles.Children.Add(t);
                tiles.SetColumn(t, i);
            }
            heroContent.Children.Add(tiles);
        }

        var hero = new Frame
        {
            Padding = new Thickness(0, 0, 0, 14),
            Background = new LinearGradientBrush(
                new GradientStopCollection { new GradientStop(brand, 0), new GradientStop(Color.FromArgb("#8A3600"), 1) },
                new Point(0, 0), new Point(1, 1)),
            CornerRadius = 14,
            HasShadow = false,
            Content = heroContent,
        };

        var search = new SearchBar { Placeholder = "Search items…", Background = Theme.Brush(Theme.CardBg), TextColor = Theme.TextPrimary, PlaceholderColor = Theme.TextSecondary };
        _searchBar = search;
        search.TextChanged += (_, _) => { _searchText = search.Text ?? ""; Render(); };

        var refresh = CustomerUI.SecondaryButton("Refresh");
        refresh.FontSize = 13;
        refresh.Padding = new Thickness(14, 7);
        refresh.Clicked += async (_, _) => await LoadAsync();

        // No picker Title (that rendered "Sort" above the field) — the label sits
        // beside the dropdown on the same line as search + Refresh.
        var sortPicker = new Picker
        {
            ItemsSource = new[] { "Featured", "Price: low to high", "Price: high to low", "Name A–Z" },
            SelectedIndex = 0,
            WidthRequest = 150,
            Background = Theme.Brush(Theme.CardBg),
            TextColor = Theme.TextPrimary,
        };
        var sortGroup = new HorizontalStackLayout
        {
            Spacing = 6,
            VerticalOptions = LayoutOptions.End,
            Children =
            {
                new Label { Text = "Sort", TextColor = Muted, FontSize = 12, VerticalOptions = LayoutOptions.Center },
                sortPicker,
            },
        };
        sortPicker.SelectedIndexChanged += (_, _) => { _sortMode = Math.Max(0, sortPicker.SelectedIndex); Render(); };

        var chipsScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = _chipsRow,
            IsVisible = _category is null,
        };

        _status = new Label { TextColor = Muted, FontSize = 12 };
        _status.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await LoadAsync())
        });
        _collection = new CollectionView
        {
            ItemsSource = _visible,
            SelectionMode = SelectionMode.None,
            BackgroundColor = Theme.PageBg,
            ItemsLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical)
            {
                HorizontalItemSpacing = 12,
                VerticalItemSpacing = 12,
            },
            // Card(item) builds a full view from the item; instantiate it when
            // the cell's BindingContext is set (virtualization recycles cells).
            ItemTemplate = new DataTemplate(() =>
            {
                var holder = new ContentView { HorizontalOptions = LayoutOptions.Fill };
                holder.BindingContextChanged += (s, _) =>
                {
                    if (s is ContentView cv)
                        cv.Content = cv.BindingContext is ShopItem it ? Card(it) : null;
                };
                return holder;
            }),
        };
        var listHost = new Grid { Children = { _collection, _skeletonGrid } };

        var bookBtn = CustomerUI.PrimaryButton("Book a repair");
        bookBtn.Clicked += (_, _) => CustomerNav.GoBook?.Invoke();
        var waBtn = CustomerUI.WhatsAppButton("Chat on WhatsApp");
        waBtn.Clicked += async (_, _) =>
            await Launcher.OpenAsync("https://wa.me/233502832593");
        var steps = new HorizontalStackLayout
        {
            Spacing = 12,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = "1  Pick an item", TextColor = Muted, FontSize = 12 },
                new Label { Text = "2  Message us", TextColor = Muted, FontSize = 12 },
                new Label { Text = "3  Collect / pay", TextColor = Muted, FontSize = 12 }
            }
        };
        var actions = new VerticalStackLayout
        {
            Spacing = 6,
            Margin = new Thickness(0, 6),
            Children =
            {
                new HorizontalStackLayout { Spacing = 10, Children = { bookBtn, waBtn } },
                steps
            }
        };
        if (isHome)
        {
            actions.Children.Insert(1, new Label
            {
                Text = "✓ Free diagnosis   ·   ✓ Same-day repairs   ·   ✓ Pay on collection",
                TextColor = Muted,
                FontSize = 11,
                HorizontalOptions = LayoutOptions.Center,
            });
        }

        Content = new Grid
        {
            Padding = new Thickness(16),
            RowDefinitions = new RowDefinitionCollection
            {
                new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            }
        };
        var grid = (Grid)Content;
        grid.Children.Add(hero); grid.SetRow(hero, 0);
        // Toolbar row (all on one line): search stretches to fill, then compact
        // Refresh, then "Sort" label + dropdown on the right.
        search.VerticalOptions = LayoutOptions.End;
        refresh.VerticalOptions = LayoutOptions.End;
        var toolbarRow = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
            },
        };
        toolbarRow.Children.Add(search);
        toolbarRow.Children.Add(refresh);
        toolbarRow.Children.Add(sortGroup);
        toolbarRow.SetColumn(search, 0);
        toolbarRow.SetColumn(refresh, 1);
        toolbarRow.SetColumn(sortGroup, 2);

        var toolbar = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                toolbarRow,
                chipsScroll,
            },
        };
        grid.Children.Add(toolbar);
        grid.SetRow(toolbar, 1);
        grid.Children.Add(listHost); grid.SetRow(listHost, 2);
        grid.Children.Add(_status); grid.SetRow(_status, 3);
        grid.Children.Add(actions); grid.SetRow(actions, 4);

        _collection.SizeChanged += (_, _) =>
        {
            int span = _collection.Width >= 1000 ? 4 : _collection.Width >= 680 ? 3 : 2;
            if (_collection.Width > 0 && span != _span)
            {
                _span = span;
                if (_collection.ItemsLayout is GridItemsLayout gil) gil.Span = span;
                Render();
            }
            // Narrow phones: shrink the Sort picker so Search keeps usable width.
            sortPicker.WidthRequest = _collection.Width > 0 && _collection.Width < 520 ? 105 : 150;
        };

        Render(); // skeleton cards while the first load runs
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        string cacheKey = _category is null ? "items_shop" : "items_deals";

        // Instant offline render from the last-good snapshot, then refresh below.
        var cached = OfflineCache.Load<List<ShopItem>>(cacheKey);
        if (cached is { Count: > 0 })
        {
            _items = cached.Where(i => i.active != false &&
                (_category is null || string.Equals(i.category, _category, StringComparison.OrdinalIgnoreCase))).ToList();
            _loading = false;
            _status.Text = $"{_items.Count} item(s) available";
            _status.TextColor = Muted;
            BuildChips();
            Render();
        }
        else
        {
            _loading = true;
        }

        try
        {
            var all = await App.Api.GetPublicItemsAsync();
            OfflineCache.Save(cacheKey, all);
            _items = all.Where(i => i.active != false &&
                (_category is null || string.Equals(i.category, _category, StringComparison.OrdinalIgnoreCase))).ToList();
            _loading = false;
            _status.Text = $"{_items.Count} item(s) available";
            _status.TextColor = Muted;
            BuildChips();
            Render();
        }
        catch (Exception)
        {
            _loading = false;
            if (_items.Count == 0)
            {
                _status.Text = "Could not load — check your connection, then tap here or Refresh to retry.";
                _status.TextColor = Theme.Danger;
            }
            Render();
        }
    }

    /// <summary>Keyboard shortcut support (Ctrl+K / Ctrl+R from the shell).</summary>
    public void FocusSearchBar() => _searchBar?.Focus();
    public void Reload() => _ = LoadAsync();

    private void BuildChips()
    {
        _chipsRow.Children.Clear();
        _chipButtons.Clear();
        if (_category is not null) return;
        var cats = new[] { "All" }.Concat(
            _items.Select(i => i.category).Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c, StringComparer.OrdinalIgnoreCase));
        foreach (var cat in cats)
        {
            string c = cat;
            var btn = new Button
            {
                Text = cat,
                FontSize = 12,
                Padding = new Thickness(12, 6),
                CornerRadius = 999,
            };
            btn.Clicked += (_, _) => { _chipCategory = c; StyleChips(); Render(); };
            _chipButtons.Add((c, btn));
            _chipsRow.Children.Add(btn);
        }
        StyleChips();
    }

    private void StyleChips()
    {
        foreach (var (cat, btn) in _chipButtons)
        {
            bool selected = string.Equals(cat, _chipCategory, StringComparison.OrdinalIgnoreCase);
            btn.Background = Theme.Brush(selected ? Theme.Brand : Theme.CardBg);
            btn.BorderColor = Theme.Border;
            btn.BorderWidth = selected ? 0 : 1.5;
            btn.TextColor = selected ? Colors.White : Ink;
            btn.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        }
    }

    private static string Absolute(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        if (raw.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return raw;
        if (raw.StartsWith("/")) return App.Api.BaseUrl.TrimEnd('/') + raw;
        return "";
    }

    private void Render()
    {
        int span = _span == 0 ? 2 : _span;

        // Loading skeleton (shown instead of the collection until first data).
        if (_loading && _items.Count == 0)
        {
            _collection.IsVisible = false;
            _skeletonGrid.IsVisible = true;
            _skeletonGrid.Children.Clear();
            _skeletonGrid.RowDefinitions.Clear();
            _skeletonGrid.ColumnDefinitions.Clear();
            for (int c = 0; c < span; c++)
                _skeletonGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int srow = 0, scol = 0;
            for (int i = 0; i < span * 2; i++)
            {
                if (scol == 0)
                    _skeletonGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var skel = new Frame
                {
                    HeightRequest = 230,
                    Padding = new Thickness(12),
                    BackgroundColor = Theme.CardBg,
                    BorderColor = Theme.Border,
                    CornerRadius = 16,
                    HasShadow = false,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            new BoxView { HeightRequest = 110, Background = Theme.Brush(Theme.Border) },
                            new BoxView { HeightRequest = 12, WidthRequest = 130, HorizontalOptions = LayoutOptions.Start, Background = Theme.Brush(Theme.Border) },
                            new BoxView { HeightRequest = 12, WidthRequest = 80, HorizontalOptions = LayoutOptions.Start, Background = Theme.Brush(Theme.Border) },
                            new BoxView { HeightRequest = 36, Background = Theme.Brush(Theme.Border) },
                        },
                    },
                };
                _skeletonGrid.Children.Add(skel);
                _skeletonGrid.SetRow(skel, srow);
                _skeletonGrid.SetColumn(skel, scol);
                scol++;
                if (scol >= span) { scol = 0; srow++; }
            }
            return;
        }

        _skeletonGrid.IsVisible = false;
        _collection.IsVisible = true;

        var query = _items.Where(i => string.IsNullOrWhiteSpace(_searchText) ||
            i.name.Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
            (i.desc ?? "").Contains(_searchText, StringComparison.OrdinalIgnoreCase));
        if (_category is null && !string.Equals(_chipCategory, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(i => string.Equals(i.category, _chipCategory, StringComparison.OrdinalIgnoreCase));
        var items = _sortMode switch
        {
            1 => query.OrderBy(i => i.price ?? decimal.MaxValue).ToList(),
            2 => query.OrderByDescending(i => i.price ?? -1m).ToList(),
            3 => query.OrderBy(i => i.name, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => query.ToList(),
        };

        _visible.Clear();
        foreach (var item in items) _visible.Add(item);

        bool filtering = !string.IsNullOrWhiteSpace(_searchText) ||
            (_category is null && !string.Equals(_chipCategory, "All", StringComparison.OrdinalIgnoreCase));
        _collection.EmptyView = items.Count == 0 ? BuildEmptyView(filtering) : null;
    }

    private View BuildEmptyView(bool filtering)
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(24, 20),
            Children =
            {
                new Label { Text = "Y&D", FontSize = 34, FontAttributes = FontAttributes.Bold, TextColor = BrandDark, HorizontalOptions = LayoutOptions.Center },
                new Label
                {
                    Text = filtering ? "Nothing matches that search."
                        : _category is null ? "No items available right now." : "No deals posted right now. Check back soon.",
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 15,
                    TextColor = Ink,
                    HorizontalTextAlignment = TextAlignment.Center,
                },
                new Label
                {
                    Text = filtering ? "Try a different word or category."
                        : "New stock is added often — message us on WhatsApp to ask what's coming in.",
                    FontSize = 12,
                    TextColor = Muted,
                    HorizontalTextAlignment = TextAlignment.Center,
                },
            },
        };
        var buttons = new HorizontalStackLayout
        {
            Spacing = 10,
            HorizontalOptions = LayoutOptions.Center,
        };
        if (filtering)
        {
            var clear = CustomerUI.SecondaryButton("Clear search / filter");
            clear.Clicked += (_, _) =>
            {
                _searchText = "";
                if (_searchBar is not null) _searchBar.Text = "";
                _chipCategory = "All";
                StyleChips();
                Render();
            };
            buttons.Children.Add(clear);
        }
        var wa = CustomerUI.WhatsAppButton("Chat on WhatsApp");
        wa.Clicked += async (_, _) => await Launcher.OpenAsync("https://wa.me/233502832593");
        buttons.Children.Add(wa);
        stack.Children.Add(buttons);

        return new Frame
        {
            Padding = new Thickness(0),
            Margin = new Thickness(16, 24),
            BackgroundColor = Theme.CardBg,
            BorderColor = Theme.Border,
            CornerRadius = 16,
            HasShadow = false,
            Shadow = new Shadow { Brush = Colors.Black, Opacity = .12f, Offset = new Point(0, 4), Radius = 14 },
            HorizontalOptions = LayoutOptions.Fill,
            Content = stack,
        };
    }
    private View Card(ShopItem item)
    {
        var url = Absolute(item.image);
        var body = new VerticalStackLayout { Spacing = 5, Padding = new Thickness(12) };

        body.Children.Add(new Label
        {
            Text = item.name,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            TextColor = Ink,
            MaxLines = 2,
            LineBreakMode = LineBreakMode.TailTruncation,
        });

        var priceRow = new HorizontalStackLayout { Spacing = 8 };
        priceRow.Children.Add(new Label
        {
            Text = item.price is > 0 ? $"GHS {item.price:0}" : "Ask price",
            FontAttributes = FontAttributes.Bold,
            FontSize = 15,
            TextColor = BrandDark,
        });
        if (item.oldPrice is > 0 && item.oldPrice > item.price)
        {
            priceRow.Children.Add(new Label
            {
                Text = $"GHS {item.oldPrice:0}",
                FontSize = 12,
                TextColor = Muted,
                TextDecorations = TextDecorations.Strikethrough,
                VerticalOptions = LayoutOptions.Center,
            });
        }
        body.Children.Add(priceRow);

        if (_category is not null && !string.IsNullOrWhiteSpace(item.desc))
        {
            body.Children.Add(new Label
            {
                Text = item.desc,
                FontSize = 12,
                TextColor = Muted,
                MaxLines = 2,
                LineBreakMode = LineBreakMode.TailTruncation,
            });
        }

        string stockText;
        Color stockColor;
        if (item.stock <= 0) { stockText = "Sold out"; stockColor = Theme.Danger; }
        else if (item.stock <= 2) { stockText = $"Only {item.stock} left"; stockColor = Theme.Warning; }
        else { stockText = $"{item.stock} in stock"; stockColor = Theme.Success; }
        body.Children.Add(new Label { Text = stockText, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = stockColor });

        var msg = $"Hello! I am interested in {item.name} (GHS {item.price:0}). Is it available?";
        var buy = item.stock > 0 ? CustomerUI.WhatsAppButton("Buy on WhatsApp") : CustomerUI.SecondaryButton("Sold out");
        buy.FontSize = 13;
        buy.HeightRequest = 42;
        buy.CornerRadius = 12;
        buy.Margin = new Thickness(0, 6, 0, 0);
        buy.HorizontalOptions = LayoutOptions.Fill;
        buy.IsEnabled = item.stock > 0;
        body.Children.Add(buy);

        View media;
        if (!string.IsNullOrEmpty(url))
        {
            var img = new Image { Source = url, HeightRequest = 140, Aspect = Aspect.AspectFit, HorizontalOptions = LayoutOptions.Fill, Background = Theme.Brush(Theme.CardBg) };
            img.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    var close = CustomerUI.SecondaryButton("Close");
                    close.HorizontalOptions = LayoutOptions.Center;
                    var page = new ContentPage
                    {
                        Title = item.name,
                        Content = new VerticalStackLayout
                        {
                            Spacing = 12, Padding = new Thickness(16), VerticalOptions = LayoutOptions.Center,
                            Children = { new Image { Source = url, Aspect = Aspect.AspectFit, HeightRequest = 520 }, close }
                        }
                    };
                    close.Clicked += async (_, _) => await Navigation.PopModalAsync();
                    await Navigation.PushModalAsync(page);
                })
            });
            media = img;
        }
        else
        {
            media = new Frame
            {
                HeightRequest = 140,
                Background = Theme.Brush(Theme.CardBg),
                CornerRadius = 0,
                HasShadow = false,
                BorderColor = Colors.Transparent,
                Content = new Label
                {
                    Text = "Y&D",
                    FontSize = 26,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = BrandDark,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            };
        }

        var frame = new Frame
        {
            Padding = new Thickness(0),
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Theme.CardBg,
            CornerRadius = 16,
            HasShadow = false,
            BorderColor = Theme.Border,
            Shadow = new Shadow { Brush = Colors.Black, Opacity = .12f, Offset = new Point(0, 4), Radius = 14 },
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Children = { media, body },
            },
        };
        frame.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                await PulseAsync(frame);
                if (item.stock > 0)
                    await Launcher.OpenAsync("https://wa.me/233502832593?text=" + Uri.EscapeDataString(msg));
            })
        });
        buy.Clicked += async (_, _) =>
        {
            await PulseAsync(frame);
            await Launcher.OpenAsync("https://wa.me/233502832593?text=" + Uri.EscapeDataString(msg));
        };
        return frame;
    }

    private static async Task PulseAsync(View el)
    {
        await el.ScaleTo(.985, 80, Easing.CubicOut);
        await el.ScaleTo(1.0, 180, Easing.CubicOut);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_items.Count == 0) _ = LoadAsync();
    }
}

public sealed class CustomerDealsPage : CustomerCatalogPage
{
    public CustomerDealsPage() : base("Deals", "Cheap Tech Deals", "Bargain tech — message us on WhatsApp to buy") { }
}

public sealed class CustomerShopPage : CustomerCatalogPage
{
    public CustomerShopPage() : base(null, "Accessories & Tech", "Chargers, cables, covers, parts and more") { }
}
