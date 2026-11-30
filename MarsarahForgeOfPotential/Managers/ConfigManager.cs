
using BepInEx.Configuration;

namespace MarsarahForgeOfPotential.Managers
{
	public static class ConfigManager
	{
		private static readonly LogManager log = new LogManager("Config Manager", LogManager.LogLevel.Info);

		private static ConfigFile Config;

		public static class ConfigSections
		{
			public const string Main = "1 - Main";
		}

		public struct ConfigMetadata
		{
			public string Name;
			public string Description;
			public string Section;
			public int Order;

			public ConfigMetadata(string name, string description, string section, int order)
			{
				Name = name;
				Description = description;
				Section = section;
				Order = order;
			}
		}

		private sealed class ConfigurationManagerAttributes
		{
			public int? Order;
		}

		public static void Init(ConfigFile configFile)
		{
			Config = configFile;

			log.Info("Configuration initialized.");
		}

		private static ConfigEntry<T> CreateConfig<T>(ConfigMetadata metadata, T defaultValue, AcceptableValueBase acceptableValues = null)
		{
			ConfigurationManagerAttributes attributes = new ConfigurationManagerAttributes
			{
				Order = metadata.Order
			};

			ConfigEntry<T> configEntry = Config.Bind(metadata.Section, metadata.Name, defaultValue, new ConfigDescription(metadata.Description, acceptableValues, attributes));

			return configEntry;
		}
	}
}
