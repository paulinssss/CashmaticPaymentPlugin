using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Resto.Front.Api.CashmaticPaymentPlugin.Api;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Helpers
{
    internal static class LowLevelAlertService
    {
        public static void CheckAndNotify(CashmaticApiClient apiClient, IViewManager viewManager)
        {
            if (apiClient == null || viewManager == null) return;

            var config = apiClient.Config;
            if (!config.HasActiveLowLevelAlerts) return;

            try
            {
                var (response, levels) = apiClient.GetAllLevels();
                if (!apiClient.IsConnected || !response.IsSuccess || levels == null || levels.Count == 0)
                {
                    PluginContext.Log.Warn($"Cashmatic LowLevelAlertService: unable to read levels ({response?.Message}).");
                    return;
                }

                var lowItems = new List<(decimal ValueCents, string TypeText, int Level, int Threshold)>();

                foreach (var item in levels
                    .Where(l => string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(l => string.Equals(l.Type, "coin", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                    .ThenBy(l => l.Value))
                {
                    var threshold = config.GetLowLevelThreshold(item.Value);
                    if (threshold > 0 && item.Level < threshold)
                    {
                        var isCoin = string.Equals(item.Type, "coin", StringComparison.OrdinalIgnoreCase);
                        lowItems.Add((item.Value, isCoin ? Strings.TypeCoin : Strings.TypeNote, item.Level, threshold));
                    }
                }

                if (lowItems.Count == 0) return;

                var sb = new StringBuilder();
                sb.AppendLine(Strings.LowLevelAlertHeader);
                sb.AppendLine();

                foreach (var low in lowItems)
                {
                    var denomText = config.FormatAmount(low.ValueCents / 100m);
                    sb.AppendLine(string.Format(Strings.LowLevelAlertItemFormat, denomText, low.TypeText, low.Level, low.Threshold));
                }

                var message = sb.ToString().TrimEnd();
                PluginContext.Log.Warn($"Cashmatic LowLevelAlert triggered for {lowItems.Count} denomination(s).");
                viewManager.ShowOkPopup(Strings.LowLevelAlertTitle, message, null);
            }
            catch (Exception ex)
            {
                // Fail-safe: never disrupt checkout/payout/refund completion
                PluginContext.Log.Warn($"Cashmatic LowLevelAlertService error (ignored): {ex.Message}");
            }
        }
    }
}
