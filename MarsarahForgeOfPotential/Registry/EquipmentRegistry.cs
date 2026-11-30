
using System;
using System.Collections.Generic;
using System.Linq;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Models;

namespace MarsarahForgeOfPotential.Registry
{
	internal static class EquipmentRegistry
	{
		private static readonly LogManager log = new LogManager("Equipment Registry", LogManager.LogLevel.Info);

		private static readonly Dictionary<string, EquipmentDefinition> Definitions = new[]
		{
			// Black Forest - Weapons
			new EquipmentDefinition("SwordBronze", BiomeTier.BlackForest, EquipmentCategory.Weapon, 4, ForgeAccess.Both, "Upgrader1Weapon", 2, 1, 1, EnchantmentRegistry.FireSpecialization)

		}.ToDictionary(x => x.PrefabName, StringComparer.Ordinal);

		public static int Count => Definitions.Count;

		public static void Initialize()
		{
			foreach (EquipmentDefinition definition in Definitions.Values)
			{
				ValidateDefinition(definition);
			}

			int enchantableCount = Definitions.Values.Count(x => x.CanEnchant);
			int upgradeOnlyCount = Count - enchantableCount;

			log.Info($"Equipment registry initialized. Registered equipment: {Count}.");
			log.Info($"Enchantable: {enchantableCount} | Upgrade-only: {upgradeOnlyCount}.");
		}

		public static bool TryGet(string prefabName, out EquipmentDefinition definition)
		{
			definition = null;

			if (string.IsNullOrEmpty(prefabName))
				return false;

			return Definitions.TryGetValue(prefabName, out definition);
		}

		private static void ValidateDefinition(EquipmentDefinition definition)
		{
			if (string.IsNullOrWhiteSpace(definition.PrefabName))
				throw new InvalidOperationException("Equipment prefab name cannot be empty.");

			if (definition.NaturalMaxQuality < 1)
				throw new InvalidOperationException($"Invalid natural maximum quality for {definition.PrefabName}.");

			if (string.IsNullOrWhiteSpace(definition.IdolPrefabName) || definition.UpgradeCost < 1)
				throw new InvalidOperationException($"Invalid idol requirement for {definition.PrefabName}.");

			if (definition.CanEnchant)
			{
				if (!definition.EnchantmentCost.HasValue || definition.EnchantmentCost.Value < 1 || !definition.ReplacementCost.HasValue || definition.ReplacementCost.Value < 1)
					throw new InvalidOperationException($"Invalid enchantment costs for {definition.PrefabName}.");
			}
			else
			{
				if (definition.EnchantmentCost.HasValue || definition.ReplacementCost.HasValue)
					throw new InvalidOperationException($"Upgrade-only equipment {definition.PrefabName} cannot have enchantment costs.");
			}

			foreach (string enchantmentId in definition.AllowedEnchantments)
			{
				if (!EnchantmentRegistry.TryGet(enchantmentId, out _))
					throw new InvalidOperationException($"Unknown enchantment '{enchantmentId}' registered for {definition.PrefabName}.");
			}
		}
	}
}
