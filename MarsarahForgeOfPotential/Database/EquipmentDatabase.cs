
using System;
using System.Collections.Generic;
using System.Linq;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Registry;

namespace MarsarahForgeOfPotential.Database
{
	internal enum BiomeTier
	{
		Meadows,
		BlackForest,
		Swamp,
		Mountains,
		Plains,
		Mistlands,
		Ashlands,
		DeepNorth
	}

	internal enum EquipmentCategory
	{
		Weapon,
		MagicWeapon,
		Shield,
		Armor,
		Cape,
		Tool,
		Utility
	}

	internal enum ForgeAccess
	{
		OriginalOnly,
		Both
	}

	internal sealed class EquipmentDefinition
	{
		public string PrefabName { get; }
		public BiomeTier NaturalBiome { get; }
		public EquipmentCategory Category { get; }
		public int NaturalMaxQuality { get; }
		public int EnhancedMaxQuality => NaturalMaxQuality + 1;

		public ForgeAccess AllowedForges { get; }

		public string IdolPrefabName { get; }
		public int UpgradeCost { get; }
		public int? EnchantmentCost { get; }
		public int? ReplacementCost { get; }

		public IReadOnlyList<string> AllowedEnchantments { get; }

		public bool CanEnchant => AllowedEnchantments.Count > 0;

		public EquipmentDefinition(string prefabName, BiomeTier naturalBiome, EquipmentCategory category, int naturalMaxQuality, ForgeAccess allowedForges, string idolPrefabName, int upgradeCost, int? enchantmentCost, int? replacementCost, params string[] allowedEnchantments)
		{
			PrefabName = prefabName;
			NaturalBiome = naturalBiome;
			Category = category;
			NaturalMaxQuality = naturalMaxQuality;
			AllowedForges = allowedForges;

			IdolPrefabName = idolPrefabName;
			UpgradeCost = upgradeCost;
			EnchantmentCost = enchantmentCost;
			ReplacementCost = replacementCost;

			AllowedEnchantments = Array.AsReadOnly((string[])allowedEnchantments.Clone());
		}
	}

	internal static class EquipmentDatabase
	{
		private static readonly LogManager log = new LogManager("Equipment Database", LogManager.LogLevel.Info);


		// Equipment definitions
		private static readonly Dictionary<string, EquipmentDefinition> definitions = new[]
		{
			// Black Forest - Weapons
			new EquipmentDefinition("SwordBronze", BiomeTier.BlackForest, EquipmentCategory.Weapon, 4, ForgeAccess.Both, "Upgrader1Weapon", 2, 1, 1, EnchantmentRegistry.FireSpecialization)

		}.ToDictionary(x => x.PrefabName, StringComparer.Ordinal);


		// Initialization
		public static int Count => definitions.Count;

		public static void Initialize()
		{
			foreach (EquipmentDefinition definition in definitions.Values)
			{
				ValidateDefinition(definition);
			}

			int enchantableCount = definitions.Values.Count(x => x.CanEnchant);
			int upgradeOnlyCount = Count - enchantableCount;

			log.Info($"Equipment database initialized. Registered equipment: {Count}.");
			log.Info($"Enchantable: {enchantableCount} | Upgrade-only: {upgradeOnlyCount}.");
		}


		// Equipment lookup
		public static bool TryGet(string prefabName, out EquipmentDefinition definition)
		{
			definition = null;

			if (string.IsNullOrEmpty(prefabName))
				return false;

			return definitions.TryGetValue(prefabName, out definition);
		}

		public static bool TryGetEquipmentDefinition(ItemDrop.ItemData item, out EquipmentDefinition definition)
		{
			definition = null;

			if (item == null || item.m_dropPrefab == null)
				return false;

			return TryGet(item.m_dropPrefab.name, out definition);
		}


		// Database validation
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
