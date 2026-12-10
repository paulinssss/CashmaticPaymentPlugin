using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reactive.Linq;
using System.Reflection;
using System.Runtime.Remoting;
using Resto.Front.Api.Attributes;
using Resto.Front.Api.Attributes.JetBrains;
using Resto.Front.Api.CashmaticPaymentPlugin.Api;
using Resto.Front.Api.CashmaticPaymentPlugin.Configuration;
using Resto.Front.Api.CashmaticPaymentPlugin.Helpers;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.CashmaticPaymentPlugin
{
    [UsedImplicitly]
    [PluginLicenseModuleId(21074201)]
    public sealed class CashmaticPlugin : IFrontPlugin
    {
        private readonly Stack<IDisposable> _subscriptions = new Stack<IDisposable>();
        private readonly CashmaticApiClient _apiClient;
        private readonly MenuButtonsManager _menuButtonsManager;

        internal bool IsActive { get; set; } = true;

        public CashmaticPlugin()
        {
            var assemblyName = Assembly.GetExecutingAssembly().GetName();
#if SYRVE_API_V9
            const string apiVersion = "V9";
#else
            const string apiVersion = "V8";
#endif
            PluginContext.Log.Info($"Initializing {assemblyName.Name} v{assemblyName.Version} (API {apiVersion})...");
            try
            {
                ApplyHostCulture();

                var config = CashmaticConfig.Load();
                _apiClient = new CashmaticApiClient(config);
                _subscriptions.Push(_apiClient);

                _apiClient.Connect();

                _menuButtonsManager = new MenuButtonsManager(this);
                _subscriptions.Push(_menuButtonsManager);

                var processor = new CashmaticProcessor(this, _apiClient);
                _subscriptions.Push(PluginContext.Operations.RegisterChequeTaskProcessor(processor));

                _subscriptions.Push(
                    PluginContext.Notifications.CurrentCultureChanged.Subscribe(xc =>
                    {
                        ApplyCulture(xc.culture, xc.uiCulture);
                        _menuButtonsManager.RefreshLabels();
                    }));

                _subscriptions.Push(
                    PluginContext.Notifications.CurrentUserChanged
                        .Where(user => user != null)
                        .DistinctUntilChanged()
                        .Subscribe(user => _menuButtonsManager.RefreshForUser(user)));

                _subscriptions.Push(
                    PluginContext.Notifications.PaymentScreenUpdated
                        .Subscribe(CashmaticProcessor.OnPaymentScreenUpdated));

                PluginContext.Log.Info($"Plugin {assemblyName.Name} v{assemblyName.Version} started successfully.");
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"CashmaticPaymentPlugin failed to start: {ex}");
                Dispose();
                PluginContext.Shutdown();
            }
        }

        internal void ShowSettings()
        {
            PluginContext.Log.Info("Cashmatic: opening Settings window...");
            UiWindowRunner.ShowSettingsDialog(_apiClient);
        }

        internal void ShowLevels(bool allowConnectionSettings)
        {
            PluginContext.Log.Info($"Cashmatic: opening Cash Levels window (allowConnectionSettings={allowConnectionSettings})...");
            UiWindowRunner.ShowLevelsDialog(_apiClient, allowConnectionSettings);
        }

        internal void CheckConnection(IViewManager vm)
        {
            PluginContext.Log.Info("Cashmatic: checking connection...");
            var info = _apiClient.GetDeviceInfo();
            if (_apiClient.IsConnected && info.IsSuccess)
            {
                PluginContext.Operations.AddNotificationMessage(
                    $"Cashmatic - {Strings.ConnectionSuccess}",
                    "Cashmatic",
                    TimeSpan.FromSeconds(15));
                return;
            }

            PluginContext.Operations.AddErrorMessage(
                $"Cashmatic - {Strings.ConnectionFailed}",
                "Cashmatic",
                TimeSpan.FromSeconds(15));

            vm.ShowOkPopup(
                Strings.ErrorTitle,
                Strings.DeviceOffline + Environment.NewLine + Strings.CheckConnectionSettings,
                null);
        }

        internal void Reboot(IViewManager vm)
        {
            PluginContext.Log.Info("Cashmatic: reboot requested...");
            vm.ChangeProgressBarMessage(Strings.RebootWaiting);

            if (!_apiClient.IsConnected && !_apiClient.Connect())
            {
                ShowOfflineNotification();
                return;
            }

            var response = _apiClient.Reboot();
            if (!response.IsSuccess)
            {
                vm.ShowErrorPopup(response.Message, null);
                return;
            }

            PluginContext.Log.Info("Cashmatic: device reboot command accepted.");
            vm.ShowOkPopup("Cashmatic", Strings.Rebooted, null);
        }

        internal void Poweroff(IViewManager vm)
        {
            PluginContext.Log.Info("Cashmatic: power off requested...");
            vm.ChangeProgressBarMessage(Strings.PoweroffWaiting);

            if (!_apiClient.IsConnected && !_apiClient.Connect())
            {
                ShowOfflineNotification();
                return;
            }

            var response = _apiClient.Poweroff();
            if (response.Raw == null)
            {
                ShowOfflineNotification();
                return;
            }

            if (!response.IsSuccess)
            {
                vm.ShowErrorPopup(response.Message, null);
                return;
            }

            PluginContext.Log.Info("Cashmatic: device power off command accepted.");
            vm.ShowOkPopup("Cashmatic", Strings.PoweredOff, null);
        }

        private static void ShowOfflineNotification()
        {
            PluginContext.Operations.AddErrorMessage(
                Strings.DeviceOffline + Environment.NewLine + Strings.CheckConnectionSettings,
                "Cashmatic",
                TimeSpan.FromSeconds(15));
        }

        private static void ApplyHostCulture()
        {
            try
            {
                var settings = PluginContext.Operations.GetHostTerminalSettings();
                ApplyCulture(settings.Culture, settings.UICulture);
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"Cashmatic: could not read host terminal culture: {ex.Message}");
            }
        }

        private static void ApplyCulture(CultureInfo culture, CultureInfo uiCulture)
        {
            if (culture != null)
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.DefaultThreadCurrentCulture = culture;
            }

            if (uiCulture != null)
            {
                CultureInfo.CurrentUICulture = uiCulture;
                CultureInfo.DefaultThreadCurrentUICulture = uiCulture;
            }
        }

        public void Dispose()
        {
            while (_subscriptions.Any())
            {
                var subscription = _subscriptions.Pop();
                try
                {
                    subscription.Dispose();
                }
                catch (RemotingException)
                {
                    // Host connection already closed
                }
                catch (Exception ex)
                {
                    PluginContext.Log.Warn($"Cashmatic: error disposing resource: {ex.Message}");
                }
            }

            PluginContext.Log.Info("CashmaticPaymentPlugin stopped.");
        }
    }
}
