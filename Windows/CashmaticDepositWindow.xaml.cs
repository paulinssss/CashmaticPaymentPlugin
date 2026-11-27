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
    public partial class CashmaticDepositWindow : Window
    {
        private readonly CashmaticApiClient _apiClient;
        private readonly TransactionSession _session;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private bool _isStopping;
        private bool _isCompleted;

        public CashmaticDepositWindow(CashmaticApiClient apiClient, TransactionSession session)
        {
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            _session = session ?? throw new ArgumentNullException(nameof(session));

            InitializeComponent();
            ApplyLocalization();
            UpdateAmountsUi();
        }

        private void ApplyLocalization()
        {
            Title = Strings.DepositWindowTitle;
            LblHeaderTitle.Text = Strings.DepositWindowTitle;
            LblEndpoint.Text = _apiClient.Config.ApiUrl;
            BtnSettings.Content = Strings.ButtonSettings;
            LblTotal.Text = Strings.LabelTotalAmount;
            LblInserted.Text = Strings.LabelInserted;
            LblRemaining.Text = Strings.LabelRemaining;
            LblDispensed.Text = Strings.LabelDispensed;
            LblNotDispensed.Text = Strings.LabelNotDispensed;
            LblLog.Text = Strings.LabelActivityLog;
            BtnCancel.Content = Strings.ButtonCancel;
            BtnStop.Content = Strings.ButtonStopDeposit;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await RunDepositWorkflowAsync();
        }

        private async Task RunDepositWorkflowAsync()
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

                AppendLog(Strings.LogStartingDeposit);
                var startResponse = await Task.Run(() => _apiClient.StartDeposit());
                if (!startResponse.IsSuccess)
                {
                    _session.Outcome = _apiClient.IsConnected ? TransactionOutcome.Error : TransactionOutcome.Disconnected;
                    _session.ErrorMessage = startResponse.Message;
                    AppendLog($"{Strings.DeviceError}: {startResponse.Message}");
                    _isCompleted = true;
                    Close();
                    return;
                }

                var targetCents = Math.Round(_session.Subtotale * 100m, MidpointRounding.AwayFromZero);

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

                        var targetReached = state.IsDeposit && targetCents > 0m && state.InsertedCents >= targetCents;
                        if (state.IsIdle || targetReached)
                        {
                            break;
                        }
                    }

                    await Task.Delay(1000, _cts.Token);
                }

                if (!_isStopping)
                {
                    await StopDepositAsync(cancel: false);
                }
            }
            catch (OperationCanceledException)
            {
                // Handled by stop/cancel flow
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"CashmaticDepositWindow error: {ex}");
                _session.Outcome = TransactionOutcome.Error;
                _session.ErrorMessage = ex.Message;
                _isCompleted = true;
                Close();
            }
        }

        private async Task StopDepositAsync(bool cancel)
        {
            if (_isStopping || _isCompleted) return;
            _isStopping = true;
            BtnCancel.IsEnabled = false;
            BtnStop.IsEnabled = false;
            _cts.Cancel();

            AppendLog(cancel ? Strings.LogCancelling : Strings.LogFinishingDeposit);
            try
            {
                await Task.Run(() => _apiClient.StopDeposit());
                await WaitUntilDeviceIdleAsync(updateInserted: true);

                var (_, depositTx) = await Task.Run(() => _apiClient.GetLastTransaction());
                var insertedCents = depositTx != null
                    ? (int)Math.Round(depositTx.InsertedCents, MidpointRounding.AwayFromZero)
                    : (int)Math.Round(_session.Inserted * 100m, MidpointRounding.AwayFromZero);

                if (depositTx != null)
                {
                    _session.Inserted = depositTx.Inserted;
                    _session.Paid = depositTx.Inserted;
                    _session.Dispensed = depositTx.Dispensed;
                    _session.NotDispensed = depositTx.NotDispensed;
                    UpdateAmountsUi();
                }

                if (cancel && insertedCents > 0)
                {
                    AppendLog(Strings.LogRefundingInserted);
                    var withdrawResponse = await Task.Run(() => _apiClient.StartWithdrawal(insertedCents));
                    if (withdrawResponse.IsSuccess)
                    {
                        await WaitUntilDeviceIdleAsync(updateInserted: false);
                        var (_, refundTx) = await Task.Run(() => _apiClient.GetLastTransaction());
                        if (refundTx != null)
                        {
                            _session.Dispensed = refundTx.Dispensed;
                            _session.NotDispensed = refundTx.NotDispensed;
                            UpdateAmountsUi();
                        }
                    }
                    else
                    {
                        PluginContext.Log.Error($"Cashmatic Deposit Cancel refund failed: {withdrawResponse.Message}");
                        AppendLog($"{Strings.DeviceError}: {withdrawResponse.Message}");
                        _session.Dispensed = 0m;
                        _session.NotDispensed = insertedCents / 100m;
                        UpdateAmountsUi();
                    }
                }
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Cashmatic StopDeposit error: {ex.Message}");
            }

            AppendLog(cancel ? Strings.LogCancelled : Strings.LogCompleted);
            _session.Outcome = cancel ? TransactionOutcome.Cancelled : TransactionOutcome.Success;
            _isCompleted = true;
            Close();
        }

        private async Task WaitUntilDeviceIdleAsync(bool updateInserted)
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

                if (updateInserted)
                {
                    _session.Inserted = state.Inserted;
                }
                _session.Dispensed = state.Dispensed;
                _session.NotDispensed = state.NotDispensed;
                UpdateAmountsUi();

                await Task.Delay(600);
            }
        }

        private void ApplyTransactionState(TransactionState state)
        {
            _session.Inserted = state.Inserted;
            _session.Dispensed = state.Dispensed;
            _session.NotDispensed = state.NotDispensed;
            UpdateAmountsUi();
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
                DepositProgress.Value = Math.Max(0, pct);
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

        private async void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            await StopDepositAsync(cancel: false);
        }

        private async void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            await StopDepositAsync(cancel: true);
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
                _ = StopDepositAsync(cancel: true);
                return;
            }

            _cts.Cancel();
            _cts.Dispose();
        }

        private string FormatCurrency(decimal value) =>
            _apiClient.Config.FormatAmount(value);
    }
}
