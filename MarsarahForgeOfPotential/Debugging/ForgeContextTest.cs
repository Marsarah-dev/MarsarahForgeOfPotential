
using System;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Database;
using MarsarahForgeOfPotential.Patches;

namespace MarsarahForgeOfPotential.Debugging
{
	internal static class ForgeContextTest
	{
		private static readonly LogManager log = new LogManager("Forge Context Test", LogManager.LogLevel.Info);

		public static void Run(Player player)
		{
			if (player == null || player.GetInventory() == null)
				return;

			log.Info("=== FORGE CONTEXT TEST START ===", header: true);

			try
			{
				CraftingStation station = player.GetCurrentCraftingStation();
				ForgeType forge = ForgeController.GetCurrentForge(player);

				log.Info($"Active station: {station?.name ?? "None"}");
				log.Info($"Detected Forge type: {forge}");
				log.Info($"World level: {Game.m_worldLevel}");

				int equipmentCount = 0;

				foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems())
				{
					if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
						continue;

					equipmentCount++;

					log.Info($"Equipment: {definition.PrefabName}");
					log.Info($"   Current quality: {item.m_quality}");
					log.Info($"   Natural maximum: {definition.NaturalMaxQuality}");
					log.Info($"   Enhanced maximum: {definition.EnhancedMaxQuality}");
					log.Info($"   Inventory position: {item.m_gridPos.x}, {item.m_gridPos.y}");
					log.Info($"   Equipped: {item.m_equipped}");

					int availableIdols = ForgeController.CountAvailableIdols(player, definition);

					log.Info($"   Required idol: {definition.IdolPrefabName}");
					log.Info($"   Available idols: {availableIdols}");

					log.Info($"   Visible in Upgrade tab: {EquipmentValidator.CanShowUpgrade(item, forge)}");
					log.Info($"   Visible in Enchant tab: {EquipmentValidator.CanShowEnchantment(item, forge)}");

					ForgeValidationResult upgrade = ForgeController.ValidateUpgrade(player, item);

					log.Info($"   Upgrade validation: {upgrade.Status}");
					log.Info($"   Upgrade idol cost: {upgrade.IdolCost}");

					foreach (string enchantmentId in definition.AllowedEnchantments)
					{
						ForgeValidationResult enchantment = ForgeController.ValidateEnchantment(player, item, enchantmentId);

						log.Info($"   Enchantment: {enchantmentId}");
						log.Info($"      Validation: {enchantment.Status}");
						log.Info($"      Idol cost: {enchantment.IdolCost}");
					}
				}

				log.Info($"Registered equipment found in inventory: {equipmentCount}");
			}
			catch (Exception ex)
			{
				log.Error($"Forge context test failed: {ex}");
			}
			finally
			{
				log.Info("=== FORGE CONTEXT TEST END ===", footer: true);
			}
		}
	}
}
