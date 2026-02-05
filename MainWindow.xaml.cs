using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using System.Windows.Data;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Dziennik_awarii
{
    public class LogEntry
    {
        public DateTime Data { get; set; }
        public string Opis { get; set; }
        public string Maszyna { get; set; }
        public string Wykonawca { get; set; }
        
        
    }

    /// <summary>
    /// Logika interakcji dla klasy MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<LogEntry> _entries = new ObservableCollection<LogEntry>();
        private readonly string _storagePath;
        private ICollectionView _view;
        private string _role = string.Empty;
        private readonly string _adminPassword = "admin123";
        private readonly string _automatykPassword = "auto123";
        // Konfiguracja aktualizacji (zmień na własne adresy URL)
        private const string UpdateVersionUrl = "https://example.com/dziennikawarii/version.txt";
        private const string UpdateInstallerUrl = "https://example.com/dziennikawarii/DziennikAwariiSetup.exe";

        public MainWindow()
        {
            InitializeComponent();

            _storagePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "dziennik_awarii.csv");
            _view = CollectionViewSource.GetDefaultView(_entries);
            EntriesGrid.ItemsSource = _view;
            LoadEntries();

            // Apply permissions after the window is fully loaded and check for updates
            this.Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Default to Admin role since login UI is hidden
            if (string.IsNullOrEmpty(_role))
            {
                _role = "Admin";
                LoginStatus.Text = "Zalogowano jako Admin";
            }
            ApplyRolePermissions();

            // Start clock
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (o, args) =>
            {
                if (ClockLabel != null)
                {
                    ClockLabel.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                }
            };
            timer.Start();

            // Check for updates in background
            await CheckForUpdatesAsync();
        }

        public void SetAuthenticatedRole(string role)
        {
            _role = role ?? string.Empty;
            if (string.Equals(_role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                LoginStatus.Text = "Zalogowano jako Admin";
            }
            else if (string.Equals(_role, "Automatyk", StringComparison.OrdinalIgnoreCase))
            {
                LoginStatus.Text = "Zalogowano jako Automatyk";
            }
            else
            {
                LoginStatus.Text = string.Empty;
            }
            ApplyRolePermissions();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = RoleInput.SelectedItem as ComboBoxItem;
            var role = selectedItem != null ? selectedItem.Content?.ToString() : string.Empty;
            var pwd = PasswordInput.Password ?? string.Empty;

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && pwd == _adminPassword)
            {
                _role = "Admin";
                LoginStatus.Text = "Zalogowano jako Admin";
            }
            else if (string.Equals(role, "Automatyk", StringComparison.OrdinalIgnoreCase) && pwd == _automatykPassword)
            {
                _role = "Automatyk";
                LoginStatus.Text = "Zalogowano jako Automatyk";
            }
            else
            {
                _role = string.Empty;
                LoginStatus.Text = "Błędne dane logowania";
            }
            ApplyRolePermissions();
        }

        private void RoleInput_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // No action needed on selection change for now
        }

        private void ApplyRolePermissions()
        {
            var isAdmin = string.Equals(_role, "Admin", StringComparison.OrdinalIgnoreCase);

            DateInput.IsEnabled = isAdmin;
            OpisInput.IsEnabled = isAdmin;
            MaszynaInput.IsEnabled = isAdmin;
            WykonawcaInput.IsEnabled = isAdmin;
            

            DodajButton.IsEnabled = isAdmin;
            ZapiszTxtButton.IsEnabled = isAdmin;
            ZapiszExcelButton.IsEnabled = isAdmin;

            EntriesGrid.IsReadOnly = !isAdmin;
        }

        private void EntriesGrid_CurrentCellChanged(object sender, EventArgs e)
        {
            // Persist any changes made to checkbox flags
            SaveEntries();
        }

        private void Dodaj_Click(object sender, RoutedEventArgs e)
        {
            if (!string.Equals(_role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Tylko Admin może dodawać wpisy.", "Brak uprawnień", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var date = DateInput.SelectedDate ?? DateTime.Today;
            // assign current time to the entry when adding
            date = date.Date + DateTime.Now.TimeOfDay;
            var opis = OpisInput.Text?.Trim();
            var selectedItem = MaszynaInput.SelectedItem as ComboBoxItem;
            var maszyna = selectedItem != null ? selectedItem.Content?.ToString() : null;
            var wykonawca = WykonawcaInput.Text?.Trim();
            

            if (string.IsNullOrWhiteSpace(opis) || string.IsNullOrWhiteSpace(maszyna) || string.IsNullOrWhiteSpace(wykonawca))
            {
                MessageBox.Show("Wypełnij wszystkie pola.", "Brak danych", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var entry = new LogEntry
            {
                Data = date,
                Opis = opis,
                Maszyna = maszyna,
                Wykonawca = wykonawca,
                
            };
            _entries.Add(entry);
            SaveEntries();

            OpisInput.Clear();
            MaszynaInput.SelectedIndex = -1;
            WykonawcaInput.Clear();
            
            DateInput.SelectedDate = DateTime.Today;
            
        }

        private void ZapiszTxt_Click(object sender, RoutedEventArgs e)
        {
            var sfd = new SaveFileDialog
            {
                Filter = "Plik tekstowy (*.txt)|*.txt",
                FileName = "dziennik_awarii.txt"
            };
            if (sfd.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    foreach (var entry in _entries)
                    {
                        sb.AppendLine($"{entry.Data:dd.MM.yyyy HH:mm} | {entry.Maszyna} | {entry.Wykonawca} | {entry.Opis}");
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Zapisano do TXT.", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Błąd zapisu TXT: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ZapiszExcel_Click(object sender, RoutedEventArgs e)
        {
            var sfd = new SaveFileDialog
            {
                Filter = "Plik CSV (*.csv)|*.csv",
                FileName = "dziennik_awarii.csv"
            };
            if (sfd.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("Data;Maszyna;Wykonawca;Opis");
                    foreach (var entry in _entries)
                    {
                        sb.AppendLine(string.Join(";", entry.Data.ToString("dd.MM.yyyy HH:mm"), Escape(entry.Maszyna), Escape(entry.Wykonawca), Escape(entry.Opis)));
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Zapisano do CSV (Excel).", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Błąd zapisu CSV: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void SprawdzAktualizacje_Click(object sender, RoutedEventArgs e)
        {
            await CheckForUpdatesAsync();
        }

        private void SearchMaszynaInput_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            var term = SearchMaszynaInput.Text?.Trim();
            if (string.IsNullOrEmpty(term))
            {
                _view.Filter = null;
            }
            else
            {
                _view.Filter = o =>
                {
                    var le = o as LogEntry;
                    if (le == null) return false;
                    return le.Maszyna != null && le.Maszyna.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
                };
            }
            _view.Refresh();
        }

        private void LoadEntries()
        {
            if (!File.Exists(_storagePath)) return;

            try
            {
                foreach (var line in File.ReadAllLines(_storagePath, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split(';');
                    if (parts.Length >= 7)
                    {
                        // Extended format (legacy variants). First field may contain date or date+time.
                        if (!DateTime.TryParse(parts[0], out var dt)) continue;
                        _entries.Add(new LogEntry
                        {
                            Data = dt,
                            Maszyna = parts[1],
                            Wykonawca = parts[2],
                            Opis = parts[3]
                        });
                    }
                    else if (parts.Length == 6)
                    {
                        // Previous format: Data;Maszyna;Wykonawca;DoZrobienia;DoSprawdzenia;Opis
                        if (!DateTime.TryParse(parts[0], out var dt)) continue;
                        _entries.Add(new LogEntry
                        {
                            Data = dt,
                            Maszyna = parts[1],
                            Wykonawca = parts[2],
                            // Ignore legacy DoZrobienia (parts[3])
                            Opis = parts[5]
                        });
                    }
                    else if (parts.Length >= 4)
                    {
                        // Old format: Data;Opis;Maszyna;Wykonawca[;flags]
                        if (!DateTime.TryParse(parts[0], out var dt)) continue;
                        var entry = new LogEntry
                        {
                            Data = dt,
                            Opis = parts[1],
                            Maszyna = parts[2],
                            Wykonawca = parts[3]
                        };
                        if (parts.Length >= 6)
                        {
                            // parts[4] was legacy DoZrobienia; parts[5] was legacy DoSprawdzenia; ignore
                        }
                        _entries.Add(entry);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nie udało się wczytać pliku dziennika: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveEntries()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var e in _entries)
                {
                    // Save in minimal format with time
                    sb.AppendLine(string.Join(";", e.Data.ToString("dd.MM.yyyy HH:mm"), Escape(e.Maszyna), Escape(e.Wykonawca), Escape(e.Opis)));
                }
                File.WriteAllText(_storagePath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nie udało się zapisać pliku dziennika: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string Escape(string s)
        {
            if (s == null) return string.Empty;
            s = s.Replace("\r", " ").Replace("\n", " ");
            s = s.Replace(";", ",");
            return s;
        }

        private async Task CheckForUpdatesAsync()
        {
            try
            {
                var versionUrl = UpdateVersionUrl;
                var installerUrl = UpdateInstallerUrl;
                if (string.IsNullOrWhiteSpace(versionUrl) || string.IsNullOrWhiteSpace(installerUrl))
                    return;

                var asm = Assembly.GetExecutingAssembly();
                var fvi = FileVersionInfo.GetVersionInfo(asm.Location);
                Version currentVersion;
                if (!Version.TryParse(fvi.FileVersion, out currentVersion))
                    currentVersion = new Version(1, 0, 0, 0);

                using (var wc = new WebClient())
                {
                    string remote = await wc.DownloadStringTaskAsync(new Uri(versionUrl));
                    if (string.IsNullOrWhiteSpace(remote)) return;
                    var firstLine = remote.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                    if (!Version.TryParse(firstLine, out var remoteVersion)) return;

                    if (remoteVersion > currentVersion)
                    {
                        var res = MessageBox.Show(
                            $"Dostępna jest nowa wersja: {remoteVersion}.\nTwoja wersja: {currentVersion}.\nCzy chcesz zaktualizować teraz?",
                            "Aktualizacja dostępna",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Information);
                        if (res == MessageBoxResult.Yes)
                        {
                            string tempPath = Path.Combine(Path.GetTempPath(), "DziennikAwariiSetup.exe");
                            await wc.DownloadFileTaskAsync(new Uri(installerUrl), tempPath);

                            var startInfo = new ProcessStartInfo
                            {
                                FileName = tempPath,
                                Arguments = "/VERYSILENT /NORESTART",
                                UseShellExecute = true,
                                Verb = "runas"
                            };
                            try
                            {
                                Process.Start(startInfo);
                                Application.Current.Shutdown();
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show("Nie udało się uruchomić instalatora aktualizacji: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Cicho ignoruj błędy aktualizacji
            }
        }
    }
}
