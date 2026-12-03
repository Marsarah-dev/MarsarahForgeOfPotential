
using System.Linq;
using MarsarahForgeOfPotential.Database;
using MarsarahForgeOfPotential.Patches;

namespace MarsarahForgeOfPotential.Managers
{
	internal static class EquipmentValidator
	{
		public static bool CanShowUpgrade(ItemDrop.ItemData item, ForgeType forge)
		{
			ForgeValidationStatus status = ForgeController.ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return false;

			return item.m_quality == definition.NaturalMaxQuality;
		}

		public static bool CanShowEnchantment(ItemDrop.ItemData item, ForgeType forge)
		{
			ForgeValidationStatus status = ForgeController.ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return false;

			return definition.CanEnchant && item.m_quality == definition.EnhancedMaxQuality;
		}

		public static ForgeValidationResult ValidateUpgrade(ItemDrop.ItemData item, ForgeType forge, int availableIdols)
		{
			ForgeValidationStatus status = ForgeController.ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return new ForgeValidationResult(status);

			if (item.m_quality < definition.NaturalMaxQuality)
				return new ForgeValidationResult(ForgeValidationStatus.BelowNaturalMaximum, definition.UpgradeCost);

			if (item.m_quality == definition.EnhancedMaxQuality)
				return new ForgeValidationResult(ForgeValidationStatus.AlreadyEnhanced);

			if (availableIdols < definition.UpgradeCost)
				return new ForgeValidationResult(ForgeValidationStatus.InsufficientIdols, definition.UpgradeCost);

			return new ForgeValidationResult(ForgeValidationStatus.Allowed, definition.UpgradeCost);
		}

		public static ForgeValidationResult ValidateEnchantment(ItemDrop.ItemData item, ForgeType forge, string enchantmentId, int availableIdols)
		{
			ForgeValidationStatus status = ForgeController.ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return new ForgeValidationResult(status);

			if (!definition.CanEnchant)
				return new ForgeValidationResult(ForgeValidationStatus.UpgradeOnly);

			if (item.m_quality != definition.EnhancedMaxQuality)
				return new ForgeValidationResult(ForgeValidationStatus.NotEnhanced);

			if (!EnchantmentDatabase.TryGet(enchantmentId, out _))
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
	}
}
