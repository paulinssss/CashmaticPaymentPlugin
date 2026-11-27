using System;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Resto.Front.Api.CashmaticPaymentPlugin.Api;
using Resto.Front.Api.CashmaticPaymentPlugin.Api.Models;
using Resto.Front.Api.CashmaticPaymentPlugin.Helpers;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Windows
{
    public partial class CashmaticPaymentWindow : Window
    {
        private readonly CashmaticApiClient _apiClient;
        private readonly TransactionSession _session;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private bool _isCancelling;
        private bool _isCompleted;

        public CashmaticPaymentWindow(CashmaticApiClient apiClient, TransactionSession session)
        {
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            _session = session ?? throw new ArgumentNullException(nameof(session));

            InitializeComponent();
            ApplyLocalization();
            UpdateAmountsUi();
        }

        private void ApplyLocalization()
        {
            Title = Strings.PaymentWindowTitle;
            LblHeaderTitle.Text = Strings.PaymentWindowTitle;
            LblEndpoint.Text = _apiClient.Config.ApiUrl;
            BtnSettings.Content = Strings.ButtonSettings;
            LblTotal.Text = Strings.LabelTotalAmount;
            LblInserted.Text = Strings.LabelInserted;
            LblRemaining.Text = Strings.LabelRemaining;
            LblDispensed.Text = Strings.LabelDispensed;
            LblNotDispensed.Text = Strings.LabelNotDispensed;
            LblLog.Text = Strings.LabelActivityLog;
            BtnCancel.Content = Strings.ButtonCancel;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await RunPaymentWorkflowAsync();
        }

        private async Task RunPaymentWorkflowAsync()
        {
            try
            {
                var connected = await Task.Run(() => _apiClient.IsConnected || _apiClient.Connect());
                UpdateConnectionBadge(connected);
                if (!connected)
                {
                    _session.Outcome = TransactionOutcome.Disconnected;
                    _isCompleted = true;
                    Close();
                    return;
                }

                AppendLog(Strings.LogStartingPayment);
                var amountCents = (int)Math.Round(_session.Subtotale * 100m, MidpointRounding.AwayFromZero);
                var startResponse = await Task.Run(() => _apiClient.StartPayment(amountCents));
                if (!startResponse.IsSuccess)
                {
                    _session.Outcome = _apiClient.IsConnected ? TransactionOutcome.Error : TransactionOutcome.Disconnected;
                    _session.ErrorMessage = startResponse.Message;
                    AppendLog($"{Strings.DeviceError}: {startResponse.Message}");
                    _isCompleted = true;
                    Close();
                    return;
                }

                var waitSeconds = _apiClient.Config.WaitingTimeSeconds;
                if (waitSeconds > 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(waitSeconds), _cts.Token);
                }

                while (!_cts.Token.IsCancellationRequested)
                {
                    var (response, state) = await Task.Run(() => _apiClient.GetActiveTransaction());
                    if (!_apiClient.IsConnected)
                    {
                        UpdateConnectionBadge(false);
                        _session.Outcome = TransactionOutcome.Disconnected;
                        _isCompleted = true;
                        Close();
                        return;
                    }

                    if (!response.IsSuccess)
                    {
                        _session.Outcome = TransactionOutcome.Error;
                        _session.ErrorMessage = response.Message;
                        AppendLog($"{Strings.DeviceError}: {response.Message}");
                        _isCompleted = true;
                        Close();
                        return;
                    }

                    if (state != null)
                    {
                        ApplyTransactionState(state);
                        if (state.IsIdle)
                        {
                            break;
                        }
                    }

                    await Task.Delay(1000, _cts.Token);
                }

                if (!_isCancelling)
                {
                    await FinalizeFromLastTransactionAsync();
                }
            }
            catch (OperationCanceledException)
            {
                // Handled by cancel flow
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"CashmaticPaymentWindow error: {ex}");
                _session.Outcome = TransactionOutcome.Error;
                _session.ErrorMessage = ex.Message;
                _isCompleted = true;
                Close();
            }
        }

        private async Task FinalizeFromLastTransactionAsync()
        {
            var (_, lastTx) = await Task.Run(() => _apiClient.GetLastTransaction());
            if (lastTx != null)
            {
                _session.Inserted = lastTx.Inserted;
                _session.Paid = lastTx.Inserted;
                _session.Dispensed = lastTx.Dispensed;
                _session.NotDispensed = lastTx.NotDispensed;
                UpdateAmountsUi();

                var expectedChange = lastTx.Inserted - lastTx.Requested;
                if (expectedChange == lastTx.Dispensed)
                {
                    AppendLog(Strings.LogChangeFull);
                }
                else if (expectedChange > lastTx.Dispensed && lastTx.Dispensed > 0m)
                {
                    AppendLog($"{Strings.LogChangePartial} {FormatCurrency(lastTx.NotDispensed)}");
                }
                else if (lastTx.NotDispensed > 0m)
                {
                    AppendLog($"{Strings.LogChangeNone} {FormatCurrency(lastTx.NotDispensed)}");
                }
            }

            AppendLog(Strings.LogCompleted);
            _session.Outcome = TransactionOutcome.Success;
            _isCompleted = true;
            Close();
        }

        private void ApplyTransactionState(TransactionState state)
        {
            _session.Inserted = state.Inserted;
            _session.Dispensed = state.Dispensed;
            _session.NotDispensed = state.NotDispensed;
            UpdateAmountsUi();

            var canCancel = !_isCancelling
                            && state.Inserted < _session.TotalAmount
                            && !(state.Inserted == 0m && state.Requested == 0m);
            BtnCancel.IsEnabled = canCancel;
        }

        private void UpdateAmountsUi()
        {
            var remaining = Math.Max(0m, _session.TotalAmount - _session.Inserted);

            TxtTotalAmount.Text = FormatCurrency(_session.TotalAmount);
            TxtInserted.Text = FormatCurrency(_session.Inserted);
            TxtRemaining.Text = FormatCurrency(remaining);
            TxtDispensed.Text = FormatCurrency(_session.Dispensed);
            TxtNotDispensed.Text = FormatCurrency(_session.NotDispensed);

            if (_session.TotalAmount > 0m)
            {
                var pct = (double)Math.Min(100m, (_session.Inserted / _session.TotalAmount) * 100m);
                PaymentProgress.Value = Math.Max(0, pct);
            }
        }

        private void UpdateConnectionBadge(bool connected)
        {
            StatusDot.Background = new SolidColorBrush(connected ? Color.FromRgb(34, 197, 94) : Color.FromRgb(239, 68, 68));
            LblStatus.Text = connected ? Strings.Connected : Strings.Disconnected;
        }

        private void AppendLog(string message)
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
            TxtLog.AppendText(line);
            TxtLog.ScrollToEnd();
        }

        private async void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            await CancelPaymentAsync();
        }

        private async Task CancelPaymentAsync()
        {
            if (_isCancelling || _isCompleted) return;
            _isCancelling = true;
            BtnCancel.IsEnabled = false;
            _cts.Cancel();

            AppendLog(Strings.LogCancelling);
            try
            {
                await Task.Run(() => _apiClient.CancelPayment());

                AppendLog(Strings.LogRefundingInserted);
                await WaitUntilDeviceIdleAsync();

                var (_, lastTx) = await Task.Run(() => _apiClient.GetLastTransaction());
                if (lastTx != null)
                {
                    _session.Inserted = lastTx.Inserted;
                    _session.Dispensed = lastTx.Dispensed;
                    _session.NotDispensed = lastTx.NotDispensed;
                    UpdateAmountsUi();
                }
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Cashmatic CancelPayment error: {ex.Message}");
            }

            AppendLog(Strings.LogCancelled);
            _session.Outcome = TransactionOutcome.Cancelled;
            _isCompleted = true;
            Close();
        }

        private async Task WaitUntilDeviceIdleAsync()
        {
            await Task.Delay(500);
            var deadline = DateTime.UtcNow.AddMinutes(2);

            while (DateTime.UtcNow < deadline)
            {
                var (response, state) = await Task.Run(() => _apiClient.GetActiveTransaction());
                if (!_apiClient.IsConnected || !response.IsSuccess || state == null || state.IsIdle)
                {
                    break;
                }

                _session.Inserted = state.Inserted;
                _session.Dispensed = state.Dispensed;
                _session.NotDispensed = state.NotDispensed;
                UpdateAmountsUi();

                await Task.Delay(600);
            }
        }

        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            var settingsWindow = new CashmaticSettingsWindow(_apiClient) { Owner = this };
            settingsWindow.ShowDialog();
            LblEndpoint.Text = _apiClient.Config.ApiUrl;
            UpdateConnectionBadge(_apiClient.IsConnected);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_isCompleted)
            {
                e.Cancel = true;
                _ = CancelPaymentAsync();
                return;
            }

            _cts.Cancel();
            _cts.Dispose();
        }

        private string FormatCurrency(decimal value) =>
            _apiClient.Config.FormatAmount(value);
    }
}
