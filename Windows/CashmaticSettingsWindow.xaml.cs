using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Resto.Front.Api.CashmaticPaymentPlugin.Api;
using Resto.Front.Api.CashmaticPaymentPlugin.Api.Models;
using Resto.Front.Api.CashmaticPaymentPlugin.Configuration;
using Resto.Front.Api.CashmaticPaymentPlugin.Helpers;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Windows
{
    public partial class CashmaticSettingsWindow : Window
    {
        private readonly CashmaticApiClient _apiClient;
        private readonly bool _openOnLevelsTab;
        private readonly bool _allowConnectionSettings;
        private List<CurrencyLevel> _cachedLevels = new List<CurrencyLevel>();
        private bool _levelsLoadedOnce;
        private bool _isLoadingLevels;
        private bool _isShiftActive;
        private UIElement _lastFocusedInput;
        private readonly List<Button> _letterButtons = new List<Button>();

        public CashmaticSettingsWindow(
            CashmaticApiClient apiClient,
            bool openOnLevelsTab = false,
            bool allowConnectionSettings = true)
        {
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            _openOnLevelsTab = openOnLevelsTab;
            _allowConnectionSettings = allowConnectionSettings;
            InitializeComponent();
            ApplyLocalization();
            BuildTouchKeyboard();
            WireInputFocusTracking();

            if (!_allowConnectionSettings)
            {
                TabConnection.Visibility = Visibility.Collapsed;
                BtnKeyboard.Visibility = Visibility.Collapsed;
                Title = Strings.LevelsWindowTitle;
                LblTitle.Text = Strings.LevelsWindowTitle;
                MainTabs.SelectedItem = TabLevels;
            }
            else if (_openOnLevelsTab)
            {
                MainTabs.SelectedItem = TabLevels;
            }
        }

        private void ApplyLocalization()
        {
            Title = Strings.SettingsWindowTitle;
            LblTitle.Text = Strings.SettingsWindowTitle;

            TabConnection.Header = Strings.TabConnection;
            TabLevels.Header = Strings.TabLevels;

            LblIp.Text = Strings.LabelIpAddress;
            LblPort.Text = Strings.LabelPort;
            LblWait.Text = Strings.LabelWaitingTime;
            LblCurrency.Text = Strings.LabelCurrency;
            LblUser.Text = Strings.LabelUsername;
            LblPass.Text = Strings.LabelPassword;
            LblEndpointTitle.Text = Strings.LabelEndpointPreview;
            BtnKeyboard.Content = Strings.ButtonKeyboard;
            BtnCancel.Content = Strings.ButtonCancel;
            BtnCloseLevels.Content = Strings.ButtonCancel;
            BtnSave.Content = Strings.ButtonSave;

            LblKpiTotal.Text = Strings.KpiTotalCash;
            LblKpiRecyclers.Text = Strings.KpiRecyclers;
            LblKpiCashbox.Text = Strings.KpiCashbox;

            RbFilterAll.Content = Strings.FilterAll;
            RbFilterRecyclers.Content = Strings.FilterRecyclers;
            RbFilterCashbox.Content = Strings.FilterCashbox;

            BtnRefreshLevels.Content = Strings.ButtonRefresh;
            BtnPrintLevels.Content = Strings.ButtonPrintLevels;

            ColDenomination.Header = Strings.ColDenomination;
            ColType.Header = Strings.ColType;
            ColRouting.Header = Strings.ColRouting;
            ColLevel.Header = Strings.ColLevel;
            ColFloat.Header = Strings.ColFloat;
            ColMax.Header = Strings.ColMax;
            ColFill.Header = Strings.ColFill;
            ColTotal.Header = Strings.ColTotal;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var cfg = CashmaticConfig.Load();
            TxtIpAddress.Text = cfg.IpAddress;
            TxtPortNumber.Text = cfg.PortNumber;
            TxtWaitingTime.Text = cfg.WaitingTimeSeconds.ToString();
            TxtCurrency.Text = cfg.Currency;
            TxtUserName.Text = cfg.UserName;
            PwdPassword.Password = cfg.Password;
            UpdateEndpointPreview();
            UpdateConnectionBadge(_apiClient.IsConnected);

            if ((_openOnLevelsTab || !_allowConnectionSettings) && !_levelsLoadedOnce)
            {
                _levelsLoadedOnce = true;
                await LoadLevelsAsync();
            }
        }

        private void BtnKeyboard_Click(object sender, RoutedEventArgs e)
        {
            ToggleTouchKeyboard();
        }

        private void WireInputFocusTracking()
        {
            UIElement[] inputs = { TxtIpAddress, TxtPortNumber, TxtWaitingTime, TxtCurrency, TxtUserName, PwdPassword };
            foreach (var input in inputs)
            {
                input.GotKeyboardFocus += (s, _) => _lastFocusedInput = (UIElement)s;
            }
            _lastFocusedInput = TxtIpAddress;
        }

        private void ToggleTouchKeyboard()
        {
            var opening = KeyboardPanel.Visibility != Visibility.Visible;
            KeyboardPanel.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;

            if (opening)
            {
                if (Height < 820)
                {
                    Height = Math.Min(SystemParameters.WorkArea.Height - 20, 840);
                }

                if (_lastFocusedInput != null)
                {
                    _lastFocusedInput.Focus();
                }
            }
            else
            {
                Height = 620;
            }
        }

        private void BuildTouchKeyboard()
        {
            var keyStyle = (Style)FindResource("KeyButtonStyle");
            var rows = new[]
            {
                new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", ".", ":" },
                new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p" },
                new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", "€" },
                new[] { "SHIFT", "z", "x", "c", "v", "b", "n", "m", "-", "_", "BKSP" },
                new[] { "$", "£", "/", "@", "SPACE", "CLEAR", "HIDE" }
            };

            KeyboardRowsPanel.Children.Clear();
            _letterButtons.Clear();

            foreach (var row in rows)
            {
                var panel = new UniformGrid { Rows = 1 };
                foreach (var key in row)
                {
                    var btn = new Button
                    {
                        Style = keyStyle,
                        Tag = key,
                        Content = GetKeyLabel(key)
                    };

                    if (key.Length == 1 && char.IsLetter(key[0]))
                    {
                        _letterButtons.Add(btn);
                    }
                    else if (key == "BKSP" || key == "CLEAR")
                    {
                        btn.Background = new SolidColorBrush(Color.FromRgb(127, 29, 29));
                    }
                    else if (key == "HIDE")
                    {
                        btn.Background = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                    }

                    btn.Click += TouchKey_Click;
                    panel.Children.Add(btn);
                }
                KeyboardRowsPanel.Children.Add(panel);
            }
        }

        private static string GetKeyLabel(string key)
        {
            switch (key)
            {
                case "SHIFT": return "⇧";
                case "BKSP": return "⌫";
                case "SPACE": return "␣";
                case "CLEAR": return "CLR";
                case "HIDE": return "OK";
                default: return key;
            }
        }

        private void TouchKey_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is string key)) return;

            if (key == "HIDE")
            {
                ToggleTouchKeyboard();
                return;
            }

            if (key == "SHIFT")
            {
                _isShiftActive = !_isShiftActive;
                btn.Background = new SolidColorBrush(_isShiftActive
                    ? Color.FromRgb(37, 99, 235)
                    : Color.FromRgb(30, 41, 59));

                foreach (var letterBtn in _letterButtons)
                {
                    var ch = (string)letterBtn.Tag;
                    letterBtn.Content = _isShiftActive ? ch.ToUpperInvariant() : ch.ToLowerInvariant();
                }
                return;
            }

            var target = System.Windows.Input.Keyboard.FocusedElement as UIElement ?? _lastFocusedInput;
            if (target == null) return;
            target.Focus();

            if (target is TextBox tb)
            {
                ApplyKeyToTextBox(tb, key);
            }
            else if (target is PasswordBox pb)
            {
                ApplyKeyToPasswordBox(pb, key);
            }
        }

        private void ApplyKeyToTextBox(TextBox tb, string key)
        {
            if (key == "CLEAR")
            {
                tb.Text = string.Empty;
                tb.CaretIndex = 0;
                return;
            }

            if (key == "BKSP")
            {
                if (tb.SelectionLength > 0)
                {
                    var start = tb.SelectionStart;
                    tb.Text = tb.Text.Remove(start, tb.SelectionLength);
                    tb.CaretIndex = start;
                }
                else if (tb.CaretIndex > 0)
                {
                    var pos = tb.CaretIndex - 1;
                    tb.Text = tb.Text.Remove(pos, 1);
                    tb.CaretIndex = pos;
                }
                return;
            }

            var textToInsert = key == "SPACE"
                ? " "
                : (_isShiftActive && key.Length == 1 && char.IsLetter(key[0]) ? key.ToUpperInvariant() : key);

            var insertPos = tb.SelectionStart;
            if (tb.SelectionLength > 0)
            {
                tb.Text = tb.Text.Remove(insertPos, tb.SelectionLength);
            }
            tb.Text = tb.Text.Insert(insertPos, textToInsert);
            tb.CaretIndex = insertPos + textToInsert.Length;
        }

        private void ApplyKeyToPasswordBox(PasswordBox pb, string key)
        {
            if (key == "CLEAR")
            {
                pb.Password = string.Empty;
                return;
            }

            if (key == "BKSP")
            {
                if (!string.IsNullOrEmpty(pb.Password))
                {
                    pb.Password = pb.Password.Substring(0, pb.Password.Length - 1);
                }
                return;
            }

            var textToInsert = key == "SPACE"
                ? " "
                : (_isShiftActive && key.Length == 1 && char.IsLetter(key[0]) ? key.ToUpperInvariant() : key);

            pb.Password += textToInsert;
        }

        private void EndpointField_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateEndpointPreview();
        }

        private void UpdateEndpointPreview()
        {
            var ip = TxtIpAddress?.Text?.Trim();
            var port = TxtPortNumber?.Text?.Trim();
            TxtEndpointPreview.Text = $"https://{(string.IsNullOrEmpty(ip) ? CashmaticConfig.DefaultIpAddress : ip)}:{(string.IsNullOrEmpty(port) ? CashmaticConfig.DefaultPortNumber : port)}/api";
        }

        private void UpdateConnectionBadge(bool connected)
        {
            StatusDot.Background = new SolidColorBrush(connected ? Color.FromRgb(34, 197, 94) : Color.FromRgb(239, 68, 68));
            LblStatus.Text = connected ? Strings.Connected : Strings.Disconnected;
        }

        private async void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.Source != MainTabs) return;
            if (ReferenceEquals(MainTabs.SelectedItem, TabLevels) && !_levelsLoadedOnce)
            {
                _levelsLoadedOnce = true;
                await LoadLevelsAsync();
            }
        }

        private async void BtnRefreshLevels_Click(object sender, RoutedEventArgs e)
        {
            await LoadLevelsAsync();
        }

        private async Task LoadLevelsAsync()
        {
            if (_isLoadingLevels) return;
            _isLoadingLevels = true;
            BtnRefreshLevels.IsEnabled = false;
            BtnPrintLevels.IsEnabled = false;
            ShowLevelsOverlay(Strings.LevelsLoading);

            try
            {
                var (response, levels) = await Task.Run(() =>
                {
                    if (!_apiClient.IsConnected)
                    {
                        _apiClient.Connect();
                    }
                    return _apiClient.GetAllLevels();
                });

                UpdateConnectionBadge(_apiClient.IsConnected);

                if (!_apiClient.IsConnected || !response.IsSuccess)
                {
                    _cachedLevels = new List<CurrencyLevel>();
                    ApplyLevelsFilter();
                    var err = string.IsNullOrWhiteSpace(response.Message) ? Strings.DeviceOffline : response.Message;
                    ShowLevelsOverlay(err);
                    TxtLevelsFooter.Text = Strings.DeviceOffline;
                    return;
                }

                _cachedLevels = levels ?? new List<CurrencyLevel>();
                ApplyLevelsFilter();
                UpdateLevelsKpis();

                if (_cachedLevels.Count == 0)
                {
                    ShowLevelsOverlay(Strings.LevelsEmpty);
                }
                else
                {
                    HideLevelsOverlay();
                }

                TxtLevelsFooter.Text = string.Format(Strings.LevelsLastUpdateFormat, DateTime.Now.ToString("HH:mm:ss"));
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Cashmatic LoadLevelsAsync error: {ex}");
                ShowLevelsOverlay(ex.Message);
            }
            finally
            {
                _isLoadingLevels = false;
                BtnRefreshLevels.IsEnabled = true;
                BtnPrintLevels.IsEnabled = _cachedLevels.Count > 0;
            }
        }

        private void Filter_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            ApplyLevelsFilter();
        }

        private void ApplyLevelsFilter()
        {
            IEnumerable<CurrencyLevel> query = _cachedLevels;

            if (RbFilterRecyclers?.IsChecked == true)
            {
                query = query.Where(l => string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase));
            }
            else if (RbFilterCashbox?.IsChecked == true)
            {
                query = query.Where(l => !string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase));
            }

            var config = _apiClient.Config;
            var rows = query
                .OrderBy(l => string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(l => string.Equals(l.Type, "coin", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(l => l.Value)
                .Select(l => CurrencyLevelRow.FromModel(l, config))
                .ToList();

            GridLevels.ItemsSource = rows;
        }

        private void UpdateLevelsKpis()
        {
            var recyclerTotal = _cachedLevels
                .Where(l => string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase))
                .Sum(l => (l.Value * l.Level) / 100m);

            var cashboxTotal = _cachedLevels
                .Where(l => !string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase))
                .Sum(l => (l.Value * l.Level) / 100m);

            var total = recyclerTotal + cashboxTotal;

            TxtKpiTotal.Text = FormatCurrency(total);
            TxtKpiRecyclers.Text = FormatCurrency(recyclerTotal);
            TxtKpiCashbox.Text = FormatCurrency(cashboxTotal);
        }

        private void BtnPrintLevels_Click(object sender, RoutedEventArgs e)
        {
            if (_cachedLevels.Count == 0) return;

            if (PrintHelper.PrintLevels(_cachedLevels))
            {
                TxtLevelsFooter.Text = Strings.LevelsPrinted;
            }
        }

        private void ShowLevelsOverlay(string text)
        {
            TxtLevelsStatusOverlay.Text = text;
            TxtLevelsStatusOverlay.Visibility = Visibility.Visible;
        }

        private void HideLevelsOverlay()
        {
            TxtLevelsStatusOverlay.Visibility = Visibility.Collapsed;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var waitSeconds = int.TryParse(TxtWaitingTime.Text?.Trim(), out var parsed) && parsed >= 0 && parsed <= 60
                    ? parsed
                    : CashmaticConfig.DefaultWaitingTimeSeconds;

                var newConfig = new CashmaticConfig
                {
                    IpAddress = string.IsNullOrWhiteSpace(TxtIpAddress.Text) ? CashmaticConfig.DefaultIpAddress : TxtIpAddress.Text.Trim(),
                    PortNumber = string.IsNullOrWhiteSpace(TxtPortNumber.Text) ? CashmaticConfig.DefaultPortNumber : TxtPortNumber.Text.Trim(),
                    UserName = string.IsNullOrWhiteSpace(TxtUserName.Text) ? CashmaticConfig.DefaultUserName : TxtUserName.Text.Trim(),
                    Password = PwdPassword.Password?.Trim() ?? CashmaticConfig.DefaultPassword,
                    WaitingTimeSeconds = waitSeconds,
                    Currency = string.IsNullOrWhiteSpace(TxtCurrency.Text) ? CashmaticConfig.DefaultCurrency : TxtCurrency.Text.Trim()
                };

                newConfig.Save();
                _apiClient.ReloadConfig(newConfig);
                var connected = _apiClient.Connect();
                UpdateConnectionBadge(connected);
                Close();
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Cashmatic settings save error: {ex}");
                MessageBox.Show(this, ex.Message, Strings.ErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private string FormatCurrency(decimal value) =>
            _apiClient.Config.FormatAmount(value);

        private sealed class CurrencyLevelRow
        {
            public string DenominationText { get; private set; }
            public string TypeText { get; private set; }
            public string RoutingText { get; private set; }
            public int Level { get; private set; }
            public int FloatLevel { get; private set; }
            public int MaxLevel { get; private set; }
            public double FillPercent { get; private set; }
            public Brush StatusBrush { get; private set; }
            public string TotalText { get; private set; }

            public static CurrencyLevelRow FromModel(CurrencyLevel model, CashmaticConfig config)
            {
                var isRecycle = string.Equals(model.Routing, "recycle", StringComparison.OrdinalIgnoreCase);
                var isCoin = string.Equals(model.Type, "coin", StringComparison.OrdinalIgnoreCase);
                var denomValue = model.Value / 100m;
                var totalValue = (model.Value * model.Level) / 100m;

                var fillPct = model.MaxLevel > 0
                    ? Math.Min(100.0, (model.Level / (double)model.MaxLevel) * 100.0)
                    : (model.Level > 0 ? 100.0 : 0.0);

                Brush brush;
                if (isRecycle && model.FloatLevel > 0 && model.Level < model.FloatLevel)
                {
                    brush = new SolidColorBrush(Color.FromRgb(239, 68, 68)); // red: below float level
                }
                else if (model.MaxLevel > 0 && fillPct >= 90.0)
                {
                    brush = new SolidColorBrush(Color.FromRgb(245, 158, 11)); // amber: near max capacity
                }
                else
                {
                    brush = new SolidColorBrush(Color.FromRgb(34, 197, 94)); // green: healthy
                }

                return new CurrencyLevelRow
                {
                    DenominationText = config.FormatAmount(denomValue),
                    TypeText = isCoin ? Strings.TypeCoin : Strings.TypeNote,
                    RoutingText = isRecycle ? Strings.RoutingRecycle : Strings.RoutingCashbox,
                    Level = model.Level,
                    FloatLevel = model.FloatLevel,
                    MaxLevel = model.MaxLevel,
                    FillPercent = fillPct,
                    StatusBrush = brush,
                    TotalText = config.FormatAmount(totalValue)
                };
            }
        }
    }
}
