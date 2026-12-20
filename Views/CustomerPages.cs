using System.Text.Json;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using YbeeShopManager.Models;

namespace YbeeShopManager.Views;

internal static class CustomerUI
{
    public static Color Brand => Theme.Brand;

    // Button hierarchy: one filled primary per screen; secondary = card surface + border;
    // WhatsApp = commerce green. Always set Background (brush) — see Theme.Brush.
    public static Button PrimaryButton(string text) => new()
    {
        Text = text,
        Background = Theme.Brush(Theme.Brand),
        TextColor = Colors.White,
        FontSize = 14,
        FontAttributes = FontAttributes.Bold,
        CornerRadius = 12,
        Padding = new Thickness(16, 11),
    };

    public static Button SecondaryButton(string text) => new()
    {
        Text = text,
        Background = Theme.Brush(Theme.CardBg),
        BorderColor = Theme.Border,
        BorderWidth = 1.5,
        TextColor = Theme.TextPrimary,
        FontSize = 14,
        CornerRadius = 12,
        Padding = new Thickness(16, 11),
    };

    public static Button WhatsAppButton(string text) => new()
    {
        Text = text,
        Background = Theme.Brush(Theme.WhatsApp),
        TextColor = Theme.WhatsAppText,
        FontSize = 14,
        FontAttributes = FontAttributes.Bold,
        CornerRadius = 12,
        Padding = new Thickness(16, 11),
    };
    public static Color BrandDark => Theme.BrandDark;
    public static Color Ink => Theme.TextPrimary;
    public static Color Muted => Theme.TextSecondary;

    public static Frame Hero(string title, string subtitle) => new()
    {
        Padding = new Thickness(18, 16),
        Margin = new Thickness(16, 10),
        Background = new LinearGradientBrush(
            new GradientStopCollection { new GradientStop(Brand, 0), new GradientStop(Theme.BrandGradientEnd, 1) },
            new Point(0, 0), new Point(1, 1)),
        CornerRadius = 16,
        HasShadow = false,
        Content = new HorizontalStackLayout
        {
            Spacing = 12,
            Children =
            {
                new Image { Source = "logo_dark.png", HeightRequest = 48, WidthRequest = 48, VerticalOptions = LayoutOptions.Center },
                new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Label { Text = title, FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = Colors.White },
                        new Label { Text = subtitle, FontSize = 12, TextColor = Color.FromArgb("#FFE8D5") }
                    }
                }
            }
        }
    };

    public static Frame Card(View content) => new()
    {
        Padding = new Thickness(16, 14),
        Margin = new Thickness(16, 4),
        BackgroundColor = Theme.CardBg,
        CornerRadius = 14,
        HasShadow = false,
        BorderColor = Theme.Border,
        Shadow = new Shadow { Brush = Colors.Black, Opacity = .12f, Offset = new Point(0, 4), Radius = 14 },
        Content = content
    };

    public static Label FieldLabel(string text) => new()
    {
        Text = text,
        FontAttributes = FontAttributes.Bold,
        FontSize = 12,
        TextColor = Muted,
        Margin = new Thickness(0, 6, 0, 2)
    };
}

public sealed class CustomerPricesPage : ContentPage
{
    private readonly VerticalStackLayout _list = new() { Spacing = 6 };
    private readonly Label _status = new() { TextColor = CustomerUI.Muted, FontSize = 12 };
    private List<ShopPrice> _all = new();
    private bool _loading = true;

    public CustomerPricesPage()
    {
        Title = "Prices";
        BackgroundColor = Theme.PageBg;

        var banner = new Frame
        {
            Padding = new Thickness(0, 0, 0, 14),
            Margin = new Thickness(16, 10),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(CustomerUI.Brand, 0), new GradientStop(Theme.BrandGradientEnd, 1)
                },
                new Point(0, 0), new Point(1, 1)),
            CornerRadius = 16,
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    new VerticalStackLayout
                    {
                        Padding = new Thickness(16, 4),
                        Spacing = 4,
                        Children =
                        {
                            new Label { Text = "Honest price guide", FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = Colors.White },
                            new Label { Text = "Starting prices — exact quote after your free diagnosis.", FontSize = 12, TextColor = Color.FromArgb("#FFE8D5") }
                        }
                    }
                }
            }
        };

        var search = new SearchBar { Placeholder = "Search repairs and prices…", Background = Theme.Brush(Theme.CardBg), TextColor = Theme.TextPrimary, PlaceholderColor = Theme.TextSecondary };
        search.TextChanged += (_, _) => Render(search.Text);

        var book = CustomerUI.PrimaryButton("Book free diagnosis");
        book.Clicked += (_, _) => CustomerNav.GoBook?.Invoke();
        var wa = CustomerUI.WhatsAppButton("Ask on WhatsApp");
        wa.Clicked += async (_, _) =>
            await Launcher.OpenAsync("https://wa.me/233502832593?text=" +
                Uri.EscapeDataString("Hello! Please give me an exact quote for my repair."));

        var cta = CustomerUI.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                new Label { Text = "Need an exact quote?", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = CustomerUI.BrandDark },
                new Label { Text = "Prices below are starting prices. We check your device for free, then tell you the final cost before any work starts.", TextColor = CustomerUI.Muted, FontSize = 12 },
                new HorizontalStackLayout { Spacing = 10, Children = { book, wa } }
            }
        });

        // Sticky search + status: banner and search stay put, only the list scrolls.
        var scrollBody = new VerticalStackLayout
        {
            Spacing = 6,
            Padding = new Thickness(0, 0, 0, 16),
            Children = { cta, _list },
        };
        Content = new Grid
        {
            RowDefinitions = new RowDefinitionCollection
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
            },
            Children =
            {
                banner,
                new HorizontalStackLayout { Padding = new Thickness(16, 4), Children = { search } },
                new ScrollView { Content = scrollBody },
                _status,
            },
        };
        var rootGrid = (Grid)Content;
        rootGrid.SetRow(rootGrid.Children[0], 0);
        rootGrid.SetRow(rootGrid.Children[1], 1);
        rootGrid.SetRow(rootGrid.Children[2], 2);
        rootGrid.SetRow(_status, 3);
        _status.Margin = new Thickness(16, 2, 16, 8);
        Render(""); // skeleton rows while the first load runs (or instant cache in LoadAsync)
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        // Instant offline render from the last-good snapshot, then refresh below.
        var cached = OfflineCache.Load<List<ShopPrice>>("prices");
        if (cached is { Count: > 0 })
        {
            _all = cached;
            _loading = false;
            Render("");
        }

        try
        {
            _all = await App.Api.GetPublicPricesAsync();
            OfflineCache.Save("prices", _all);
            _loading = false;
            _status.TextColor = CustomerUI.Muted;
            Render("");
        }
        catch (Exception)
        {
            _loading = false;
            if (_all.Count == 0)
            {
                _status.Text = "Could not load prices — check your connection and try again.";
                _status.TextColor = Theme.Danger;
                Render("");
            }
        }
    }

    private void Render(string? search)
    {
        _list.Children.Clear();

        if (_loading && _all.Count == 0)
        {
            for (int i = 0; i < 6; i++)
            {
                _list.Children.Add(new Frame
                {
                    HeightRequest = 54,
                    Margin = new Thickness(16, 2),
                    Padding = new Thickness(12),
                    BackgroundColor = Theme.CardBg,
                    BorderColor = Theme.Border,
                    CornerRadius = 12,
                    HasShadow = false,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            new BoxView { HeightRequest = 12, WidthRequest = 200, HorizontalOptions = LayoutOptions.Start, Background = Theme.Brush(Theme.Border) },
                            new BoxView { HeightRequest = 10, WidthRequest = 120, HorizontalOptions = LayoutOptions.Start, Background = Theme.Brush(Theme.Border) },
                        },
                    },
                });
            }
            _status.Text = "Loading prices…";
            return;
        }

        var rows = _all.Where(p => p.active != false &&
                (string.IsNullOrWhiteSpace(search) || p.service.Contains(search, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(p => p.price == null).ThenBy(p => p.price).ToList();

        static int Band(decimal? price) => price == null ? 3 : price < 100 ? 0 : price <= 300 ? 1 : 2;
        string[] bandNames = { "Under GH¢100", "GH¢100 – 300", "Over GH¢300", "Price on request" };
        int currentBand = -1;
        foreach (var p in rows)
        {
            int band = Band(p.price);
            if (band != currentBand)
            {
                currentBand = band;
                _list.Children.Add(new Label
                {
                    Text = bandNames[band].ToUpperInvariant(),
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 11,
                    TextColor = CustomerUI.Muted,
                    Margin = new Thickness(16, band == 0 ? 2 : 10, 0, 0),
                });
            }
            var name = new Label { Text = p.service, FontAttributes = FontAttributes.Bold, FontSize = 14, TextColor = CustomerUI.Ink };
            var time = new Label { Text = "Typical time: " + (string.IsNullOrWhiteSpace(p.time) ? "ask us" : p.time), FontSize = 12, TextColor = CustomerUI.Muted };
            var price = new Frame
            {
                Padding = new Thickness(9, 4),
                CornerRadius = 8,
                BackgroundColor = CustomerUI.BrandDark,
                HasShadow = false,
                VerticalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = p.price is > 0 ? "GHS " + p.price.Value.ToString("0") : "Ask",
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 15,
                    TextColor = Colors.White
                }
            };
            var rowGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)
                },
                Children = { new VerticalStackLayout { Spacing = 2, Children = { name, time } }, price },
            };
            rowGrid.SetColumn((View)rowGrid.Children[0], 0);
            rowGrid.SetColumn((View)rowGrid.Children[1], 1);
            var card = new Frame
            {
                Padding = new Thickness(12, 9),
                Margin = new Thickness(16, 2),
                BackgroundColor = Theme.CardBg,
                CornerRadius = 12,
                HasShadow = false,
                BorderColor = Theme.Border,
                Shadow = new Shadow { Brush = Colors.Black, Opacity = .12f, Offset = new Point(0, 4), Radius = 14 },
                Content = rowGrid,
            };
            _list.Children.Add(card);
        }
        if (rows.Count == 0 && !_loading)
        {
            _list.Children.Add(new Label
            {
                Text = "No prices match your search.\nTry another word — or ask us on WhatsApp for a quote.",
                TextColor = CustomerUI.Muted,
                FontSize = 13,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(16, 24),
            });
        }
        _status.Text = rows.Count == 0 ? "No prices found." : rows.Count + " services listed.";
    }
}


public sealed class CustomerBookPage : ContentPage
{
    private readonly Entry _name = new() { Placeholder = "Your name" };
    private readonly Entry _phone = new() { Placeholder = "054 272 2170", Keyboard = Keyboard.Telephone };
    private readonly Entry _device = new() { Placeholder = "e.g. Tecno Camon 20 / HP Pavilion" };
    private readonly Entry _model = new() { Placeholder = "Model (optional)" };
    private readonly Picker _repair = new()
    {
        ItemsSource = new[]
        {
            "cracked screen", "fast-draining battery", "charging problem", "water damage",
            "keyboard fault", "overheating", "slowness / Windows re-install",
            "virus / data recovery",
            "camera / speaker / microphone fault", "laptop deep clean (overheating)",
            "SSD / RAM upgrade", "phone flashing / software revive",
            "data transfer to new phone", "laptop battery", "board-level charging fault",
            "back glass / frame / buttons", "iPhone battery",
            "unlocking (proof of ownership)", "tablet / iPad repair",
            "something else"
        },
        Title = "What is wrong?"
    };
    private readonly Editor _issue = new() { Placeholder = "Tell us what happens and when it started", HeightRequest = 80 };
    private readonly DatePicker _day = new() { MinimumDate = DateTime.Today, Date = DateTime.Today };
    private readonly TimePicker _time = new() { Time = new TimeSpan(9, 0, 0) };
    private readonly CheckBox _pickup = new();
    private readonly CheckBox _consent = new();
    private readonly Label _result = new() { TextColor = CustomerUI.Muted, FontSize = 13 };
    private readonly VerticalStackLayout[] _panels = new VerticalStackLayout[3];
    private readonly ProgressBar _progress = new() { ProgressColor = Theme.Brand, HeightRequest = 6 };
    private readonly Label _progressText = new() { FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = Theme.BrandDark };
    private readonly Label _summary = new() { TextColor = CustomerUI.Ink, FontSize = 13 };
    private Button _backBtn = null!;
    private Button _nextBtn = null!;
    private int _step;

    public CustomerBookPage()
    {
        Title = "Book a repair";
        BackgroundColor = Theme.PageBg;

        var submit = CustomerUI.PrimaryButton("Confirm booking");
        submit.Clicked += OnSubmit;

        // Theme-aware inputs (dark mode: card surface + primary text instead of hard white)
        foreach (var input in new View[] { _name, _phone, _device, _model, _issue, _repair, _day, _time })
            input.SetValue(VisualElement.BackgroundProperty, Theme.Brush(Theme.CardBg));
        foreach (var entry in new InputView[] { _name, _phone, _device, _model, _issue })
        {
            entry.TextColor = Theme.TextPrimary;
            entry.PlaceholderColor = Theme.TextSecondary;
        }
        _repair.TextColor = Theme.TextPrimary;
        _day.TextColor = Theme.TextPrimary;
        _time.TextColor = Theme.TextPrimary;

        // 3-step wizard: 1 Your device → 2 Problem & timing → 3 Your details
        var step1 = new VerticalStackLayout { Spacing = 2 };
        step1.Children.Add(CustomerUI.FieldLabel("Device")); step1.Children.Add(_device);
        step1.Children.Add(CustomerUI.FieldLabel("Model")); step1.Children.Add(_model);
        step1.Children.Add(CustomerUI.FieldLabel("Repair type")); step1.Children.Add(_repair);

        var step2 = new VerticalStackLayout { Spacing = 2 };
        step2.Children.Add(CustomerUI.FieldLabel("Describe the issue")); step2.Children.Add(_issue);
        step2.Children.Add(CustomerUI.FieldLabel("Preferred drop-off day")); step2.Children.Add(_day);
        step2.Children.Add(CustomerUI.FieldLabel("Preferred time")); step2.Children.Add(_time);
        step2.Children.Add(new HorizontalStackLayout { Spacing = 8, Children = { _pickup, new Label { Text = "I want pickup at the shop", TextColor = CustomerUI.Ink, VerticalOptions = LayoutOptions.Center } } });

        var step3 = new VerticalStackLayout { Spacing = 2 };
        step3.Children.Add(new Label { Text = "Review your booking", FontAttributes = FontAttributes.Bold, FontSize = 14, TextColor = CustomerUI.BrandDark, Margin = new Thickness(0, 4, 0, 2) });
        step3.Children.Add(_summary);
        step3.Children.Add(CustomerUI.FieldLabel("Your name")); step3.Children.Add(_name);
        step3.Children.Add(CustomerUI.FieldLabel("Phone number")); step3.Children.Add(_phone);
        step3.Children.Add(new HorizontalStackLayout { Spacing = 8, Children = { _consent, new Label { Text = "I agree to be contacted about my repair", TextColor = CustomerUI.Ink, VerticalOptions = LayoutOptions.Center } } });
        step3.Children.Add(submit);

        _panels[0] = step1; _panels[1] = step2; _panels[2] = step3;

        _backBtn = CustomerUI.SecondaryButton("Back");
        _backBtn.Clicked += (_, _) => ShowStep(_step - 1);
        _nextBtn = CustomerUI.PrimaryButton("Continue");
        _nextBtn.Clicked += (_, _) =>
        {
            if (_step == 0 && (string.IsNullOrWhiteSpace(_device.Text) || _repair.SelectedItem is null))
            {
                _result.Text = "Tell us your device and what is wrong, then tap Continue.";
                return;
            }
            _result.Text = "";
            ShowStep(_step + 1);
        };

        var form = new VerticalStackLayout { Spacing = 8 };
        form.Children.Add(_progressText);
        form.Children.Add(_progress);
        form.Children.Add(step1);
        form.Children.Add(step2);
        form.Children.Add(step3);
        form.Children.Add(new HorizontalStackLayout
        {
            Spacing = 10,
            Children = { _backBtn, _nextBtn },
        });
        form.Children.Add(_result);
        ShowStep(0);
        _ = FlushBookingQueueAsync(); // send any bookings queued while offline

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    CustomerUI.Hero("Book a free diagnosis", "Pick a drop-off time and get a job code instantly. No charge to check your device."),
                    CustomerUI.Card(form)
                }
            }
        };
    }

    private void ShowStep(int index)
    {
        _step = Math.Clamp(index, 0, 2);
        string[] names = { "Your device", "Problem & timing", "Your details" };
        for (int i = 0; i < _panels.Length; i++)
            _panels[i].IsVisible = i == _step;
        _progress.Progress = (_step + 1) / 3.0;
        _progressText.Text = $"Step {_step + 1} of 3 — {names[_step]}";
        _backBtn.IsVisible = _step > 0;
        _nextBtn.IsVisible = _step < 2;
        if (_step == 2) UpdateSummary();
    }

    private void UpdateSummary()
    {
        string pickup = _pickup.IsChecked ? " · pickup at the shop" : "";
        _summary.Text =
            $"Device: {_device.Text?.Trim()}" +
            (string.IsNullOrWhiteSpace(_model.Text) ? "" : $" ({_model.Text.Trim()})") +
            $"\nRepair: {_repair.SelectedItem}" +
            $"\nDrop-off: {_day.Date:ddd dd MMM} at {_time.Time:hh\\:mm}{pickup}" +
            (string.IsNullOrWhiteSpace(_issue.Text) ? "" : $"\nIssue: {_issue.Text.Trim()}");
    }

    private async void OnSubmit(object? sender, EventArgs e)
    {
        _result.Text = "";
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_phone.Text) ||
            string.IsNullOrWhiteSpace(_device.Text) || _repair.SelectedItem is null || !_consent.IsChecked)
        {
            _result.Text = "Please add your name and phone number, and tick the consent box to confirm.";
            return;
        }
        try
        {
            var body = new
            {
                name = _name.Text.Trim(),
                phone = _phone.Text.Trim(),
                device = _device.Text.Trim(),
                model = _model.Text?.Trim() ?? "",
                repairType = _repair.SelectedItem.ToString(),
                issue = _issue.Text?.Trim() ?? "",
                day = $"{(_day.Date ?? DateTime.Today):yyyy-MM-dd}",
                time = $"{(_time.Time ?? TimeSpan.Zero):hh\\:mm}",
                pickup = _pickup.IsChecked,
                consent = true
            };
            var res = await App.Api.BookRepairAsync(body);
            if (res.Ok && !string.IsNullOrEmpty(res.Code))
            {
                OfflineCache.RememberJob(res.Code, _phone.Text, _device.Text);
                _result.Text = $"Booked! Your job code is {res.Code}. Show it at the shop, or use the Track tab to follow your repair.";
                await DisplayAlert("Booking confirmed", $"Job code: {res.Code}\n\nKeep this code to track your repair.", "OK");
            }
            else _result.Text = res.Error ?? "Booking could not be confirmed. Please try again or message us on WhatsApp.";
        }
        catch (Exception)
        {
            // Offline / network failure: queue the booking on-device and send it
            // automatically next time the Book page opens with a connection.
            try
            {
                OfflineCache.EnqueueBooking(JsonSerializer.Serialize(new
                {
                    name = _name.Text!.Trim(),
                    phone = _phone.Text!.Trim(),
                    device = _device.Text!.Trim(),
                    model = _model.Text?.Trim() ?? "",
                    repairType = _repair.SelectedItem!.ToString(),
                    issue = _issue.Text?.Trim() ?? "",
                    day = $"{(_day.Date ?? DateTime.Today):yyyy-MM-dd}",
                    time = $"{(_time.Time ?? TimeSpan.Zero):hh\\:mm}",
                    pickup = _pickup.IsChecked,
                    consent = true,
                }));
                _result.Text = "No connection right now — your booking is saved on this device and will send automatically when you're back online.";
            }
            catch (Exception ex) { _result.Text = "Booking failed: " + ex.Message; }
        }
    }

    private async Task FlushBookingQueueAsync()
    {
        var queue = OfflineCache.LoadBookingQueue();
        if (queue.Count == 0) return;
        var remaining = new List<string>();
        int sent = 0;
        string? firstCode = null;
        foreach (var payload in queue)
        {
            try
            {
                var element = JsonSerializer.Deserialize<JsonElement>(payload);
                var res = await App.Api.BookRepairAsync(element);
                if (res.Ok)
                {
                    sent++; firstCode ??= res.Code;
                    string? ph = element.TryGetProperty("phone", out var pv) ? pv.GetString() : null;
                    string? dv = element.TryGetProperty("device", out var dvp) ? dvp.GetString() : null;
                    if (!string.IsNullOrEmpty(res.Code)) OfflineCache.RememberJob(res.Code, ph, dv);
                }
                else remaining.Add(payload);
            }
            catch { remaining.Add(payload); }
        }
        OfflineCache.SaveBookingQueue(remaining);
        if (sent > 0)
            _result.Text = $"Your saved booking{(sent > 1 ? "s" : "")} sent — job code {firstCode}. Use the Track tab to follow your repair.";
    }
}

public sealed class CustomerTrackPage : ContentPage
{
    private readonly Entry _code = new() { Placeholder = "e.g. YB-A3K9QZ" };
    private readonly Entry _phone4 = new() { Placeholder = "Last 4 digits of your phone (if asked)", Keyboard = Keyboard.Numeric };
    private readonly Entry _phoneFull = new() { Placeholder = "e.g. 054 272 2170", Keyboard = Keyboard.Telephone };
    private readonly VerticalStackLayout _result = new() { Spacing = 6 };
    private readonly VerticalStackLayout _history = new() { Spacing = 6 };
    private readonly VerticalStackLayout _saved = new() { Spacing = 6 };

    public CustomerTrackPage()
    {
        Title = "Track repair";
        BackgroundColor = Theme.PageBg;
        var button = CustomerUI.PrimaryButton("Check status");
        button.Clicked += OnCheck;
        foreach (var entry in new[] { _code, _phone4, _phoneFull })
        {
            entry.Background = Theme.Brush(Theme.CardBg);
            entry.TextColor = Theme.TextPrimary;
            entry.PlaceholderColor = Theme.TextSecondary;
        }
        var findBtn = CustomerUI.SecondaryButton("Find my repairs");
        findBtn.Clicked += OnFindByPhone;
        var historyForm = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = "Forgot your job code?", FontAttributes = FontAttributes.Bold, FontSize = 15, TextColor = CustomerUI.BrandDark },
                new Label { Text = "Enter the phone number you booked with and we’ll list your repairs.", TextColor = CustomerUI.Muted, FontSize = 12 },
                CustomerUI.FieldLabel("Phone number"), _phoneFull,
                findBtn, _history
            }
        };
        var savedCard = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = "Saved on this device", FontAttributes = FontAttributes.Bold, FontSize = 15, TextColor = CustomerUI.BrandDark },
                new Label { Text = "Repairs you booked or checked here. Tap one to see its status.", TextColor = CustomerUI.Muted, FontSize = 12 },
                _saved
            }
        };
        var form = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                CustomerUI.FieldLabel("Job code"), _code,
                CustomerUI.FieldLabel("Phone last 4 (if protected)"), _phone4,
                button, _result
            }
        };
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    CustomerUI.Hero("Track my repair", "Enter the code from your booking to see the live status."),
                    CustomerUI.Card(form),
                    CustomerUI.Card(historyForm),
                    CustomerUI.Card(savedCard)
                }
            }
        };
        RenderSaved();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RenderSaved();
    }

    private void CheckJob(string code, string phone4)
    {
        _code.Text = code;
        _phone4.Text = phone4;
        OnCheck(this, EventArgs.Empty);
        RenderSaved();
    }

    private async void OnFindByPhone(object? sender, EventArgs e)
    {
        _history.Children.Clear();
        string phone = _phoneFull.Text?.Trim() ?? "";
        string digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 9)
        {
            _history.Children.Add(new Label { Text = "Enter the full phone number you booked with.", TextColor = CustomerUI.Muted });
            return;
        }
        _history.Children.Add(new Label { Text = "Looking up your repairs…", TextColor = CustomerUI.Muted });
        try
        {
            var jobs = await App.Api.GetJobsByPhoneAsync(phone);
            _history.Children.Clear();
            if (jobs.Count == 0)
            {
                _history.Children.Add(new Label { Text = "No repairs found for that number yet.", TextColor = CustomerUI.Muted });
                return;
            }
            foreach (var j in jobs)
            {
                string st = j.status ?? "";
                var card = new Frame
                {
                    Padding = new Thickness(12, 9),
                    BackgroundColor = Theme.CardBg,
                    BorderColor = Theme.Border,
                    CornerRadius = 12,
                    HasShadow = false,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 2,
                        Children =
                        {
                            new Label { Text = j.code + "  ·  " + st.ToUpperInvariant(), FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = StatusColor(st) },
                            new Label { Text = j.device, FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = CustomerUI.Ink },
                            new Label { Text = (string.IsNullOrEmpty(j.issue) ? "" : j.issue + "\n") + $"Drop-off: {j.day} at {j.time}", TextColor = CustomerUI.Muted, FontSize = 12 },
                        }
                    }
                };
                string codeCopy = j.code;
                card.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(() => CheckJob(codeCopy, OfflineCache.Last4Of(phone)))
                });
                _history.Children.Add(card);
            }
        }
        catch (Exception ex)
        {
            _history.Children.Clear();
            _history.Children.Add(new Label { Text = "Lookup failed: " + ex.Message, TextColor = CustomerUI.Muted });
        }
    }

    private void RenderSaved()
    {
        _saved.Children.Clear();
        var jobs = OfflineCache.LoadMyJobs();
        if (jobs.Count == 0)
        {
            _saved.Children.Add(new Label { Text = "Nothing saved yet — repairs you book or check on this device will appear here.", TextColor = CustomerUI.Muted, FontSize = 12 });
            return;
        }
        foreach (var j in jobs)
        {
            string codeCopy = j.Code, p4 = j.Phone4;
            var row = new Frame
            {
                Padding = new Thickness(12, 9),
                BackgroundColor = Theme.CardBg,
                BorderColor = Theme.Border,
                CornerRadius = 12,
                HasShadow = false,
                Content = new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Label { Text = "▣", FontSize = 16, TextColor = CustomerUI.Brand },
                        new VerticalStackLayout
                        {
                            Spacing = 1,
                            Children =
                            {
                                new Label { Text = j.Code, FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = CustomerUI.Ink },
                                new Label { Text = string.IsNullOrEmpty(j.Device) ? "Saved " + j.SavedAt : j.Device + " · saved " + j.SavedAt, TextColor = CustomerUI.Muted, FontSize = 12 },
                            }
                        }
                    }
                }
            };
            row.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => CheckJob(codeCopy, p4))
            });
            _saved.Children.Add(row);
        }
    }

    private static Color StatusColor(string status)
    {
        return (status ?? "").Trim().ToLowerInvariant() switch
        {
            "ready" or "done" or "completed" or "ready for collection" => Theme.Success,
            "cancelled" => Theme.Danger,
            _ => CustomerUI.Brand,
        };
    }

    private async void OnCheck(object? sender, EventArgs e)
    {
        _result.Children.Clear();
        if (string.IsNullOrWhiteSpace(_code.Text))
        {
            _result.Children.Add(new Label { Text = "Enter your job code.", TextColor = CustomerUI.Muted });
            return;
        }
        try
        {
            var res = await App.Api.TrackJobAsync(_code.Text.Trim().ToUpperInvariant(), _phone4.Text?.Trim() ?? "");
            var job = res.job;
            if (job is null)
            {
                _result.Children.Add(new Label { Text = "No job found for that code.", TextColor = CustomerUI.Muted });
                return;
            }
            if (job.status == "PROTECTED")
            {
                _result.Children.Add(new Label { Text = "This booking is protected. Enter the last 4 digits of the phone number you booked with.", TextColor = CustomerUI.Muted });
                return;
            }
            OfflineCache.RememberJob(_code.Text.Trim().ToUpperInvariant(), _phone4.Text, job.device);
            var color = job.status.ToLowerInvariant() switch
            {
                "ready" or "done" or "completed" => Theme.Success,
                "cancelled" => Theme.Danger,
                _ => CustomerUI.Brand
            };
            _result.Children.Add(new Label { Text = job.status.ToUpperInvariant(), FontAttributes = FontAttributes.Bold, FontSize = 18, TextColor = color });

            // Visual status timeline: Received → Diagnosing → In progress → Ready → Collected
            string s = job.status.ToLowerInvariant().Trim();
            string[] stages = { "Received", "Diagnosing", "In progress", "Ready", "Collected" };
            int stage = s switch
            {
                "diagnosing" or "checking" or "diagnosis" => 1,
                "awaiting approval" or "awaiting parts" or "in progress" or "repairing" or "working" or "parts" => 2,
                "ready" or "waiting collection" or "ready for collection" => 3,
                "done" or "completed" or "collected" or "picked up" => 4,
                _ => 0,
            };
            if (s == "cancelled")
            {
                _result.Children.Add(new Label { Text = "This booking was cancelled. Message us on WhatsApp if you still need help with this device.", TextColor = Theme.Danger });
            }
            else
            {
                var timeline = new VerticalStackLayout { Spacing = 0, Margin = new Thickness(0, 6) };
                for (int i = 0; i < stages.Length; i++)
                {
                    bool done = i < stage;
                    bool current = i == stage;
                    var row = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitionCollection
                        {
                            new ColumnDefinition(28), new ColumnDefinition(GridLength.Star),
                        },
                        Children =
                        {
                            new Label
                            {
                                Text = done ? "✓" : current ? "●" : "○",
                                FontSize = current ? 15 : 16,
                                TextColor = done ? Theme.Success : current ? CustomerUI.Brand : CustomerUI.Muted,
                                HorizontalTextAlignment = TextAlignment.Center,
                                VerticalTextAlignment = TextAlignment.Center,
                            },
                            new Label
                            {
                                Text = stages[i] + (current ? "  ·  current step" : ""),
                                FontSize = 13,
                                FontAttributes = current ? FontAttributes.Bold : FontAttributes.None,
                                TextColor = current || done ? CustomerUI.Ink : CustomerUI.Muted,
                                VerticalTextAlignment = TextAlignment.Center,
                            },
                        },
                    };
                    row.SetColumn((View)row.Children[0], 0);
                    row.SetColumn((View)row.Children[1], 1);
                    timeline.Children.Add(row);
                    if (i < stages.Length - 1)
                    {
                        timeline.Children.Add(new BoxView
                        {
                            WidthRequest = 2,
                            HeightRequest = 14,
                            HorizontalOptions = LayoutOptions.Start,
                            Margin = new Thickness(13, 0, 0, 0),
                            Background = Theme.Brush(i < stage ? Theme.Success : Theme.Border),
                        });
                    }
                }
                _result.Children.Add(timeline);
            }

            _result.Children.Add(new Label { Text = job.device, FontAttributes = FontAttributes.Bold, TextColor = CustomerUI.Ink });
            _result.Children.Add(new Label { Text = string.IsNullOrEmpty(job.issue) ? "" : "Issue: " + job.issue, TextColor = CustomerUI.Muted });
            _result.Children.Add(new Label { Text = $"Drop-off: {job.day} at {job.time}" + (job.pickup ? " · pickup" : ""), TextColor = CustomerUI.Muted });
        }
        catch (Exception ex)
        {
            _result.Children.Add(new Label { Text = "Status unavailable: " + ex.Message, TextColor = CustomerUI.Muted });
        }
    }
}

public sealed class CustomerContactPage : ContentPage
{
    private readonly Entry _revName = new() { Placeholder = "Your name" };
    private readonly Editor _revText = new() { Placeholder = "How was your repair / purchase?", HeightRequest = 76 };
    private readonly Label _revStatus = new() { TextColor = CustomerUI.Muted, FontSize = 13 };
    private readonly VerticalStackLayout _approved = new() { Spacing = 8 };
    private readonly Button[] _stars = new Button[5];
    private int _rating;

    public CustomerContactPage()
    {
        Title = "Contact";
        BackgroundColor = Theme.PageBg;

        var call = CustomerUI.Card(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = "Call the shop", FontAttributes = FontAttributes.Bold, TextColor = CustomerUI.BrandDark },
                new Label { Text = "054 272 2170", TextColor = CustomerUI.Ink }
            }
        });
        call.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await Launcher.OpenAsync("tel:+233542722170"))
        });

        var chat = CustomerUI.Card(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = "Chat on WhatsApp", FontAttributes = FontAttributes.Bold, TextColor = Theme.Success },
                new Label { Text = "050 283 2593", TextColor = CustomerUI.Ink }
            }
        });
        chat.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await Launcher.OpenAsync("https://wa.me/233502832593"))
        });

        var visit = CustomerUI.Card(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = "Visit us", FontAttributes = FontAttributes.Bold, TextColor = CustomerUI.BrandDark },
                new Label { Text = "Asokore, Koforidua, Eastern Region, Ghana\nMon–Sat, 8am–7pm", TextColor = CustomerUI.Ink }
            }
        });
        visit.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await Launcher.OpenAsync("https://maps.app.goo.gl/JVS3wEH1ienpA7eq6"))
        });

        // --- Leave a review (Phase 11): stored on the server, shown after approval ---
        foreach (var input in new View[] { _revName, _revText })
            input.SetValue(VisualElement.BackgroundProperty, Theme.Brush(Theme.CardBg));
        _revName.TextColor = Theme.TextPrimary;
        _revName.PlaceholderColor = Theme.TextSecondary;
        _revText.TextColor = Theme.TextPrimary;
        _revText.PlaceholderColor = Theme.TextSecondary;

        var starsRow = new HorizontalStackLayout { Spacing = 6 };
        for (int i = 0; i < 5; i++)
        {
            int v = i + 1;
            var b = new Button
            {
                Text = "★",
                FontSize = 20,
                WidthRequest = 44,
                HeightRequest = 44,
                Padding = new Thickness(0),
                CornerRadius = 22,
                BorderWidth = 1.5,
            };
            b.Clicked += (_, _) => { _rating = v; StyleStars(); };
            _stars[i] = b;
            starsRow.Children.Add(b);
        }
        StyleStars();

        var submit = CustomerUI.PrimaryButton("Send review");
        submit.Clicked += OnSubmitReview;
        var reviewForm = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = "Rate your experience", FontAttributes = FontAttributes.Bold, FontSize = 15, TextColor = CustomerUI.BrandDark },
                new Label { Text = "Had a repair or bought from us? Your review helps neighbours choose with confidence.", TextColor = CustomerUI.Muted, FontSize = 12 },
                CustomerUI.FieldLabel("Your rating"), starsRow,
                CustomerUI.FieldLabel("Your name"), _revName,
                CustomerUI.FieldLabel("Your review"), _revText,
                submit, _revStatus,
            }
        };

        var approvedCard = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                new Label { Text = "What customers say", FontAttributes = FontAttributes.Bold, FontSize = 15, TextColor = CustomerUI.BrandDark },
                _approved,
            }
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    CustomerUI.Hero("Find us & talk to us", "We are open Monday to Saturday, 8am to 7pm."),
                    call, chat, visit,
                    CustomerUI.Card(reviewForm),
                    CustomerUI.Card(approvedCard),
                }
            }
        };
        _ = LoadApprovedAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = LoadApprovedAsync();
    }

    private void StyleStars()
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            bool on = i < _rating;
            _stars[i].Background = Theme.Brush(on ? Theme.Brand : Theme.CardBg);
            _stars[i].BorderColor = Theme.Border;
            _stars[i].TextColor = on ? Colors.White : Theme.TextSecondary;
        }
    }

    private async void OnSubmitReview(object? sender, EventArgs e)
    {
        _revStatus.TextColor = CustomerUI.Muted;
        if (_rating == 0)
        {
            _revStatus.Text = "Tap the stars to choose your rating.";
            return;
        }
        if (string.IsNullOrWhiteSpace(_revName.Text) || string.IsNullOrWhiteSpace(_revText.Text))
        {
            _revStatus.Text = "Please add your name and a few words about your experience.";
            return;
        }
        _revStatus.Text = "Sending…";
        try
        {
            var res = await App.Api.SubmitReviewAsync(new
            {
                name = _revName.Text.Trim(),
                rating = _rating,
                text = _revText.Text.Trim(),
            });
            if (res.Ok)
            {
                _revStatus.Text = "Thank you! Your review was received — it will appear here once the shop approves it.";
                _revText.Text = "";
            }
            else _revStatus.Text = res.Error ?? "Could not send your review. Please try again.";
        }
        catch (Exception ex)
        {
            _revStatus.Text = "Could not send: " + ex.Message;
        }
    }

    private async Task LoadApprovedAsync()
    {
        try
        {
            var reviews = await App.Api.GetPublicReviewsAsync();
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _approved.Children.Clear();
                if (reviews.Count == 0)
                {
                    _approved.Children.Add(new Label { Text = "No reviews yet — be the first to share your experience.", TextColor = CustomerUI.Muted, FontSize = 12 });
                    return;
                }
                foreach (var r in reviews.Take(5))
                {
                    string stars = new string('★', Math.Clamp(r.rating, 0, 5));
                    _approved.Children.Add(new VerticalStackLayout
                    {
                        Spacing = 2,
                        Children =
                        {
                            new Label { Text = stars + "  " + r.name, FontAttributes = FontAttributes.Bold, FontSize = 13, TextColor = CustomerUI.BrandDark },
                            new Label { Text = r.text, TextColor = CustomerUI.Ink, FontSize = 13 },
                        }
                    });
                }
            });
        }
        catch { /* approved list is best-effort; form still works when back online */ }
    }
}
