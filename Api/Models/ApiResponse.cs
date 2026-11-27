using Newtonsoft.Json.Linq;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Api.Models
{
    public sealed class ApiResponse
    {
        public int Code { get; set; } = -1;
        public string Message { get; set; } = string.Empty;
        public JToken Data { get; set; }
        public JObject Raw { get; set; }

        public bool IsSuccess => Raw != null && Code == 0;

        public static ApiResponse FromJObject(JObject obj)
        {
            if (obj == null)
            {
                return new ApiResponse { Code = -1, Message = "Empty response from Cashmatic." };
            }

            return new ApiResponse
            {
                Code = obj["code"]?.Value<int>() ?? -1,
                Message = obj["message"]?.Value<string>() ?? string.Empty,
                Data = obj["data"],
                Raw = obj
            };
        }

        public static ApiResponse Error(string message, int code = -1) =>
            new ApiResponse { Code = code, Message = message ?? string.Empty };
    }
}
