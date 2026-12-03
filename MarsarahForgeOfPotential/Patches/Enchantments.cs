
using System.Collections.Generic;
using System.Linq;
using MarsarahForgeOfPotential.Database;
using MarsarahForgeOfPotential.Managers;

namespace MarsarahForgeOfPotential.Patches
{
	internal static class Enchantments
	{
		private static readonly LogManager log = new LogManager("Enchantments", LogManager.LogLevel.Info);

		internal const string EnchantmentKey = MarsarahForgeOfPotential.ModGUID + ".enchantment";


		// Enchantment eligibility
		public static bool CanShowEnchantment(ItemDrop.ItemData item, ForgeType forge)
		{
			ForgeValidationStatus status = ForgeController.ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return false;

			return definition.CanEnchant && item.m_quality == definition.EnhancedMaxQuality;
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

			string currentEnchantment = GetEnchantment(item);

			if (currentEnchantment == enchantmentId)
				return new ForgeValidationResult(ForgeValidationStatus.AlreadyEnchanted);

			int idolCost = currentEnchantment == null ? definition.EnchantmentCost.Value : definition.ReplacementCost.Value;

			if (availableIdols < idolCost)
				return new ForgeValidationResult(ForgeValidationStatus.InsufficientIdols, idolCost);

			return new ForgeValidationResult(ForgeValidationStatus.Allowed, idolCost);
		}

		public static ForgeValidationResult ValidateEnchantment(Player player, ItemDrop.ItemData item, string enchantmentId)
		{
			if (player == null)
				return new ForgeValidationResult(ForgeValidationStatus.InvalidPlayer);

			if (item == null)
				return new ForgeValidationResult(ForgeValidationStatus.InvalidItem);

			Inventory inventory = player.GetInventory();

			if (inventory == null || !inventory.ContainsItem(item))
				return new ForgeValidationResult(ForgeValidationStatus.ItemNotInInventory);

			ForgeType forge = ForgeController.GetCurrentForge(player);

			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return new ForgeValidationResult(ForgeValidationStatus.UnsupportedEquipment);

			int availableIdols = ForgeController.CountAvailableIdols(player, definition);

			return ValidateEnchantment(item, forge, enchantmentId, availableIdols);
		}


		// Enchantment lookup
		public static string GetEnchantment(ItemDrop.ItemData item)
		{
			if (item == null || item.m_customData == null)
				return null;

			if (!item.m_customData.TryGetValue(EnchantmentKey, out string enchantmentId))
				return null;

			return string.IsNullOrEmpty(enchantmentId) ? null : enchantmentId;
		}

		public static bool HasEnchantment(ItemDrop.ItemData item)
		{
			return GetEnchantment(item) != null;
		}

		public static bool TryGetEnchantmentDefinition(ItemDrop.ItemData item, out EnchantmentDefinition definition)
		{
			definition = null;

			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition equipment))
				return false;

			string enchantmentId = GetEnchantment(item);

			if (enchantmentId == null || !equipment.AllowedEnchantments.Contains(enchantmentId))
				return false;

			return EnchantmentDatabase.TryGet(enchantmentId, out definition);
		}


		// Enchantment persistence
		public static bool SetEnchantment(ItemDrop.ItemData item, string enchantmentId)
		{
			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition equipment))
				return false;

			if (string.IsNullOrEmpty(enchantmentId) || !EnchantmentDatabase.TryGet(enchantmentId, out _))
			{
				log.Warn($"Cannot assign unknown enchantment '{enchantmentId}' to {equipment.PrefabName}.");
				return false;
			}

			if (!equipment.AllowedEnchantments.Contains(enchantmentId))
			{
				log.Warn($"Enchantment '{enchantmentId}' is not permitted for {equipment.PrefabName}.");
				return false;
			}

			if (item.m_customData == null)
				item.m_customData = new Dictionary<string, string>();

			string previousEnchantment = GetEnchantment(item);

			item.m_customData[EnchantmentKey] = enchantmentId;

			log.Info($"Enchantment assigned to {equipment.PrefabName}: {previousEnchantment ?? "None"} -> {enchantmentId}.");

			return true;
		}

		public static bool RemoveEnchantment(ItemDrop.ItemData item)
		{
			if (item == null || item.m_customData == null)
				return false;

			if (!item.m_customData.Remove(EnchantmentKey))
				return false;

			log.Info($"Enchantment removed from {item.m_dropPrefab?.name ?? "Unknown"}.");

			return true;
		}
	}
}
