using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Resto.Front.Api.CashmaticPaymentPlugin.Api.Models;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;
using Resto.Front.Api.Data.Print;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Helpers
{
    internal static class PrintHelper
    {
        public static void PrintSuccess(TransactionSession session)
        {
            if (session == null) return;

            var printer = PluginContext.Operations.TryGetReceiptChequePrinter(false);
            if (printer == null)
            {
                PluginContext.Log.Warn("Cashmatic PrintSuccess: receipt printer not found.");
                return;
            }

            var doc = new XElement("doc",
                new XElement("np"),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("np"),
                new XElement("center", new XElement("f2", Strings.ReceiptHeaderSuccess)),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptDateTime),
                    new XAttribute("right", DateTime.Now.ToString("dd.MM.yyyy HH:mm"))),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptTotal),
                    new XAttribute("right", session.TotalAmount.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptPaid),
                    new XAttribute("right", session.Paid.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptChange),
                    new XAttribute("right", session.Change.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptDispensed),
                    new XAttribute("right", session.Dispensed.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptNotDispensed),
                    new XAttribute("right", session.NotDispensed.ToString("F2"))),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("np"));

            TryPrint(printer, doc);
        }

        public static void PrintCancelled(TransactionSession session)
        {
            if (session == null) return;

            var printer = PluginContext.Operations.TryGetReceiptChequePrinter(false);
            if (printer == null)
            {
                PluginContext.Log.Warn("Cashmatic PrintCancelled: receipt printer not found.");
                return;
            }

            var doc = new XElement("doc",
                new XElement("np"),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("np"),
                new XElement("center", new XElement("f2", Strings.ReceiptHeaderCancelled)),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptDateTime),
                    new XAttribute("right", DateTime.Now.ToString("dd.MM.yyyy HH:mm"))),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptTotal),
                    new XAttribute("right", session.TotalAmount.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptPaid),
                    new XAttribute("right", session.Inserted.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptDispensed),
                    new XAttribute("right", session.Dispensed.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptNotDispensed),
                    new XAttribute("right", session.NotDispensed.ToString("F2"))),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("np"));

            TryPrint(printer, doc);
        }

        public static bool PrintLevels(IReadOnlyCollection<CurrencyLevel> levels)
        {
            if (levels == null) return false;

            var printer = PluginContext.Operations.TryGetReceiptChequePrinter(false);
            if (printer == null)
            {
                PluginContext.Log.Warn("Cashmatic PrintLevels: receipt printer not found.");
                return false;
            }

            var ordered = levels
                .OrderBy(l => string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(l => string.Equals(l.Type, "coin", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(l => l.Value)
                .ToList();

            var recyclerTotal = ordered
                .Where(l => string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase))
                .Sum(l => (l.Value * l.Level) / 100m);

            var cashboxTotal = ordered
                .Where(l => !string.Equals(l.Routing, "recycle", StringComparison.OrdinalIgnoreCase))
                .Sum(l => (l.Value * l.Level) / 100m);

            var grandTotal = recyclerTotal + cashboxTotal;

            var doc = new XElement("doc",
                new XElement("np"),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("np"),
                new XElement("center", new XElement("f2", Strings.ReceiptHeaderLevels)),
                new XElement("pair",
                    new XAttribute("left", Strings.ReceiptDateTime),
                    new XAttribute("right", DateTime.Now.ToString("dd.MM.yyyy HH:mm"))),
                new XElement("line", new XAttribute("symbols", "-")));

            foreach (var item in ordered)
            {
                var denom = item.Value / 100m;
                var amount = (item.Value * item.Level) / 100m;
                var routingTag = string.Equals(item.Routing, "recycle", StringComparison.OrdinalIgnoreCase) ? "REC" : "BOX";
                var left = $"{routingTag} {denom:F2} x {item.Level}";
                var right = $"{amount:F2}";
                doc.Add(new XElement("pair", new XAttribute("left", left), new XAttribute("right", right)));
            }

            doc.Add(
                new XElement("line", new XAttribute("symbols", "-")),
                new XElement("pair",
                    new XAttribute("left", Strings.KpiRecyclers + ":"),
                    new XAttribute("right", recyclerTotal.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.KpiCashbox + ":"),
                    new XAttribute("right", cashboxTotal.ToString("F2"))),
                new XElement("pair",
                    new XAttribute("left", Strings.KpiTotalCash + ":"),
                    new XAttribute("right", grandTotal.ToString("F2"))),
                new XElement("line", new XAttribute("symbols", "*")),
                new XElement("np"));

            return TryPrint(printer, doc);
        }

        private static bool TryPrint(IPrinterQueueRef printer, XElement markup)
        {
            try
            {
                Document document = markup;
                PluginContext.Operations.Print(printer, document, false);
                return true;
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Cashmatic print error: {ex.Message}");
                PluginContext.Operations.AddErrorMessage(
                    Strings.PrintError,
                    Assembly.GetExecutingAssembly().GetName().Name,
                    TimeSpan.FromSeconds(15));
                return false;
            }
        }
    }
}
