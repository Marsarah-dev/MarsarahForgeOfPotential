
using System;
using System.Collections.Generic;

namespace MarsarahForgeOfPotential.Models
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
}
