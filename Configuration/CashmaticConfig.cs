using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Xml;

namespace Resto.Front.Api.CashmaticPaymentPlugin.Configuration
{
    public sealed class CashmaticConfig
    {
        public const string DefaultIpAddress = "127.0.0.1";
        public const string DefaultPortNumber = "50301";
        public const string DefaultUserName = "cashmatic";
        public const string DefaultPassword = "admin";
        public const int DefaultWaitingTimeSeconds = 2;
        public const string DefaultCurrency = "€";

        private const string SectionGroupName = "applicationSettings";
        private const string SectionName = "Resto.Front.Api.CashmaticPaymentPlugin.Settings";

        public string IpAddress { get; set; } = DefaultIpAddress;
        public string PortNumber { get; set; } = DefaultPortNumber;
        public string UserName { get; set; } = DefaultUserName;
        public string Password { get; set; } = DefaultPassword;
        public int WaitingTimeSeconds { get; set; } = DefaultWaitingTimeSeconds;
        public string Currency { get; set; } = DefaultCurrency;

        public string ApiUrl => $"https://{IpAddress}:{PortNumber}/api";

        public string FormatAmount(decimal amount)
        {
            var symbol = string.IsNullOrWhiteSpace(Currency) ? DefaultCurrency : Currency.Trim();
            var nfi = (NumberFormatInfo)CultureInfo.CurrentCulture.NumberFormat.Clone();
            nfi.CurrencySymbol = symbol;
            return amount.ToString("C2", nfi);
        }

        public static CashmaticConfig Load()
        {
            var config = new CashmaticConfig();
            try
            {
                var exeConfig = OpenPluginConfiguration();
                var section = GetSettingsSection(exeConfig);
                if (section == null)
                {
                    PluginContext.Log.Warn("Cashmatic settings section not found; using default values.");
                    return config;
                }

                config.IpAddress = GetSettingValue(section, "IpAddress") ?? DefaultIpAddress;
                config.PortNumber = GetSettingValue(section, "PortNumber") ?? DefaultPortNumber;
                config.UserName = GetSettingValue(section, "UserName") ?? DefaultUserName;
                config.Password = GetSettingValue(section, "Password") ?? DefaultPassword;

                var waitRaw = GetSettingValue(section, "WaitingTimeOpenCashmatic")
                              ?? GetSettingValue(section, "WaitingTimeOpenChashmatic");
                if (int.TryParse(waitRaw, out var waitSeconds) && waitSeconds >= 0 && waitSeconds <= 60)
                {
                    config.WaitingTimeSeconds = waitSeconds;
                }

                config.Currency = GetSettingValue(section, "Currency") ?? DefaultCurrency;

                PluginContext.Log.Info($"Cashmatic config loaded: ApiUrl={config.ApiUrl}, UserName={config.UserName}, Password=***, Wait={config.WaitingTimeSeconds}s, Currency={config.Currency}");
            }
            catch (Exception ex)
            {
                PluginContext.Log.Error($"Failed to load Cashmatic configuration, using defaults: {ex.Message}");
            }

            return config;
        }

        public void Save()
        {
            var exeConfig = OpenPluginConfiguration();
            var section = GetSettingsSection(exeConfig);
            if (section == null)
            {
                throw new InvalidOperationException($"Configuration section '{SectionName}' not found in '{exeConfig.FilePath}'.");
            }

            SetSettingValue(section, "IpAddress", IpAddress?.Trim() ?? DefaultIpAddress);
            SetSettingValue(section, "PortNumber", PortNumber?.Trim() ?? DefaultPortNumber);
            SetSettingValue(section, "UserName", UserName?.Trim() ?? DefaultUserName);
            SetSettingValue(section, "Password", Password?.Trim() ?? DefaultPassword);

            if (section.Settings.Get("WaitingTimeOpenCashmatic") != null)
            {
                SetSettingValue(section, "WaitingTimeOpenCashmatic", WaitingTimeSeconds.ToString());
            }
            else if (section.Settings.Get("WaitingTimeOpenChashmatic") != null)
            {
                SetSettingValue(section, "WaitingTimeOpenChashmatic", WaitingTimeSeconds.ToString());
            }

            SetSettingValue(section, "Currency", string.IsNullOrWhiteSpace(Currency) ? DefaultCurrency : Currency.Trim());

            section.SectionInformation.ForceSave = true;
            exeConfig.Save(ConfigurationSaveMode.Modified);

            PluginContext.Log.Info($"Cashmatic config saved: ApiUrl={ApiUrl}, UserName={UserName}, Password=***, Wait={WaitingTimeSeconds}s, Currency={Currency}");
        }

        private static System.Configuration.Configuration OpenPluginConfiguration()
        {
            var assemblyPath = Assembly.GetExecutingAssembly().Location;
            var configPath = assemblyPath + ".config";
            if (File.Exists(configPath))
            {
                var map = new ExeConfigurationFileMap { ExeConfigFilename = configPath };
                return ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.None);
            }

            return ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
        }

        private static ClientSettingsSection GetSettingsSection(System.Configuration.Configuration exeConfig)
        {
            var group = exeConfig.GetSectionGroup(SectionGroupName);
            return group?.Sections[SectionName] as ClientSettingsSection;
        }

        private static string GetSettingValue(ClientSettingsSection section, string key)
        {
            var value = section.Settings.Get(key)?.Value?.ValueXml?.InnerText;
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static void SetSettingValue(ClientSettingsSection section, string key, string value)
        {
            var setting = section.Settings.Get(key);
            if (setting == null)
            {
                setting = new SettingElement(key, SettingsSerializeAs.String);
                var doc = new XmlDocument();
                var valueNode = doc.CreateElement("value");
                valueNode.InnerText = value;
                setting.Value = new SettingValueElement { ValueXml = valueNode };
                section.Settings.Add(setting);
            }
            else
            {
                setting.Value.ValueXml.InnerText = value;
            }
        }
    }
}
