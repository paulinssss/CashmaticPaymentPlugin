using System;
using System.Globalization;
using System.Resources;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Localization
{
    internal static class Strings
    {
        private static readonly ResourceManager ResourceManager = new ResourceManager(
            "Resto.Front.Api.CashmaticPaymentPlugin.Localization.Resources",
            typeof(Strings).Assembly);

        private static CultureInfo ResolveCulture()
        {
            var culture = CultureInfo.CurrentUICulture ?? CultureInfo.CurrentCulture;
            if (culture != null && culture.TwoLetterISOLanguageName.Equals("it", StringComparison.OrdinalIgnoreCase))
            {
                return culture.Name.Equals("it-IT", StringComparison.OrdinalIgnoreCase)
                    ? culture
                    : CultureInfo.GetCultureInfo("it-IT");
            }

            return culture ?? CultureInfo.InvariantCulture;
        }

        private static string Get(string key) => ResourceManager.GetString(key, ResolveCulture()) ?? key;

        // Menu buttons
        public static string MenuActivate => Get(nameof(MenuActivate));
        public static string MenuDeactivate => Get(nameof(MenuDeactivate));
        public static string MenuSettings => Get(nameof(MenuSettings));
        public static string MenuCashLevels => Get(nameof(MenuCashLevels));
        public static string MenuCheckConnection => Get(nameof(MenuCheckConnection));
        public static string MenuReboot => Get(nameof(MenuReboot));
        public static string MenuPoweroff => Get(nameof(MenuPoweroff));

        // Status & popups
        public static string ErrorTitle => Get(nameof(ErrorTitle));
        public static string AttentionTitle => Get(nameof(AttentionTitle));
        public static string ConnectionSuccess => Get(nameof(ConnectionSuccess));
        public static string ConnectionFailed => Get(nameof(ConnectionFailed));
        public static string DeviceOffline => Get(nameof(DeviceOffline));
        public static string CheckConnectionSettings => Get(nameof(CheckConnectionSettings));
        public static string DeviceError => Get(nameof(DeviceError));

        public static string RebootWaiting => Get(nameof(RebootWaiting));
        public static string Rebooted => Get(nameof(Rebooted));
        public static string PoweroffWaiting => Get(nameof(PoweroffWaiting));
        public static string PoweredOff => Get(nameof(PoweredOff));

        // Payments / PayIn / PayOut
        public static string PaymentExecutedTitle => Get(nameof(PaymentExecutedTitle));
        public static string PaymentCanceledTitle => Get(nameof(PaymentCanceledTitle));
        public static string DepositCanceledTitle => Get(nameof(DepositCanceledTitle));
        public static string WithdrawExecutedTitle => Get(nameof(WithdrawExecutedTitle));

        public static string PaymentOf => Get(nameof(PaymentOf));
        public static string ExecutedSuffix => Get(nameof(ExecutedSuffix));
        public static string CancelledSuffix => Get(nameof(CancelledSuffix));
        public static string PaymentHasBeenCanceled => Get(nameof(PaymentHasBeenCanceled));

        public static string AmountPaid => Get(nameof(AmountPaid));
        public static string AmountBeforeCancel => Get(nameof(AmountBeforeCancel));
        public static string AmountDispensed => Get(nameof(AmountDispensed));
        public static string AmountNotDispensed => Get(nameof(AmountNotDispensed));

        public static string CashDrawerExceedsAmount => Get(nameof(CashDrawerExceedsAmount));
        public static string CashDrawerExceedsAmountAvailFormat => Get(nameof(CashDrawerExceedsAmountAvailFormat));

        public static string PrintError => Get(nameof(PrintError));

        // Receipt labels
        public static string ReceiptHeaderSuccess => Get(nameof(ReceiptHeaderSuccess));
        public static string ReceiptHeaderCancelled => Get(nameof(ReceiptHeaderCancelled));
        public static string ReceiptDateTime => Get(nameof(ReceiptDateTime));
        public static string ReceiptTotal => Get(nameof(ReceiptTotal));
        public static string ReceiptPaid => Get(nameof(ReceiptPaid));
        public static string ReceiptChange => Get(nameof(ReceiptChange));
        public static string ReceiptDispensed => Get(nameof(ReceiptDispensed));
        public static string ReceiptNotDispensed => Get(nameof(ReceiptNotDispensed));

        // WPF UI strings
        public static string Connected => Get(nameof(Connected));
        public static string Disconnected => Get(nameof(Disconnected));
        public static string PaymentWindowTitle => Get(nameof(PaymentWindowTitle));
        public static string DepositWindowTitle => Get(nameof(DepositWindowTitle));
        public static string SettingsWindowTitle => Get(nameof(SettingsWindowTitle));
        public static string LevelsWindowTitle => Get(nameof(LevelsWindowTitle));

        public static string LabelTotalAmount => Get(nameof(LabelTotalAmount));
        public static string LabelRemaining => Get(nameof(LabelRemaining));
        public static string LabelInserted => Get(nameof(LabelInserted));
        public static string LabelDispensed => Get(nameof(LabelDispensed));
        public static string LabelNotDispensed => Get(nameof(LabelNotDispensed));
        public static string LabelActivityLog => Get(nameof(LabelActivityLog));
        public static string ButtonCancel => Get(nameof(ButtonCancel));
        public static string ButtonStopDeposit => Get(nameof(ButtonStopDeposit));
        public static string ButtonSave => Get(nameof(ButtonSave));
        public static string ButtonSettings => Get(nameof(ButtonSettings));

        public static string LabelIpAddress => Get(nameof(LabelIpAddress));
        public static string LabelPort => Get(nameof(LabelPort));
        public static string LabelUsername => Get(nameof(LabelUsername));
        public static string LabelPassword => Get(nameof(LabelPassword));
        public static string LabelWaitingTime => Get(nameof(LabelWaitingTime));
        public static string LabelCurrency => Get(nameof(LabelCurrency));
        public static string LabelEndpointPreview => Get(nameof(LabelEndpointPreview));
        public static string ButtonKeyboard => Get(nameof(ButtonKeyboard));

        // Levels tab & print
        public static string TabConnection => Get(nameof(TabConnection));
        public static string TabLevels => Get(nameof(TabLevels));
        public static string ButtonRefresh => Get(nameof(ButtonRefresh));
        public static string ButtonPrintLevels => Get(nameof(ButtonPrintLevels));
        public static string FilterAll => Get(nameof(FilterAll));
        public static string FilterRecyclers => Get(nameof(FilterRecyclers));
        public static string FilterCashbox => Get(nameof(FilterCashbox));

        public static string KpiTotalCash => Get(nameof(KpiTotalCash));
        public static string KpiRecyclers => Get(nameof(KpiRecyclers));
        public static string KpiCashbox => Get(nameof(KpiCashbox));

        public static string ColType => Get(nameof(ColType));
        public static string ColDenomination => Get(nameof(ColDenomination));
        public static string ColRouting => Get(nameof(ColRouting));
        public static string ColLevel => Get(nameof(ColLevel));
        public static string ColFloat => Get(nameof(ColFloat));
        public static string ColMax => Get(nameof(ColMax));
        public static string ColFill => Get(nameof(ColFill));
        public static string ColTotal => Get(nameof(ColTotal));

        public static string TypeCoin => Get(nameof(TypeCoin));
        public static string TypeNote => Get(nameof(TypeNote));
        public static string RoutingRecycle => Get(nameof(RoutingRecycle));
        public static string RoutingCashbox => Get(nameof(RoutingCashbox));

        public static string LevelsLoading => Get(nameof(LevelsLoading));
        public static string LevelsEmpty => Get(nameof(LevelsEmpty));
        public static string LevelsLastUpdateFormat => Get(nameof(LevelsLastUpdateFormat));
        public static string ReceiptHeaderLevels => Get(nameof(ReceiptHeaderLevels));
        public static string LevelsPrinted => Get(nameof(LevelsPrinted));

        // Low-level alerts
        public static string ColAlertThreshold => Get(nameof(ColAlertThreshold));
        public static string ChkEnableAlerts => Get(nameof(ChkEnableAlerts));
        public static string ButtonImportFloat => Get(nameof(ButtonImportFloat));
        public static string ButtonSaveThresholds => Get(nameof(ButtonSaveThresholds));
        public static string ThresholdsSaved => Get(nameof(ThresholdsSaved));
        public static string LowLevelAlertTitle => Get(nameof(LowLevelAlertTitle));
        public static string LowLevelAlertHeader => Get(nameof(LowLevelAlertHeader));
        public static string LowLevelAlertItemFormat => Get(nameof(LowLevelAlertItemFormat));

        // Withdrawal polling
        public static string WithdrawalStarting => Get(nameof(WithdrawalStarting));
        public static string WithdrawalInProgressFormat => Get(nameof(WithdrawalInProgressFormat));
        public static string WithdrawalTimeout => Get(nameof(WithdrawalTimeout));
        public static string WithdrawalNothingDispensed => Get(nameof(WithdrawalNothingDispensed));
        public static string RefundPartialTitle => Get(nameof(RefundPartialTitle));

        public static string LogStartingPayment => Get(nameof(LogStartingPayment));
        public static string LogStartingDeposit => Get(nameof(LogStartingDeposit));
        public static string LogCancelling => Get(nameof(LogCancelling));
        public static string LogRefundingInserted => Get(nameof(LogRefundingInserted));
        public static string LogFinishingDeposit => Get(nameof(LogFinishingDeposit));
        public static string LogCancelled => Get(nameof(LogCancelled));
        public static string LogCompleted => Get(nameof(LogCompleted));
        public static string LogChangeFull => Get(nameof(LogChangeFull));
        public static string LogChangePartial => Get(nameof(LogChangePartial));
        public static string LogChangeNone => Get(nameof(LogChangeNone));
    }
}
