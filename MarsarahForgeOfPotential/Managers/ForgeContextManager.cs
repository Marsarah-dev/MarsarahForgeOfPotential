
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential.Managers
{
	internal static class ForgeContextManager
	{
		private const string OriginalForgePrefab = "UpgradeStation";

		public static ForgeType GetForgeType(CraftingStation station)
		{
			if (station == null || !station.m_upgrader)
				return ForgeType.None;

			string prefabName = Utils.GetPrefabName(station.gameObject);

			if (prefabName == OriginalForgePrefab)
				return ForgeType.Original;

			return ForgeType.None;
		}

		public static ForgeType GetCurrentForge(Player player)
		{
			if (player == null)
				return ForgeType.None;

			CraftingStation station = player.GetCurrentCraftingStation();

			if (station == null || !station.InUseDistance(player))
				return ForgeType.None;

			return GetForgeType(station);
		}

		public static bool IsEligibleIdol(ItemDrop.ItemData item, EquipmentDefinition definition)
		{
			if (item == null || definition == null || item.m_dropPrefab == null || item.m_stack <= 0)
				return false;

			if (item.m_dropPrefab.name != definition.IdolPrefabName)
				return false;

			return item.m_worldLevel >= Game.m_worldLevel;
		}

		public static int CountAvailableIdols(Player player, EquipmentDefinition definition)
		{
			if (player == null || definition == null)
				return 0;

			Inventory inventory = player.GetInventory();

			if (inventory == null)
				return 0;

			int count = 0;

			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				if (IsEligibleIdol(item, definition))
					count += item.m_stack;
			}

			return count;
		}

		public static ForgeValidationResult ValidateUpgrade(Player player, ItemDrop.ItemData item)
		{
			if (player == null)
				return new ForgeValidationResult(ForgeValidationStatus.InvalidPlayer);

			if (item == null)
				return new ForgeValidationResult(ForgeValidationStatus.InvalidItem);

			Inventory inventory = player.GetInventory();

			if (inventory == null || !inventory.ContainsItem(item))
				return new ForgeValidationResult(ForgeValidationStatus.ItemNotInInventory);

			ForgeType forge = GetCurrentForge(player);

			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return new ForgeValidationResult(ForgeValidationStatus.UnsupportedEquipment);

			int availableIdols = CountAvailableIdols(player, definition);

			return EquipmentValidator.ValidateUpgrade(item, forge, availableIdols);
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

			ForgeType forge = GetCurrentForge(player);

			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return new ForgeValidationResult(ForgeValidationStatus.UnsupportedEquipment);

			int availableIdols = CountAvailableIdols(player, definition);

			return EquipmentValidator.ValidateEnchantment(item, forge, enchantmentId, availableIdols);
		}
	}
}
