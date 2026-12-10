using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using Resto.Front.Api.CashmaticPaymentPlugin.Api;
using Resto.Front.Api.CashmaticPaymentPlugin.Api.Models;
using Resto.Front.Api.CashmaticPaymentPlugin.Helpers;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;
using Resto.Front.Api.Data.Device;
using Resto.Front.Api.Data.Device.Results;
using Resto.Front.Api.Data.Device.Tasks;
using Resto.Front.Api.Data.Orders;
using Resto.Front.Api.Data.Organization;
using Resto.Front.Api.Data.Payments;
using Resto.Front.Api.Data.Security;
using Resto.Front.Api.Devices;
using Resto.Front.Api.Exceptions;
using Resto.Front.Api.OperationContexts;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.CashmaticPaymentPlugin
{
    public sealed class CashmaticProcessor : MarshalByRefObject, IChequeTaskProcessor
    {
        private readonly CashmaticPlugin _plugin;
        private readonly CashmaticApiClient _apiClient;
        private readonly ICurrencySettings _currency;
        private readonly ILog _log = PluginContext.Log;

        public bool IsPrimary => true;

        public CashmaticProcessor(CashmaticPlugin plugin, CashmaticApiClient apiClient)
        {
            _plugin = plugin ?? throw new ArgumentNullException(nameof(plugin));
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            _currency = PluginContext.Operations.GetHostRestaurant().Currency;
        }

#if SYRVE_API_V9
        public BeforeDoChequeActionResult BeforeDoChequeAction(
            ChequeTask chequeTask,
            ICashRegisterInfo device,
            CashRegisterChequeExtensions chequeExtensions,
            IViewManager viewManager)
        {
            ExecuteBeforeDoChequeAction(chequeTask, chequeExtensions, viewManager);
            return new BeforeDoChequeActionResult();
        }
#else
        public BeforeDoCheckActionResult BeforeDoCheckAction(
            ChequeTask chequeTask,
            ICashRegisterInfo device,
            CashRegisterChequeExtensions chequeExtensions,
            IViewManager viewManager)
        {
            ExecuteBeforeDoChequeAction(chequeTask, chequeExtensions, viewManager);
            return new BeforeDoCheckActionResult();
        }
#endif

        private void ExecuteBeforeDoChequeAction(
            ChequeTask chequeTask,
            CashRegisterChequeExtensions chequeExtensions,
            IViewManager viewManager)
        {
            if (!_plugin.IsActive)
            {
                _log.Info("Cashmatic inactive: skipping BeforeDoCheckAction.");
                return;
            }

            try
            {
                _log.Info($"Cashmatic BeforeDoCheckAction: OrderId={chequeTask.OrderId}, OrderNumber={chequeTask.OrderNumber}, IsRefund={chequeTask.IsRefund}");
                var sumToProcess = GetSumToProcess(chequeTask, chequeExtensions);
                if (sumToProcess == 0m)
                {
                    _log.Info("Cashmatic BeforeDoCheckAction: cash sum is 0, skipping.");
                    return;
                }

                if (chequeTask.IsRefund ? (sumToProcess < 0m) : (sumToProcess > 0m))
                {
                    ProcessPayment(Math.Abs(sumToProcess), viewManager);
                }
                else
                {
                    ProcessReturnSum(Math.Abs(sumToProcess), viewManager);
                }
            }
            catch (PaymentActionFailedException)
            {
                throw;
            }
            catch (PaymentActionCancelledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _log.Error($"Cashmatic BeforeDoCheckAction unexpected error: {ex}");
                throw new PaymentActionFailedException(ex.Message, false);
            }
        }

        public void BeforePayIn(
            ICashRegisterInfo device,
            decimal sumToPayIn,
            bool isCloseSession,
            IUser cashier,
            IViewManager viewManager)
        {
            if (!_plugin.IsActive)
            {
                _log.Info("Cashmatic inactive: skipping BeforePayIn.");
                return;
            }

            _log.Info($"Cashmatic BeforePayIn: sum={sumToPayIn:F2}");
            ProcessPayIn(sumToPayIn, viewManager);
        }

        public void BeforePayOut(
            ICashRegisterInfo device,
            decimal availableSum,
            ref decimal sumToPayOut,
            bool isCloseSession,
            IUser cashier,
            IViewManager viewManager)
        {
            if (!_plugin.IsActive)
            {
                _log.Info("Cashmatic inactive: skipping BeforePayOut.");
                return;
            }

            _log.Info($"Cashmatic BeforePayOut: requested={sumToPayOut:F2}, availableSum={availableSum:F2}");

            EnsureConnectedOrFail();

            var (isAvailable, availableCash) = CheckAvailableRecyclerCash(sumToPayOut);
            if (!isAvailable)
            {
                if (availableCash > 0m && ConfirmPartialWithdrawal(viewManager, availableCash))
                {
                    availableSum = availableCash;
                    sumToPayOut = availableCash;
                    _log.Info($"Cashmatic BeforePayOut: operator confirmed partial withdrawal of {sumToPayOut:F2}.");
                }
                else
                {
                    _log.Warn($"Cashmatic BeforePayOut: insufficient cash in recyclers (available={availableCash:F2}).");
                    PrintHelper.PrintCancelled(new TransactionSession
                    {
                        Subtotale = sumToPayOut,
                        TotalAmount = sumToPayOut,
                        NotDispensed = sumToPayOut - availableCash
                    });
                    throw new PaymentActionFailedException(Strings.CashDrawerExceedsAmount, false);
                }
            }

            ProcessPayOut(sumToPayOut, viewManager, ref sumToPayOut);
        }

#if SYRVE_API_V9
        public void AfterDoChequeAction(ChequeTask chequeTask, PostResult result, ICashRegisterInfo device, IOperationService os, IViewManager viewManager) { }
        public BeforeDoChequeActionResult BeforeDoFfd11CorrectionOnPaymentOrderAction(Ffd11CorrectionTask correctionTask, ICashRegisterInfo device, IViewManager viewManager) => new BeforeDoChequeActionResult();
        public void AfterDoFfd11CorrectionOnPaymentOrderAction(Ffd11CorrectionTask correctionTask, PostResult result, ICashRegisterInfo device, IOperationService os, IViewManager viewManager) { }
#else
        public void AfterDoCheckAction(ChequeTask chequeTask, PostResult result, ICashRegisterInfo device, IViewManager viewManager) { }
#endif
        public void AfterPayIn(ICashRegisterInfo device, decimal sum, PostResult result, IViewManager viewManager) { }
        public void AfterPayOut(ICashRegisterInfo device, decimal sum, PostResult result, IViewManager viewManager) { }
        public void BeforeXReport(ICashRegisterInfo device, IUser authUser, IViewManager viewManager) { }
        public void AfterXReport(ICashRegisterInfo device, PostResult result, IViewManager viewManager) { }
        public void BeforeZReport(ICashRegisterInfo device, decimal cashRest, IUser authUser, IViewManager viewManager) { }
        public void AfterZReport(ICashRegisterInfo device, PostResult result, IUser authUser, IViewManager viewManager) { }
        public void BeforeOpenSession(ICashRegisterInfo device, IUser authUser, IViewManager viewManager) { }
        public void AfterOpenSession(ICashRegisterInfo device, PostResult result, IViewManager viewManager) { }

        public static void OnPaymentScreenUpdated((IPaymentScreenUpdatedContext context, IViewManager vm) args)
        {
            // Reserved for future payment-screen extensions
        }

        private decimal GetSumToProcess(ChequeTask chequeTask, CashRegisterChequeExtensions chequeExtensions)
        {
            if (chequeTask.IsRefund)
            {
                var chequeCashPaymentsSum = chequeTask.CashPayments?.Sum(p => p.Sum) ?? 0m;
                var chequeCashSum = chequeTask.CashPayment != 0m ? chequeTask.CashPayment : chequeCashPaymentsSum;

                _log.Info($"Cashmatic Refund: IsProductRefund={chequeTask.IsProductRefund}, ResultSum={chequeTask.ResultSum:F2}, CashPayment={chequeTask.CashPayment:F2}, CashPaymentsSum={chequeCashPaymentsSum:F2}");

                if (chequeCashSum != 0m)
                {
                    return chequeCashSum;
                }

                // For partial product refunds or non-cash refunds, never fall back to the full past order
                if (chequeTask.IsProductRefund || (chequeTask.CardPayments != null && chequeTask.CardPayments.Count > 0))
                {
                    return 0m;
                }

                var orderId = chequeExtensions.PastOrderId ?? chequeTask.OrderId;
                var pastOrder = PluginContext.Operations.GetPastOrder(orderId);
                return pastOrder.Payments
                    .Where(p => p.PaymentType.Kind == PaymentTypeKind.Cash)
                    .Sum(p => p.Sum);
            }

            if (chequeTask.PrepaymentIds.Count > 0)
            {
                return 0m;
            }

            var order = PluginContext.Operations.GetOrderById(chequeTask.OrderId);
            return order.Payments
                .Where(p => p.Type.Kind == PaymentTypeKind.Cash && p.Status == PaymentStatus.Processed)
                .Sum(p => p.Sum);
        }

        private void ProcessPayment(decimal sum, IViewManager viewManager)
        {
            if (!_apiClient.IsConnected && !_apiClient.Connect())
            {
                ShowOfflinePopup(viewManager);
                throw new PaymentActionCancelledException();
            }

            var session = new TransactionSession
            {
                Subtotale = sum,
                Acconto = 0m,
                TotalAmount = sum
            };

            UiWindowRunner.ShowPaymentDialog(_apiClient, session);
            HandleSessionOutcome(session, viewManager, isDeposit: false);
        }

        private void ProcessPayIn(decimal sumToPayIn, IViewManager viewManager)
        {
            if (!_apiClient.IsConnected && !_apiClient.Connect())
            {
                ShowOfflinePopup(viewManager);
                throw new PaymentActionCancelledException();
            }

            var session = new TransactionSession
            {
                Subtotale = sumToPayIn,
                Acconto = 0m,
                TotalAmount = sumToPayIn
            };

            UiWindowRunner.ShowDepositDialog(_apiClient, session);
            HandleSessionOutcome(session, viewManager, isDeposit: true);
        }

        private void HandleSessionOutcome(TransactionSession session, IViewManager viewManager, bool isDeposit)
        {
            switch (session.Outcome)
            {
                case TransactionOutcome.Success:
                    if (session.NotDispensed != 0m)
                    {
                        var message =
                            $"{Strings.PaymentOf} {session.Subtotale:F2} {Strings.ExecutedSuffix}{Environment.NewLine}" +
                            $"{Strings.AmountPaid} {session.Paid:F2}{Environment.NewLine}" +
                            $"{Strings.AmountDispensed} {session.Dispensed:F2}{Environment.NewLine}" +
                            $"{Strings.AmountNotDispensed} {session.NotDispensed:F2}";

                        viewManager.ShowOkPopup(Strings.PaymentExecutedTitle, message, null);
                        PrintHelper.PrintSuccess(session);
                    }

                    if (!isDeposit)
                    {
                        LowLevelAlertService.CheckAndNotify(_apiClient, viewManager);
                    }
                    return;

                case TransactionOutcome.Disconnected:
                    ShowOfflinePopup(viewManager);
                    throw new PaymentActionCancelledException();

                case TransactionOutcome.Error:
                    throw new PaymentActionFailedException($"{Strings.DeviceError}: {session.ErrorMessage}", false);

                case TransactionOutcome.Cancelled:
                default:
                    var cancelTitle = isDeposit ? Strings.DepositCanceledTitle : Strings.PaymentCanceledTitle;
                    if (session.NotDispensed != 0m)
                    {
                        var message =
                            $"{Strings.PaymentOf} {session.Subtotale:F2} {Strings.CancelledSuffix}{Environment.NewLine}" +
                            $"{Strings.AmountBeforeCancel} {session.Inserted:F2}{Environment.NewLine}" +
                            $"{Strings.AmountDispensed} {session.Dispensed:F2}{Environment.NewLine}" +
                            $"{Strings.AmountNotDispensed} {session.NotDispensed:F2}";

                        viewManager.ShowOkPopup(cancelTitle, message, null);
                        PrintHelper.PrintCancelled(session);
                    }
                    else
                    {
                        viewManager.ShowOkPopup(cancelTitle, Strings.PaymentHasBeenCanceled, null);
                    }
                    throw new PaymentActionCancelledException();
            }
        }

        private void ProcessReturnSum(decimal sumToReturn, IViewManager viewManager)
        {
            EnsureConnectedOrFail();
            viewManager.ChangeProgressBarMessage(Strings.WithdrawalStarting);

            var response = _apiClient.StartWithdrawal(ToCents(sumToReturn));
            if (!response.IsSuccess)
            {
                throw new PaymentActionFailedException(response.Message, false);
            }

            var session = WaitForWithdrawalCompletion(sumToReturn, viewManager);
            _log.Info($"Cashmatic Refund withdrawal completed: Requested={session.Subtotale:F2}, Dispensed={session.Dispensed:F2}, NotDispensed={session.NotDispensed:F2}");

            if (session.Dispensed <= 0m && session.NotDispensed > 0m)
            {
                PrintHelper.PrintCancelled(session);
                throw new PaymentActionFailedException(Strings.WithdrawalNothingDispensed, false);
            }

            if (session.NotDispensed > 0m)
            {
                var summary =
                    $"{Strings.PaymentOf} {session.Subtotale:F2} {Strings.ExecutedSuffix}{Environment.NewLine}" +
                    $"{Strings.AmountDispensed} {session.Dispensed:F2}{Environment.NewLine}" +
                    $"{Strings.AmountNotDispensed} {session.NotDispensed:F2}";

                viewManager.ShowOkPopup(Strings.RefundPartialTitle, summary, null);
                PrintHelper.PrintSuccess(session);
            }

            LowLevelAlertService.CheckAndNotify(_apiClient, viewManager);
        }

        private void ProcessPayOut(decimal requestedSum, IViewManager viewManager, ref decimal sumToPayOut)
        {
            EnsureConnectedOrFail();
            viewManager.ChangeProgressBarMessage(Strings.WithdrawalStarting);

            var response = _apiClient.StartWithdrawal(ToCents(requestedSum));
            if (!response.IsSuccess)
            {
                PrintHelper.PrintCancelled(new TransactionSession
                {
                    Subtotale = sumToPayOut,
                    TotalAmount = sumToPayOut
                });
                throw new PaymentActionFailedException(response.Message, false);
            }

            var session = WaitForWithdrawalCompletion(requestedSum, viewManager);
            _log.Info($"Cashmatic PayOut completed: Requested={session.Subtotale:F2}, Dispensed={session.Dispensed:F2}, NotDispensed={session.NotDispensed:F2}");

            if (session.Dispensed <= 0m && session.NotDispensed > 0m)
            {
                PrintHelper.PrintCancelled(session);
                throw new PaymentActionFailedException(Strings.WithdrawalNothingDispensed, false);
            }

            var summary =
                $"{Strings.PaymentOf} {session.Subtotale:F2} {Strings.ExecutedSuffix}{Environment.NewLine}" +
                $"{Strings.AmountDispensed} {session.Dispensed:F2}{Environment.NewLine}" +
                $"{Strings.AmountNotDispensed} {session.NotDispensed:F2}";

            viewManager.ShowOkPopup(Strings.WithdrawExecutedTitle, summary, null);
            PrintHelper.PrintSuccess(session);

            sumToPayOut = session.Dispensed;

            LowLevelAlertService.CheckAndNotify(_apiClient, viewManager);
        }

        private TransactionSession WaitForWithdrawalCompletion(decimal requestedSum, IViewManager viewManager)
        {
            const int initialDelayMs = 500;
            const int pollIntervalMs = 600;
            var timeout = TimeSpan.FromMinutes(3);

            Thread.Sleep(initialDelayMs);
            var stopwatch = Stopwatch.StartNew();

            while (stopwatch.Elapsed < timeout)
            {
                var (response, state) = _apiClient.GetActiveTransaction();
                if (!_apiClient.IsConnected)
                {
                    throw new PaymentActionFailedException(Strings.DeviceOffline, false);
                }

                if (!response.IsSuccess)
                {
                    throw new PaymentActionFailedException($"{Strings.DeviceError}: {response.Message}", false);
                }

                if (state != null)
                {
                    if (state.IsIdle)
                    {
                        break;
                    }

                    var dispensedText = _apiClient.Config.FormatAmount(state.Dispensed);
                    var requestedText = _apiClient.Config.FormatAmount(requestedSum);
                    viewManager.ChangeProgressBarMessage(
                        string.Format(Strings.WithdrawalInProgressFormat, dispensedText, requestedText));
                }

                Thread.Sleep(pollIntervalMs);
            }

            if (stopwatch.Elapsed >= timeout)
            {
                _log.Error("Cashmatic WaitForWithdrawalCompletion timed out.");
                throw new PaymentActionFailedException(Strings.WithdrawalTimeout, false);
            }

            var (_, lastTx) = _apiClient.GetLastTransaction();
            return new TransactionSession
            {
                Subtotale = lastTx?.Requested ?? requestedSum,
                TotalAmount = lastTx?.Requested ?? requestedSum,
                Dispensed = lastTx?.Dispensed ?? 0m,
                NotDispensed = lastTx?.NotDispensed ?? requestedSum
            };
        }

        private (bool IsAvailable, decimal AvailableCash) CheckAvailableRecyclerCash(decimal sumToPayOut)
        {
            var (response, levels) = _apiClient.GetAllLevels();
            if (!response.IsSuccess)
            {
                throw new PaymentActionFailedException(
                    string.IsNullOrEmpty(response.Message) ? Strings.CheckConnectionSettings : response.Message,
                    false);
            }

            var remainingCents = Math.Round(sumToPayOut * 100m, MidpointRounding.AwayFromZero);
            var availableCents = 0m;

            var recyclers = levels
                .Where(l => l.Level > 0 && string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(l => l.Value)
                .ToList();

            foreach (var denom in recyclers)
            {
                if (denom.Value <= 0m) continue;
                var usableCount = Math.Min(denom.Level, (int)(remainingCents / denom.Value));
                if (usableCount > 0)
                {
                    var taken = usableCount * denom.Value;
                    remainingCents -= taken;
                    availableCents += taken;
                }

                if (remainingCents == 0m)
                {
                    break;
                }
            }

            return (remainingCents == 0m, availableCents / 100m);
        }

        private bool ConfirmPartialWithdrawal(IViewManager viewManager, decimal availableCash)
        {
            var formatted = _apiClient.Config.FormatAmount(availableCash);
            var message = string.Format(Strings.CashDrawerExceedsAmountAvailFormat, formatted);
            return viewManager.ShowOkCancelPopup(Strings.AttentionTitle, message, null, null);
        }

        private void EnsureConnectedOrFail()
        {
            if (!_apiClient.IsConnected && !_apiClient.Connect())
            {
                throw new PaymentActionFailedException(Strings.CheckConnectionSettings, false);
            }
        }

        private static void ShowOfflinePopup(IViewManager viewManager)
        {
            viewManager.ShowOkPopup(
                Strings.ErrorTitle,
                Strings.DeviceOffline + Environment.NewLine + Strings.CheckConnectionSettings,
                null);
        }

        private static int ToCents(decimal amount) =>
            (int)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
    }
}
