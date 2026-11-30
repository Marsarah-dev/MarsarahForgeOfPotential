
using System.Linq;
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Registry;

namespace MarsarahForgeOfPotential.Managers
{
	internal static class EquipmentValidator
	{
		public static bool IsForgeAllowed(EquipmentDefinition definition, ForgeType forge)
		{
			if (definition == null)
				return false;

			switch (forge)
			{
				case ForgeType.Original:
					return true;

				case ForgeType.Lesser:
					return definition.AllowedForges == ForgeAccess.Both;

				default:
					return false;
			}
		}

		public static bool CanShowUpgrade(ItemDrop.ItemData item, ForgeType forge)
		{
			ForgeValidationStatus status = ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return false;

			return item.m_quality == definition.NaturalMaxQuality;
		}

		public static bool CanShowEnchantment(ItemDrop.ItemData item, ForgeType forge)
		{
			ForgeValidationStatus status = ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return false;

			return definition.CanEnchant && item.m_quality == definition.EnhancedMaxQuality;
		}

		public static ForgeValidationResult ValidateUpgrade(ItemDrop.ItemData item, ForgeType forge, bool naturalMaximumUnlocked, int availableIdols)
		{
			ForgeValidationStatus status = ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return new ForgeValidationResult(status);

			if (item.m_quality < definition.NaturalMaxQuality)
				return new ForgeValidationResult(ForgeValidationStatus.BelowNaturalMaximum, definition.UpgradeCost);

			if (item.m_quality == definition.EnhancedMaxQuality)
				return new ForgeValidationResult(ForgeValidationStatus.AlreadyEnhanced);

			if (!naturalMaximumUnlocked)
				return new ForgeValidationResult(ForgeValidationStatus.ProgressionLocked, definition.UpgradeCost);

			if (availableIdols < definition.UpgradeCost)
				return new ForgeValidationResult(ForgeValidationStatus.InsufficientIdols, definition.UpgradeCost);

			return new ForgeValidationResult(ForgeValidationStatus.Allowed, definition.UpgradeCost);
		}

		public static ForgeValidationResult ValidateEnchantment(ItemDrop.ItemData item, ForgeType forge, string enchantmentId, int availableIdols)
		{
			ForgeValidationStatus status = ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return new ForgeValidationResult(status);

			if (!definition.CanEnchant)
				return new ForgeValidationResult(ForgeValidationStatus.UpgradeOnly);

			if (item.m_quality != definition.EnhancedMaxQuality)
				return new ForgeValidationResult(ForgeValidationStatus.NotEnhanced);

			if (!EnchantmentRegistry.TryGet(enchantmentId, out _))
				return new ForgeValidationResult(ForgeValidationStatus.InvalidEnchantment);

			if (!definition.AllowedEnchantments.Contains(enchantmentId))
				return new ForgeValidationResult(ForgeValidationStatus.EnchantmentNotAllowed);

			string currentEnchantment = ItemDataManager.GetEnchantment(item);

			if (currentEnchantment == enchantmentId)
				return new ForgeValidationResult(ForgeValidationStatus.AlreadyEnchanted);

			int idolCost = currentEnchantment == null ? definition.EnchantmentCost.Value : definition.ReplacementCost.Value;

			if (availableIdols < idolCost)
				return new ForgeValidationResult(ForgeValidationStatus.InsufficientIdols, idolCost);

			return new ForgeValidationResult(ForgeValidationStatus.Allowed, idolCost);
		}

		private static ForgeValidationStatus ValidateEquipment(ItemDrop.ItemData item, ForgeType forge, out EquipmentDefinition definition)
		{
			definition = null;

			if (item == null || item.m_dropPrefab == null || item.m_shared == null)
				return ForgeValidationStatus.InvalidItem;

			if (!ItemDataManager.TryGetEquipmentDefinition(item, out definition))
				return ForgeValidationStatus.UnsupportedEquipment;

			if (forge != ForgeType.Original && forge != ForgeType.Lesser)
				return ForgeValidationStatus.InvalidForge;

			if (!IsForgeAllowed(definition, forge))
				return ForgeValidationStatus.ForgeNotAllowed;

			if (item.m_quality < 1 || item.m_quality > definition.EnhancedMaxQuality)
				return ForgeValidationStatus.InvalidQuality;

			return ForgeValidationStatus.Allowed;
		}
	}
}
