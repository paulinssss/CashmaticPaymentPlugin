using System;
using System.Runtime.Remoting;
using Resto.Front.Api.CashmaticPaymentPlugin.Localization;
using Resto.Front.Api.Data.Security;
using Resto.Front.Api.UI;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Helpers
{
    internal sealed class MenuButtonsManager : IDisposable
    {
        private readonly object _sync = new object();
        private readonly CashmaticPlugin _plugin;

        private IDisposable _activateButton;
        private IDisposable _deactivateButton;
        private IDisposable _settingsButton;
        private IDisposable _levelsButton;
        private IDisposable _checkConnectionButton;
        private IDisposable _rebootButton;
        private IDisposable _poweroffButton;

        private IUser _lastUser;
        private bool _disposed;

        public MenuButtonsManager(CashmaticPlugin plugin)
        {
            _plugin = plugin ?? throw new ArgumentNullException(nameof(plugin));
        }

        public void RefreshForUser(IUser user)
        {
            if (user == null) return;

            lock (_sync)
            {
                if (_disposed) return;
                _lastUser = user;
                RebuildButtonsLocked(user, _plugin.IsActive);
            }
        }

        public void RefreshLabels()
        {
            lock (_sync)
            {
                if (_disposed || _lastUser == null) return;
                RebuildButtonsLocked(_lastUser, _plugin.IsActive);
            }
        }

        private void SetActiveState(IUser user, bool active)
        {
            lock (_sync)
            {
                if (_disposed) return;
                _plugin.IsActive = active;
                PluginContext.Log.Info(active ? "Cashmatic plugin activated." : "Cashmatic plugin deactivated.");
                RebuildButtonsLocked(user, active);
            }
        }

        private void RebuildButtonsLocked(IUser user, bool active)
        {
            ClearAllButtonsLocked();

            var isAdmin = PluginContext.Operations.CheckPermission(user, "PS_ADM", null);
            if (!isAdmin)
            {
                if (active)
                {
                    _levelsButton = PluginContext.Operations.AddButtonToPluginsMenu(
                        Strings.MenuCashLevels,
                        _ => _plugin.ShowLevels(allowConnectionSettings: false));

                    _checkConnectionButton = PluginContext.Operations.AddButtonToPluginsMenu(
                        Strings.MenuCheckConnection,
                        x => _plugin.CheckConnection(x.vm));
                }
                return;
            }

            if (!active)
            {
                _activateButton = PluginContext.Operations.AddButtonToPluginsMenu(
                    Strings.MenuActivate,
                    _ => SetActiveState(user, true));
                return;
            }

            _levelsButton = PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuCashLevels,
                _ => _plugin.ShowLevels(allowConnectionSettings: true));

            _checkConnectionButton = PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuCheckConnection,
                x => _plugin.CheckConnection(x.vm));

            _settingsButton = PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuSettings,
                _ => _plugin.ShowSettings());

            _rebootButton = PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuReboot,
                x => _plugin.Reboot(x.vm));

            _poweroffButton = PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuPoweroff,
                x => _plugin.Poweroff(x.vm));

            _deactivateButton = PluginContext.Operations.AddButtonToPluginsMenu(
                Strings.MenuDeactivate,
                _ => SetActiveState(user, false));
        }

        private void ClearAllButtonsLocked()
        {
            SafeDispose(ref _activateButton);
            SafeDispose(ref _deactivateButton);
            SafeDispose(ref _settingsButton);
            SafeDispose(ref _levelsButton);
            SafeDispose(ref _checkConnectionButton);
            SafeDispose(ref _rebootButton);
            SafeDispose(ref _poweroffButton);
        }

        private static void SafeDispose(ref IDisposable registration)
        {
            if (registration == null) return;
            try
            {
                registration.Dispose();
            }
            catch (RemotingException)
            {
                // Host connection already closed
            }
            catch (Exception ex)
            {
                PluginContext.Log.Warn($"Cashmatic: failed to dispose menu button: {ex.Message}");
            }
            finally
            {
                registration = null;
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _disposed = true;
                ClearAllButtonsLocked();
            }
        }
    }
}
