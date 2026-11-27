using Newtonsoft.Json;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Api.Models
{
    public sealed class CurrencyLevel
    {
        [JsonProperty("value")]
        public decimal Value { get; set; }

        [JsonProperty("currency")]
        public string Currency { get; set; }

        [JsonProperty("level")]
        public int Level { get; set; }

        [JsonProperty("floatLevel")]
        public int FloatLevel { get; set; }

        [JsonProperty("maxLevel")]
        public int MaxLevel { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("routing")]
        public string Routing { get; set; }
    }
}
