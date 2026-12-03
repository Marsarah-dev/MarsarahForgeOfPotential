
using BepInEx;
using HarmonyLib;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Registry;
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential
{
	[BepInPlugin(ModGUID, ModName, ModVersion)]
	public class MarsarahForgeOfPotential : BaseUnityPlugin
	{
		internal const string ModName = "MarsarahForgeOfPotential";
		internal const string ModVersion = "0.1.0";
		internal const string Author = "Marsarah";
		public const string ModGUID = Author + "." + ModName;

		private readonly Harmony harmony = new Harmony(ModGUID);
		private static readonly LogManager log = new LogManager("Main", LogManager.LogLevel.Info);

		private void Awake()
		{
			LogManager.SetGlobalLogLevel(LogManager.LogLevel.Info);

			ConfigManager.Init(Config);

			EnchantmentRegistry.Initialize();
			EquipmentDatabase.Initialize();

			harmony.PatchAll();

			log.Info($"{ModName} v{ModVersion} loaded.");
		}

		private void Start()
		{
			CompatibilityManager.Initialize();
		}

		private void OnDestroy()
		{
			harmony.UnpatchSelf();
			Config.Save();
		}
	}
}
