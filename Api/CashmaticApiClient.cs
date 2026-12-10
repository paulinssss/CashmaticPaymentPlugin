using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Resto.Front.Api.CashmaticPaymentPlugin.Api.Models;
using Resto.Front.Api.CashmaticPaymentPlugin.Configuration;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Api
{
    public sealed class CashmaticApiClient : IDisposable
    {
        private static readonly TimeSpan TokenTimeout = TimeSpan.FromMinutes(14);
        private static readonly TimeSpan HttpTimeout = TimeSpan.FromSeconds(15);

        private readonly object _authLock = new object();
        private readonly HttpClient _httpClient;

        private CashmaticConfig _config;
        private string _bearerToken;
        private DateTime? _tokenIssuedAt;
        private volatile bool _isConnected;
        private bool _disposed;

        public CashmaticConfig Config
        {
            get
            {
                lock (_authLock)
                {
                    return _config;
                }
            }
        }

        public bool IsConnected => _isConnected;

        public CashmaticApiClient(CashmaticConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (req, cert, chain, errors) => true
            };

            _httpClient = new HttpClient(handler)
            {
                Timeout = HttpTimeout
            };
        }

        public void ReloadConfig(CashmaticConfig newConfig)
        {
            if (newConfig == null) throw new ArgumentNullException(nameof(newConfig));

            lock (_authLock)
            {
                _config = newConfig;
                _bearerToken = null;
                _tokenIssuedAt = null;
                _isConnected = false;
            }
        }

        public void UpdateAlertSettings(bool enabled, Dictionary<int, int> thresholds)
        {
            lock (_authLock)
            {
                _config.LowLevelAlertsEnabled = enabled;
                _config.LowLevelThresholds = thresholds != null
                    ? new Dictionary<int, int>(thresholds)
                    : new Dictionary<int, int>();
            }
        }

        public bool Connect()
        {
            lock (_authLock)
            {
                try
                {
                    PluginContext.Log.Info($"Cashmatic: logging in to {_config.ApiUrl} as '{_config.UserName}'...");
                    var payload = new JObject
                    {
                        ["username"] = _config.UserName,
                        ["password"] = _config.Password
                    };

                    var response = PostInternal("/user/Login", payload.ToString(Formatting.None), requireAuth: false);
                    if (response.IsSuccess && response.Data?["token"] != null)
                    {
                        _bearerToken = response.Data["token"].Value<string>();
                        _tokenIssuedAt = DateTime.UtcNow;
                        _isConnected = true;
                        PluginContext.Log.Info("Cashmatic: login succeeded.");
                        return true;
                    }

                    _bearerToken = null;
                    _tokenIssuedAt = null;
                    _isConnected = false;
                    PluginContext.Log.Warn($"Cashmatic: login failed. Code={response.Code}, Message={response.Message}");
                    return false;
                }
                catch (Exception ex)
                {
                    _bearerToken = null;
                    _tokenIssuedAt = null;
                    _isConnected = false;
                    PluginContext.Log.Error($"Cashmatic: connection error: {ex.Message}");
                    return false;
                }
            }
        }

        public ApiResponse GetDeviceInfo() => SendCommand("/device/GetDeviceInfo");

        public ApiResponse StartPayment(int amountCents, string reason = null, string reference = null, bool queueAllowed = false)
        {
            var payload = new JObject { ["amount"] = amountCents };
            if (!string.IsNullOrEmpty(reason)) payload["reason"] = reason;
            if (!string.IsNullOrEmpty(reference)) payload["reference"] = reference;
            if (queueAllowed) payload["queueAllowed"] = true;
            return SendCommand("/transaction/StartPayment", payload);
        }

        public ApiResponse CancelPayment() => SendCommand("/transaction/CancelPayment");

        public ApiResponse CommitPayment() => SendCommand("/transaction/CommitPayment");

        public ApiResponse StartDeposit(string reason = null, string reference = null)
        {
            var payload = new JObject();
            if (!string.IsNullOrEmpty(reason)) payload["reason"] = reason;
            if (!string.IsNullOrEmpty(reference)) payload["reference"] = reference;
            return SendCommand("/transaction/StartDeposit", payload);
        }

        public ApiResponse StopDeposit() => SendCommand("/transaction/StopDeposit");

        public ApiResponse StartWithdrawal(int amountCents, string reason = null, string reference = null)
        {
            var payload = new JObject { ["amount"] = amountCents };
            if (!string.IsNullOrEmpty(reason)) payload["reason"] = reason;
            if (!string.IsNullOrEmpty(reference)) payload["reference"] = reference;
            return SendCommand("/transaction/StartWithdrawal", payload);
        }

        public (ApiResponse Response, TransactionState State) GetActiveTransaction()
        {
            var response = SendCommand("/device/ActiveTransaction");
            var state = response.IsSuccess ? TransactionState.FromData(response.Data) : null;
            return (response, state);
        }

        public (ApiResponse Response, TransactionState State) GetLastTransaction()
        {
            var response = SendCommand("/device/LastTransaction");
            var state = response.IsSuccess ? TransactionState.FromData(response.Data) : null;
            return (response, state);
        }

        public (ApiResponse Response, List<CurrencyLevel> Levels) GetAllLevels()
        {
            var response = SendCommand("/device/AllLevels");
            if (!response.IsSuccess || response.Data == null)
            {
                return (response, new List<CurrencyLevel>());
            }

            var levels = response.Data.ToObject<List<CurrencyLevel>>() ?? new List<CurrencyLevel>();
            return (response, levels);
        }

        public ApiResponse GetCountability() => SendCommand("/report/GetCountability");

        public ApiResponse Reboot() => SendCommand("/utility/Reboot");

        public ApiResponse Poweroff() => SendCommand("/utility/Poweroff");

        public ApiResponse SendCommand(string commandUrl, JObject payload = null)
        {
            EnsureValidToken();
            var body = (payload ?? new JObject()).ToString(Formatting.None);
            return PostInternal(commandUrl, body, requireAuth: true);
        }

        private void EnsureValidToken()
        {
            lock (_authLock)
            {
                if (string.IsNullOrEmpty(_bearerToken) || !_tokenIssuedAt.HasValue)
                {
                    Connect();
                    return;
                }

                if (DateTime.UtcNow - _tokenIssuedAt.Value >= TokenTimeout)
                {
                    RenewTokenOrReconnect();
                }
            }
        }

        private void RenewTokenOrReconnect()
        {
            try
            {
                PluginContext.Log.Info("Cashmatic: renewing auth token...");
                var response = PostInternal("/user/RenewToken", "{}", requireAuth: true);
                if (response.IsSuccess)
                {
                    var renewedToken = response.Data?["token"]?.Value<string>();
                    if (!string.IsNullOrEmpty(renewedToken))
                    {
                        _bearerToken = renewedToken;
                    }

                    _tokenIssuedAt = DateTime.UtcNow;
                    _isConnected = true;
                    PluginContext.Log.Info("Cashmatic: auth token renewed.");
                    return;
                }

                PluginContext.Log.Warn($"Cashmatic: RenewToken failed (Code={response.Code}), reconnecting...");
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"Cashmatic: RenewToken error ({ex.Message}), reconnecting...");
            }

            Connect();
        }

        private ApiResponse PostInternal(string commandUrl, string jsonContent, bool requireAuth)
        {
            string url;
            string token;
            lock (_authLock)
            {
                url = _config.ApiUrl + commandUrl;
                token = _bearerToken;
            }

            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    request.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                    if (requireAuth && !string.IsNullOrEmpty(token))
                    {
                        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    }

                    var loggedBody = commandUrl == "/user/Login" ? "{\"username\":\"***\",\"password\":\"***\"}" : jsonContent;
                    PluginContext.Log.Info($"Cashmatic POST {url} | Body: {loggedBody}");

                    using (var httpResponse = _httpClient.SendAsync(request).GetAwaiter().GetResult())
                    {
                        var responseText = httpResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        PluginContext.Log.Info($"Cashmatic RESP {(int)httpResponse.StatusCode} {commandUrl} | {responseText}");

                        var parsed = TryParseJson(responseText);
                        if (parsed == null)
                        {
                            return ApiResponse.Error($"Invalid JSON response (HTTP {(int)httpResponse.StatusCode}).");
                        }

                        var apiResponse = ApiResponse.FromJObject(parsed);
                        if (apiResponse.IsSuccess)
                        {
                            _isConnected = true;
                        }

                        return apiResponse;
                    }
                }
            }
            catch (Exception ex)
            {
                _isConnected = false;
                PluginContext.Log.Error($"Cashmatic HTTP error on {commandUrl}: {ex.Message}");
                return ApiResponse.Error(ex.Message);
            }
        }

        private static JObject TryParseJson(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            try
            {
                return JObject.Parse(content);
            }
            catch (JsonReaderException ex)
            {
                PluginContext.Log.Error($"Cashmatic: invalid JSON payload: {ex.Message}");
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _httpClient.Dispose();
        }
    }
}
