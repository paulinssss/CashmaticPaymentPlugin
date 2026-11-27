namespace Resto.Front.Api.CashmaticPaymentPlugin.Helpers
{
    public enum TransactionOutcome
    {
        Success,
        Cancelled,
        Error,
        Disconnected
    }

    public sealed class TransactionSession
    {
        public decimal Subtotale { get; set; }
        public decimal Acconto { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal Inserted { get; set; }
        public decimal Paid { get; set; }
        public decimal Change => Paid > Subtotale ? Paid - Subtotale : 0m;
        public decimal Dispensed { get; set; }
        public decimal NotDispensed { get; set; }

        public TransactionOutcome Outcome { get; set; } = TransactionOutcome.Cancelled;
        public string ErrorMessage { get; set; } = string.Empty;
    }
}
