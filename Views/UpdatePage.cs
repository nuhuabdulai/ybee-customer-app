using Microsoft.Maui.Controls;
using YbeeShopManager.Services;

namespace YbeeShopManager.Views;

public sealed class UpdatePage : ContentPage
{
    private readonly UpdateService _updater = new();
    private readonly Label _latest = new() { Text = "Checking…", TextColor = CustomerUI.Muted };
    private readonly Label _notes = new() { TextColor = CustomerUI.Muted, FontSize = 12 };
    private readonly Label _status = new() { TextColor = CustomerUI.Muted, FontSize = 12 };
    private readonly Button _install;
    private AppUpdate? _update;

    public UpdatePage()
    {
        Title = "Update";
        BackgroundColor = Theme.PageBg;

        var check = CustomerUI.SecondaryButton("Check for updates");
        check.Clicked += async (_, _) => await CheckAsync();
        _install = CustomerUI.PrimaryButton("Download & install");
        _install.IsVisible = false;
        _install.Clicked += async (_, _) => await InstallAsync();

        var card = CustomerUI.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                new Label { Text = "App update", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = CustomerUI.BrandDark },
                new Label { Text = "Current version: " + UpdateService.CurrentVersion, TextColor = CustomerUI.Ink },
                _latest,
                _notes,
                new HorizontalStackLayout { Spacing = 10, Children = { check, _install } },
                _status
            }
        });

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    CustomerUI.Hero("Stay up to date", "New features and fixes are installed with one tap."),
                    card
                }
            }
        };

        _ = CheckAsync();
    }

    private async Task CheckAsync()
    {
        _status.Text = "Checking for a new version…";
        _install.IsVisible = false;
        try
        {
            _update = await _updater.CheckAsync();
            if (UpdateService.IsNewer(_update))
            {
                _latest.Text = "New version available: " + _update!.version;
                _notes.Text = _update.notes;
                _install.IsVisible = true;
                _status.Text = "Ready to install.";
            }
            else
            {
                _latest.Text = "You are on the latest version.";
                _notes.Text = "";
                _status.Text = "";
            }
        }
        catch (Exception ex)
        {
            _latest.Text = "Could not check right now.";
            _status.Text = ex.Message;
        }
    }

    private async Task InstallAsync()
    {
        if (_update is null) return;
        _status.Text = "Downloading installer…";
        try
        {
            var path = await _updater.DownloadAsync(_update);
            _status.Text = "Installer downloaded. Opening it now…";
            UpdateService.Install(path);
        }
        catch (Exception ex) { _status.Text = "Download failed: " + ex.Message; }
    }
}
