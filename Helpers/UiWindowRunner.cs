using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Resto.Front.Api.CashmaticPaymentPlugin.Api;
using Resto.Front.Api.CashmaticPaymentPlugin.Windows;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Helpers
{
    internal static class UiWindowRunner
    {
        public static TransactionSession ShowPaymentDialog(CashmaticApiClient apiClient, TransactionSession session)
        {
            RunOnStaThread(() =>
            {
                var window = new CashmaticPaymentWindow(apiClient, session);
                window.ShowDialog();
            });
            return session;
        }

        public static TransactionSession ShowDepositDialog(CashmaticApiClient apiClient, TransactionSession session)
        {
            RunOnStaThread(() =>
            {
                var window = new CashmaticDepositWindow(apiClient, session);
                window.ShowDialog();
            });
            return session;
        }

        public static void ShowSettingsDialog(CashmaticApiClient apiClient)
        {
            RunOnStaThread(() =>
            {
                var window = new CashmaticSettingsWindow(apiClient);
                window.ShowDialog();
            }, waitForClose: false);
        }

        public static void ShowLevelsDialog(CashmaticApiClient apiClient, bool allowConnectionSettings)
        {
            RunOnStaThread(() =>
            {
                var window = new CashmaticSettingsWindow(
                    apiClient,
                    openOnLevelsTab: true,
                    allowConnectionSettings: allowConnectionSettings);
                window.ShowDialog();
            }, waitForClose: false);
        }

        private static void RunOnStaThread(Action showDialogAction, bool waitForClose = true)
        {
            Exception capturedException = null;

            var thread = new Thread(() =>
            {
                try
                {
                    showDialogAction();
                }
                catch (Exception ex)
                {
                    capturedException = ex;
                    PluginContext.Log.Error($"Cashmatic WPF window error: {ex}");
                }
                finally
                {
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            if (waitForClose)
            {
                thread.Join();
                if (capturedException != null)
                {
                    throw capturedException;
                }
            }
        }
    }
}
