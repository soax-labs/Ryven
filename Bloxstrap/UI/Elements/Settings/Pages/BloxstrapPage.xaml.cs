using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for BloxstrapPage.xaml
    /// </summary>
    public partial class BloxstrapPage
    {
        public BloxstrapPage()
        {
            DataContext = new BloxstrapViewModel();
            InitializeComponent();
            ShowVersions(null, null);
        }

        private void ShowVersions(string? current, string? previous)
        {
            var settings = App.Settings.Prop;
            var options = new Dictionary<string, string> { [""] = "Automatic (recommended)" };
            void Add(string? id, string label)
            {
                if (Bloxstrap.Utility.PlayerVersions.Valid(id))
                    options.TryAdd(id!, $"{label} · {id}");
            }

            Add(current, "Current");
            Add(previous, "Previous");
            Add(settings.PlayerVersionPin, "Pinned");
            foreach (var id in settings.PlayerVersionHistory ?? new List<string>())
                Add(id, "Saved");

            var pin = settings.PlayerVersionPin ?? "";
            Versions.ItemsSource = options;
            Versions.SelectedValue = options.ContainsKey(pin) ? pin : "";
        }

        private void SelectVersion(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (Versions.SelectedValue is string id)
                App.Settings.Prop.PlayerVersionPin = id;
        }

        private async void RefreshVersions(object sender, System.Windows.RoutedEventArgs e)
        {
            Refresh.IsEnabled = false;
            VersionStatus.Text = "Checking Windows releases…";
            var results = await Task.WhenAll(Bloxstrap.Utility.PlayerVersions.Fetch(false), Bloxstrap.Utility.PlayerVersions.Fetch(true));
            var settings = App.Settings.Prop;
            settings.PlayerVersionHistory = results.Concat(settings.PlayerVersionHistory ?? new List<string>())
                .Where(Bloxstrap.Utility.PlayerVersions.Valid).Select(id => id!).Distinct().Take(12).ToList();
            ShowVersions(results[0], results[1]);
            VersionStatus.Text = results.All(id => id != null) ? "Updated from WEAO" : "Some releases unavailable. Try again later.";
            Refresh.IsEnabled = true;
        }
    }
}
