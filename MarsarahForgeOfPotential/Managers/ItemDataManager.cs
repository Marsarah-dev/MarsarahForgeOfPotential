
using System.Collections.Generic;
using System.Linq;
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Registry;

namespace MarsarahForgeOfPotential.Managers
{
	internal static class ItemDataManager
	{
		private static readonly LogManager log = new LogManager("Item Data Manager", LogManager.LogLevel.Info);

		internal const string EnchantmentKey = MarsarahForgeOfPotential.ModGUID + ".enchantment";

		public static bool TryGetEquipmentDefinition(ItemDrop.ItemData item, out EquipmentDefinition definition)
		{
			definition = null;

			if (item == null || item.m_dropPrefab == null)
				return false;

			return EquipmentRegistry.TryGet(item.m_dropPrefab.name, out definition);
		}

		public static bool IsEnhanced(ItemDrop.ItemData item)
		{
			if (!TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return false;

			return item.m_quality > definition.NaturalMaxQuality;
		}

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

			if (!TryGetEquipmentDefinition(item, out EquipmentDefinition equipment))
				return false;

			string enchantmentId = GetEnchantment(item);

			if (enchantmentId == null || !equipment.AllowedEnchantments.Contains(enchantmentId))
				return false;

			return EnchantmentRegistry.TryGet(enchantmentId, out definition);
		}

		public static bool SetEnchantment(ItemDrop.ItemData item, string enchantmentId)
		{
			if (!TryGetEquipmentDefinition(item, out EquipmentDefinition equipment))
				return false;

			if (string.IsNullOrEmpty(enchantmentId) || !EnchantmentRegistry.TryGet(enchantmentId, out _))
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
