using Newtonsoft.Json.Linq;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Api.Models
{
    public sealed class TransactionState
    {
        public string Operation { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal RequestedCents { get; set; }
        public decimal InsertedCents { get; set; }
        public decimal DispensedCents { get; set; }
        public decimal NotDispensedCents { get; set; }

        public decimal Requested => RequestedCents / 100m;
        public decimal Inserted => InsertedCents / 100m;
        public decimal Dispensed => DispensedCents / 100m;
        public decimal NotDispensed => NotDispensedCents / 100m;

        public bool IsIdle => string.Equals(Operation, "idle", System.StringComparison.OrdinalIgnoreCase)
                              || string.IsNullOrEmpty(Operation);

        public bool IsDeposit => string.Equals(Operation, "deposit", System.StringComparison.OrdinalIgnoreCase);

        public static TransactionState FromData(JToken data)
        {
            if (data == null || data.Type != JTokenType.Object)
            {
                return new TransactionState();
            }

            return new TransactionState
            {
                Operation = data["operation"]?.Value<string>() ?? string.Empty,
                Status = data["status"]?.Value<string>() ?? string.Empty,
                RequestedCents = ParseDecimal(data["requested"]),
                InsertedCents = ParseDecimal(data["inserted"]),
                DispensedCents = ParseDecimal(data["dispensed"]),
                NotDispensedCents = ParseDecimal(data["notDispensed"])
            };
        }

        private static decimal ParseDecimal(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                return 0m;
            }

            if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            {
                return token.Value<decimal>();
            }

            return decimal.TryParse(token.ToString(), out var val) ? val : 0m;
        }
    }
}
