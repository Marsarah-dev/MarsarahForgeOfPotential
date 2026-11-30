
using BepInEx.Bootstrap;

namespace MarsarahForgeOfPotential.Managers
{
	internal static class CompatibilityManager
	{
		private static readonly LogManager log = new LogManager("Compatibility Manager", LogManager.LogLevel.Info);

		private const string TweaksGuid = "Marsarah.MarsarahTweaks";
		private const string BuildPiecesGuid = "Marsarah.MarsarahBuildPieces";
		private const string UIGuid = "Marsarah.MarsarahUI";

		public static bool TweaksLoaded { get; private set; }
		public static bool BuildPiecesLoaded { get; private set; }
		public static bool UILoaded { get; private set; }

		public static void Initialize()
		{
			TweaksLoaded = IsModLoaded(TweaksGuid);
			BuildPiecesLoaded = IsModLoaded(BuildPiecesGuid);
			UILoaded = IsModLoaded(UIGuid);

			log.Info("Compatibility initialized.");
		}

		private static bool IsModLoaded(string guid)
		{
			if (!Chainloader.PluginInfos.TryGetValue(guid, out var pluginInfo))
				return false;

			log.Info($"{pluginInfo.Metadata.Name} detected (GUID: {guid}).");

			return true;
		}
	}
}
