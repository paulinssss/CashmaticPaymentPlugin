using System.Globalization;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Localization
{
    internal static class Strings
    {
        private static bool IsItalian
        {
            get
            {
                var ui = CultureInfo.CurrentUICulture;
                var current = CultureInfo.CurrentCulture;
                return (ui != null && ui.TwoLetterISOLanguageName.Equals("it", System.StringComparison.OrdinalIgnoreCase))
                    || (current != null && current.TwoLetterISOLanguageName.Equals("it", System.StringComparison.OrdinalIgnoreCase));
            }
        }

        private static string T(string it, string en) => IsItalian ? it : en;

        // Menu buttons
        public static string MenuActivate => T("Cashmatic - Attiva plugin", "Cashmatic - Activate plugin");
        public static string MenuDeactivate => T("Cashmatic - Disattiva plugin", "Cashmatic - Deactivate plugin");
        public static string MenuSettings => T("Cashmatic - Impostazioni", "Cashmatic - Settings");
        public static string MenuCheckConnection => T("Cashmatic - Verifica connessione", "Cashmatic - Check connection");
        public static string MenuReboot => T("Cashmatic - Riavvia dispositivo", "Cashmatic - Reboot device");
        public static string MenuPoweroff => T("Cashmatic - Spegni dispositivo", "Cashmatic - Power off device");

        // Status & popups
        public static string ErrorTitle => T("Errore", "Error");
        public static string AttentionTitle => T("Attenzione", "Attention");
        public static string ConnectionSuccess => T("Connessione verificata con successo.", "Connection check succeeded.");
        public static string ConnectionFailed => T("Connessione a Cashmatic non riuscita.", "Connection to Cashmatic failed.");
        public static string DeviceOffline => T("Cashmatic non è raggiungibile o è spento.", "Cashmatic is offline or unreachable.");
        public static string CheckConnectionSettings => T("Verifica le impostazioni di connessione e che il dispositivo sia acceso.", "Check connection settings and ensure Cashmatic is powered on.");
        public static string DeviceError => T("Errore dispositivo Cashmatic", "Cashmatic device error");

        public static string RebootWaiting => T("Riavvio del dispositivo Cashmatic in corso...", "Rebooting Cashmatic device...");
        public static string Rebooted => T("Il dispositivo Cashmatic è stato riavviato.", "Cashmatic device has been rebooted.");
        public static string PoweroffWaiting => T("Spegnimento del dispositivo Cashmatic in corso...", "Powering off Cashmatic device...");
        public static string PoweredOff => T("Il dispositivo Cashmatic è stato spento.", "Cashmatic device has been powered off.");

        // Payments / PayIn / PayOut
        public static string PaymentExecutedTitle => T("Pagamento eseguito", "Payment completed");
        public static string PaymentCanceledTitle => T("Pagamento annullato", "Payment cancelled");
        public static string DepositCanceledTitle => T("Versamento annullato", "Deposit cancelled");
        public static string WithdrawExecutedTitle => T("Prelievo eseguito", "Withdrawal completed");

        public static string PaymentOf => T("Operazione di", "Operation of");
        public static string ExecutedSuffix => T("eseguita.", "completed.");
        public static string CancelledSuffix => T("annullata.", "cancelled.");
        public static string PaymentHasBeenCanceled => T("L'operazione è stata annullata.", "The operation has been cancelled.");

        public static string AmountPaid => T("Importo inserito:", "Amount paid:");
        public static string AmountBeforeCancel => T("Importo inserito prima dell'annullamento:", "Amount inserted before cancel:");
        public static string AmountDispensed => T("Importo erogato:", "Amount dispensed:");
        public static string AmountNotDispensed => T("Importo non erogato:", "Amount not dispensed:");

        public static string CashDrawerExceedsAmount => T("L'importo richiesto supera la disponibilità nei riciclatori Cashmatic.", "The requested amount exceeds the cash available in Cashmatic recyclers.");
        public static string CashDrawerExceedsAmountAvailFormat => T(
            "L'importo richiesto supera la disponibilità in cassa. Importo disponibile: {0}. Premi OK per prelevare {0} oppure Annulla per interrompere.",
            "The requested amount exceeds available cash. Available amount: {0}. Press OK to withdraw {0}, or Cancel to abort.");

        public static string PrintError => T("Impossibile stampare la ricevuta Cashmatic.", "Failed to print Cashmatic receipt.");

        // Receipt labels
        public static string ReceiptHeaderSuccess => T("CASHMATIC - OPERAZIONE ESEGUITA", "CASHMATIC - OPERATION COMPLETED");
        public static string ReceiptHeaderCancelled => T("CASHMATIC - OPERAZIONE ANNULLATA", "CASHMATIC - OPERATION CANCELLED");
        public static string ReceiptDateTime => T("Data/Ora:", "Date/Time:");
        public static string ReceiptTotal => T("Totale:", "Total:");
        public static string ReceiptPaid => T("Inserito:", "Inserted:");
        public static string ReceiptChange => T("Resto:", "Change:");
        public static string ReceiptDispensed => T("Erogato:", "Dispensed:");
        public static string ReceiptNotDispensed => T("Non erogato:", "Not dispensed:");

        // WPF UI strings
        public static string Connected => T("Connesso", "Connected");
        public static string Disconnected => T("Disconnesso", "Disconnected");
        public static string PaymentWindowTitle => T("Cashmatic - Pagamento Contanti", "Cashmatic - Cash Payment");
        public static string DepositWindowTitle => T("Cashmatic - Versamento (Pay-In)", "Cashmatic - Cash Deposit (Pay-In)");
        public static string SettingsWindowTitle => T("Cashmatic - Impostazioni", "Cashmatic - Settings");

        public static string LabelTotalAmount => T("Importo totale", "Total amount");
        public static string LabelRemaining => T("Da saldare", "Remaining");
        public static string LabelInserted => T("Inserito", "Inserted");
        public static string LabelDispensed => T("Erogato", "Dispensed");
        public static string LabelNotDispensed => T("Non erogato", "Not dispensed");
        public static string LabelActivityLog => T("Stato operazione", "Operation log");
        public static string ButtonCancel => T("Annulla", "Cancel");
        public static string ButtonStopDeposit => T("Termina versamento", "Finish deposit");
        public static string ButtonSave => T("Salva e connetti", "Save & Connect");
        public static string ButtonSettings => T("Impostazioni", "Settings");

        public static string LabelIpAddress => T("Indirizzo IP", "IP Address");
        public static string LabelPort => T("Porta", "Port");
        public static string LabelUsername => T("Utente", "Username");
        public static string LabelPassword => T("Password", "Password");
        public static string LabelWaitingTime => T("Attesa apertura (sec)", "Startup wait (sec)");
        public static string LabelCurrency => T("Valuta", "Currency");
        public static string LabelEndpointPreview => T("Endpoint API", "API Endpoint");
        public static string ButtonKeyboard => T("Tastiera", "Keyboard");

        // Levels tab & print
        public static string TabConnection => T("Connessione", "Connection");
        public static string TabLevels => T("Livelli Cassa", "Cash Levels");
        public static string ButtonRefresh => T("Aggiorna", "Refresh");
        public static string ButtonPrintLevels => T("Stampa livelli", "Print levels");
        public static string FilterAll => T("Tutti", "All");
        public static string FilterRecyclers => T("Riciclatori", "Recyclers");
        public static string FilterCashbox => T("Cashbox", "Cashbox");

        public static string KpiTotalCash => T("Totale in cassa", "Total cash");
        public static string KpiRecyclers => T("Riciclatori (Resto)", "Recyclers (Change)");
        public static string KpiCashbox => T("Cashbox", "Cashbox");

        public static string ColType => T("Tipo", "Type");
        public static string ColDenomination => T("Taglio", "Denomination");
        public static string ColRouting => T("Posizione", "Routing");
        public static string ColLevel => T("Pezzi", "Qty");
        public static string ColFloat => T("Fondo", "Float");
        public static string ColMax => T("Max", "Max");
        public static string ColFill => T("Livello", "Fill");
        public static string ColTotal => T("Totale", "Total");

        public static string TypeCoin => T("Moneta", "Coin");
        public static string TypeNote => T("Banconota", "Note");
        public static string RoutingRecycle => T("Riciclatore", "Recycler");
        public static string RoutingCashbox => T("Cashbox", "Cashbox");

        public static string LevelsLoading => T("Caricamento livelli da Cashmatic...", "Loading levels from Cashmatic...");
        public static string LevelsEmpty => T("Nessun taglio restituito dal dispositivo.", "No denominations returned by device.");
        public static string LevelsLastUpdateFormat => T("Ultimo aggiornamento: {0}", "Last updated: {0}");
        public static string ReceiptHeaderLevels => T("CASHMATIC - LIVELLI CASSA", "CASHMATIC - CASH LEVELS");
        public static string LevelsPrinted => T("Report livelli inviato alla stampante.", "Levels report sent to printer.");

        // Withdrawal polling
        public static string WithdrawalStarting => T("Avvio prelievo su Cashmatic...", "Starting withdrawal on Cashmatic...");
        public static string WithdrawalInProgressFormat => T("Prelievo Cashmatic in corso... Erogato: {0} / {1}", "Cashmatic withdrawal in progress... Dispensed: {0} / {1}");
        public static string WithdrawalTimeout => T("Timeout durante l'erogazione del prelievo su Cashmatic.", "Timeout while waiting for Cashmatic withdrawal.");
        public static string WithdrawalNothingDispensed => T("Cashmatic non è riuscito a erogare l'importo richiesto.", "Cashmatic could not dispense the requested amount.");
        public static string RefundPartialTitle => T("Rimborso erogato parzialmente", "Refund partially dispensed");

        public static string LogStartingPayment => T("Avvio pagamento su Cashmatic...", "Starting payment on Cashmatic...");
        public static string LogStartingDeposit => T("Avvio versamento su Cashmatic...", "Starting deposit on Cashmatic...");
        public static string LogCancelling => T("Annullamento operazione in corso...", "Cancelling operation...");
        public static string LogRefundingInserted => T("Restituzione denaro inserito in corso...", "Returning inserted cash...");
        public static string LogFinishingDeposit => T("Chiusura versamento in corso...", "Finishing deposit...");
        public static string LogCancelled => T("Operazione annullata.", "Operation cancelled.");
        public static string LogCompleted => T("Operazione completata.", "Operation completed.");
        public static string LogChangeFull => T("Resto erogato completamente.", "Change dispensed completely.");
        public static string LogChangePartial => T("Resto erogato parzialmente. Differenza:", "Change partially dispensed. Difference:");
        public static string LogChangeNone => T("Resto non erogato. Da consegnare:", "Change not dispensed. Due:");
    }
}
