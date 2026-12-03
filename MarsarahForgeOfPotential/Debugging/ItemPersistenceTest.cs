
using System;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Registry;
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential.Debugging
{
	internal static class ItemPersistenceTest
	{
		private static readonly LogManager log = new LogManager("Item Persistence Test", LogManager.LogLevel.Info);

		private const string TestEquipment = "SwordBronze";
		private const string TestCustomDataKey = MarsarahForgeOfPotential.ModGUID + ".persistence_test";

		public static void Run()
		{
			log.Info("=== ITEM PERSISTENCE TEST START ===", header: true);

			try
			{
				TestPersistence();

				log.Info("ALL ITEM PERSISTENCE TESTS PASSED.");
			}
			catch (Exception ex)
			{
				log.Error($"Item persistence test failed: {ex}");
			}
			finally
			{
				log.Info("=== ITEM PERSISTENCE TEST END ===", footer: true);
			}
		}

		private static void TestPersistence()
		{
			if (ObjectDB.instance == null)
				throw new InvalidOperationException("ObjectDB is unavailable.");

			var prefab = ObjectDB.instance.GetItemPrefab(TestEquipment);

			if (prefab == null)
				throw new InvalidOperationException($"Could not find prefab {TestEquipment}.");

			ItemDrop itemDrop = prefab.GetComponent<ItemDrop>();

			if (itemDrop == null)
				throw new InvalidOperationException($"Prefab {TestEquipment} has no ItemDrop component.");

			ItemDrop.ItemData original = itemDrop.m_itemData.Clone();
			original.m_dropPrefab = prefab;

			Require(EquipmentDatabase.TryGetEquipmentDefinition(original, out EquipmentDefinition equipment), "Equipment registry lookup");

			int originalSharedMaxQuality = original.m_shared.m_maxQuality;

			original.m_quality = equipment.NaturalMaxQuality;
			original.m_durability = original.GetMaxDurability();
			original.m_stack = 1;

			ItemDataManager.RemoveEnchantment(original);

			Require(!ItemDataManager.IsEnhanced(original), "Natural maximum quality is not enhanced");
			Require(!ItemDataManager.HasEnchantment(original), "Unenchanted equipment detection");

			// Prepare an independent enhanced equipment instance.
			ItemDrop.ItemData enhanced = original.Clone();

			enhanced.m_quality = equipment.EnhancedMaxQuality;
			enhanced.m_durability = enhanced.GetMaxDurability();
			enhanced.m_gridPos = new Vector2i(2, 1);
			enhanced.m_equipped = true;
			enhanced.m_crafterID = 123L;
			enhanced.m_crafterName = "Persistence Test";
			enhanced.m_customData[TestCustomDataKey] = "preserve_me";

			Require(ItemDataManager.IsEnhanced(enhanced), "Enhanced quality detection");
			Require(ItemDataManager.SetEnchantment(enhanced, EnchantmentRegistry.FireSpecialization), "Enchantment assignment");
			Require(ItemDataManager.HasEnchantment(enhanced), "Enchanted equipment detection");
			Require(ItemDataManager.GetEnchantment(enhanced) == EnchantmentRegistry.FireSpecialization, "Stored enchantment identifier");
			Require(ItemDataManager.TryGetEnchantmentDefinition(enhanced, out _), "Enchantment registry lookup");

			// Verify that neither the original item nor the shared data changed.
			Require(original.m_quality == equipment.NaturalMaxQuality, "Original item quality preserved");
			Require(!ItemDataManager.HasEnchantment(original), "Original item remains unenchanted");
			Require(!original.m_customData.ContainsKey(TestCustomDataKey), "Independent custom data dictionaries");
			Require(enhanced.m_shared.m_maxQuality == originalSharedMaxQuality, "Shared maximum quality unchanged");

			// Verify that invalid assignments cannot overwrite valid enchantments.
			Require(!ItemDataManager.SetEnchantment(enhanced, "invalid_test_enchantment"), "Unknown enchantment rejected");
			Require(ItemDataManager.GetEnchantment(enhanced) == EnchantmentRegistry.FireSpecialization, "Existing enchantment preserved after rejection");

			// Serialize using Valheim's native item serialization.
			ZPackage package = new ZPackage();

			enhanced.Save(package);

			ZPackage loadedPackage = new ZPackage(package.GetArray());

			var (prefabHash, restored) = ItemDrop.ItemData.Load(loadedPackage, global::Version.c_ItemDataVersion);

			// Resolve prefab references, as the native inventory loader does.
			var restoredPrefab = ObjectDB.instance.GetItemPrefab(prefabHash);

			Require(restoredPrefab == prefab, "Serialized prefab identity preserved");

			restored.m_dropPrefab = restoredPrefab;
			restored.m_shared = restoredPrefab.GetComponent<ItemDrop>().m_itemData.m_shared;

			// Verify deserialized data.
			Require(restored.m_quality == enhanced.m_quality, "Serialized quality preserved");
			Require(Math.Abs(restored.m_durability - enhanced.m_durability) < 0.02f, "Serialized durability preserved");
			Require(restored.m_stack == enhanced.m_stack, "Serialized stack preserved");
			Require(restored.m_variant == enhanced.m_variant, "Serialized variant preserved");
			Require(restored.m_equipped == enhanced.m_equipped, "Serialized equipped flag preserved");
			Require(restored.m_gridPos.x == enhanced.m_gridPos.x && restored.m_gridPos.y == enhanced.m_gridPos.y, "Serialized inventory position preserved");
			Require(restored.m_crafterID == enhanced.m_crafterID, "Serialized crafter ID preserved");
			Require(restored.m_crafterName == enhanced.m_crafterName, "Serialized crafter name preserved");

			Require(ItemDataManager.IsEnhanced(restored), "Restored enhanced quality recognized");
			Require(ItemDataManager.GetEnchantment(restored) == EnchantmentRegistry.FireSpecialization, "Serialized enchantment preserved");
			Require(restored.m_customData.TryGetValue(TestCustomDataKey, out string customValue) && customValue == "preserve_me", "Unrelated custom data preserved");
			Require(ItemDataManager.TryGetEnchantmentDefinition(restored, out _), "Restored enchantment definition resolved");

			// Verify that removing the enchantment affects only this instance.
			Require(ItemDataManager.RemoveEnchantment(restored), "Enchantment removal");
			Require(!ItemDataManager.HasEnchantment(restored), "Removed enchantment no longer present");
			Require(restored.m_customData.ContainsKey(TestCustomDataKey), "Unrelated custom data survives removal");
			Require(ItemDataManager.HasEnchantment(enhanced), "Original enhanced instance remains enchanted");
			Require(restored.m_quality == equipment.EnhancedMaxQuality, "Quality unaffected by enchantment removal");
			Require(original.m_shared.m_maxQuality == originalSharedMaxQuality, "Shared prefab remains unchanged");

			log.Info($"Test equipment: {TestEquipment}");
			log.Info($"Natural maximum quality: {equipment.NaturalMaxQuality}");
			log.Info($"Restored quality: {restored.m_quality}");
			log.Info($"Restored durability: {restored.m_durability:F2}");
			log.Info($"Serialized package size: {package.GetArray().Length} bytes");
		}

		private static void Require(bool condition, string description)
		{
			if (!condition)
				throw new InvalidOperationException(description);

			log.Info($"PASS: {description}");
		}
	}
}
