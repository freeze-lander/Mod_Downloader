using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Mod_Downloader
{
    public partial class MainWindow : Window
    {
        private ModrinthApiService _apiService = new ModrinthApiService();
        private List<ModItem> _basket = new List<ModItem>();

        public MainWindow()
        {
            InitializeComponent();
            // Clear the design-time example cards
            SearchResultsPanel.Children.Clear();
            UpdateBasketUI();
        }

        // ================= WINDOW CONTROLS =================

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = this.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // ================= ERROR HANDLING =================

        public void ShowError(string message)
        {
            if (ErrorMessageText != null && ErrorMessageBanner != null)
            {
                ErrorMessageText.Text = message;
                ErrorMessageBanner.Visibility = Visibility.Visible;
            }
        }

        private void HideError_Click(object sender, RoutedEventArgs e)
        {
            ErrorMessageBanner.Visibility = Visibility.Collapsed;
        }

        // ================= SEARCH & ADD LOGIC =================

        private async void SearchMods_Click(object sender, RoutedEventArgs e)
        {
            string query = SearchInput.Text;
            string version = VersionInput.Text;
            string loader = (LoaderInput.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Fabric";

            if (string.IsNullOrWhiteSpace(query) || query == "Search mod name...") return;

            SearchResultsPanel.Children.Clear();
            SearchResultsPanel.Children.Add(new TextBlock { Text = "Searching Modrinth...", Foreground = Brushes.White, Margin = new Thickness(10) });

            try
            {
                var results = await _apiService.SearchModsAsync(query, version, loader);
                SearchResultsPanel.Children.Clear();

                if (results.Count == 0)
                {
                    SearchResultsPanel.Children.Add(new TextBlock { Text = "No mods found.", Foreground = (Brush)FindResource("TextMuted"), Margin = new Thickness(10) });
                    return;
                }

                foreach (var mod in results)
                {
                    SearchResultsPanel.Children.Add(CreateModResultCard(mod));
                }
            }
            catch (Exception ex)
            {
                ShowError("Search failed: " + ex.Message);
            }
        }

        private async Task AddToBasketRecursive(ModItem mod, bool isDependency = false)
        {
            // Avoid duplicates
            if (_basket.Any(m => m.Id == mod.Id)) return;

            // Get specific version for the game version and loader
            var versionInfo = await _apiService.GetVersionAsync(mod.Id, mod.GameVersion, mod.Loader);
            if (versionInfo == null)
            {
                if (!isDependency) ShowError($"Could not find a {mod.Loader} version for {mod.Title} on {mod.GameVersion}");
                return;
            }

            // Extract file info (Primary file preferred)
            var file = versionInfo.Files.FirstOrDefault(f => f.Primary) ?? versionInfo.Files.FirstOrDefault();
            if (file == null) return;

            mod.DownloadUrl = file.Url;
            mod.FileName = file.Filename; // Exact name from Modrinth
            mod.IsDependency = isDependency;

            _basket.Add(mod);
            UpdateBasketUI();

            // Handle Dependencies
            foreach (var dep in versionInfo.Dependencies)
            {
                if (dep.DependencyType == "required" && !string.IsNullOrEmpty(dep.ProjectId))
                {
                    if (_basket.Any(m => m.Id == dep.ProjectId)) continue;

                    var depProject = await _apiService.GetProjectAsync(dep.ProjectId);
                    if (depProject != null)
                    {
                        var depItem = new ModItem
                        {
                            Id = depProject.Id,
                            Title = depProject.Title,
                            GameVersion = mod.GameVersion,
                            Loader = mod.Loader
                        };
                        await AddToBasketRecursive(depItem, true);
                    }
                }
            }
        }

        // ================= UI GENERATION =================

        private Border CreateModResultCard(ModItem mod)
        {
            var card = new Border { Style = (Style)FindResource("ModCardStyle") };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 12, 0), Background = (Brush)FindResource("CardHoverBg") };
            if (!string.IsNullOrEmpty(mod.IconUrl))
                icon.Background = new ImageBrush(new BitmapImage(new Uri(mod.IconUrl)));

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock { Text = mod.Title, Foreground = (Brush)FindResource("TextPrimary"), FontWeight = FontWeights.SemiBold });
            info.Children.Add(new TextBlock { Text = mod.Description, Foreground = (Brush)FindResource("TextMuted"), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis });

            var addBtn = new Button { Content = "+ Add", Style = (Style)FindResource("GhostButtonStyle"), VerticalAlignment = VerticalAlignment.Center };
            addBtn.Click += async (s, e) => {
                addBtn.IsEnabled = false;
                addBtn.Content = "Adding...";
                await AddToBasketRecursive(mod);
                addBtn.IsEnabled = true;
                addBtn.Content = "+ Add";
            };

            Grid.SetColumn(icon, 0); Grid.SetColumn(info, 1); Grid.SetColumn(addBtn, 2);
            grid.Children.Add(icon); grid.Children.Add(info); grid.Children.Add(addBtn);
            card.Child = grid;
            return card;
        }

        private void UpdateBasketUI()
        {
            BasketPanel.Children.Clear();
            BasketCountText.Text = $"{_basket.Count} Mods";
            EmptyBasketState.Visibility = _basket.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            foreach (var mod in _basket)
            {
                var card = new Border { Style = (Style)FindResource("ModCardStyle") };
                if (mod.IsDependency) card.Opacity = 0.7;

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var stack = new StackPanel();
                var title = new TextBlock { Text = mod.Title + (mod.IsDependency ? " (Dep)" : ""), Foreground = (Brush)FindResource("TextPrimary"), FontWeight = FontWeights.SemiBold };
                var sub = new TextBlock { Text = mod.FileName, Foreground = (Brush)FindResource("TextMuted"), FontSize = 10 };
                stack.Children.Add(title); stack.Children.Add(sub);

                var remBtn = new Button { Content = "✕", Style = (Style)FindResource("IconButtonStyle"), VerticalAlignment = VerticalAlignment.Center };
                remBtn.Click += (s, e) => { _basket.Remove(mod); UpdateBasketUI(); };

                Grid.SetColumn(stack, 0); Grid.SetColumn(remBtn, 1);
                grid.Children.Add(stack); grid.Children.Add(remBtn);
                card.Child = grid;
                BasketPanel.Children.Add(card);
            }
        }

        // ================= DOWNLOAD & ACTION HANDLERS =================

        private async void DownloadZip_Click(object sender, RoutedEventArgs e)
        {
            if (_basket.Count == 0) return;

            var sfd = new SaveFileDialog { Filter = "Zip Files|*.zip", FileName = "mods_package.zip" };
            if (sfd.ShowDialog() == true)
            {
                ProgressContainer.Visibility = Visibility.Visible;
                DownloadBtn.IsEnabled = false;

                try
                {
                    using (var fs = new FileStream(sfd.FileName, FileMode.Create))
                    using (var arch = new ZipArchive(fs, ZipArchiveMode.Create))
                    {
                        for (int i = 0; i < _basket.Count; i++)
                        {
                            var mod = _basket[i];
                            ProgressStatus.Text = $"Downloading {mod.FileName}...";
                            ProgressBar.Value = ((double)i / _basket.Count) * 100;

                            var data = await _apiService.DownloadFileAsync(mod.DownloadUrl!);
                            var entry = arch.CreateEntry(mod.FileName ?? (mod.Title + ".jar"));
                            using (var es = entry.Open()) await es.WriteAsync(data, 0, data.Length);
                        }
                    }
                    MessageBox.Show("All mods and dependencies downloaded successfully!", "Done");
                }
                catch (Exception ex) { ShowError(ex.Message); }
                finally { ProgressContainer.Visibility = Visibility.Collapsed; DownloadBtn.IsEnabled = true; }
            }
        }

        private void ClearBasket_Click(object sender, RoutedEventArgs e)
        {
            _basket.Clear();
            UpdateBasketUI();
        }

        // ================= PLACEHOLDER BEHAVIOR =================

        private void RemovePlaceholder(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && (tb.Text == "Search mod name..." || tb.Text == "1.20.1"))
            {
                tb.Text = "";
                tb.Foreground = Brushes.White;
            }
        }

        private void AddPlaceholder(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && string.IsNullOrWhiteSpace(tb.Text))
            {
                tb.Foreground = (Brush)FindResource("TextMuted");
                if (tb.Name == "SearchInput") tb.Text = "Search mod name...";
                else if (tb.Name == "VersionInput") tb.Text = "1.20.1";
            }
        }
    }
}