
using System;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Registry;

namespace MarsarahForgeOfPotential.Debugging
{
	internal static class EquipmentValidationTest
	{
		private static readonly LogManager log = new LogManager("Equipment Validation Test", LogManager.LogLevel.Info);

		private const string TestEquipment = "SwordBronze";

		public static void Run()
		{
			log.Info("=== EQUIPMENT VALIDATION TEST START ===", header: true);

			try
			{
				TestValidation();

				log.Info("ALL EQUIPMENT VALIDATION TESTS PASSED.");
			}
			catch (Exception ex)
			{
				log.Error($"Equipment validation test failed: {ex}");
			}
			finally
			{
				log.Info("=== EQUIPMENT VALIDATION TEST END ===", footer: true);
			}
		}

		private static void TestValidation()
		{
			if (ObjectDB.instance == null)
				throw new InvalidOperationException("ObjectDB is unavailable.");

			var prefab = ObjectDB.instance.GetItemPrefab(TestEquipment);

			if (prefab == null)
				throw new InvalidOperationException($"Could not find prefab {TestEquipment}.");

			ItemDrop itemDrop = prefab.GetComponent<ItemDrop>();

			if (itemDrop == null)
				throw new InvalidOperationException($"Prefab {TestEquipment} has no ItemDrop component.");

			ItemDrop.ItemData item = itemDrop.m_itemData.Clone();
			item.m_dropPrefab = prefab;

			ItemDataManager.RemoveEnchantment(item);

			Require(ItemDataManager.TryGetEquipmentDefinition(item, out EquipmentDefinition definition), "Equipment registry lookup");

			// Invalid equipment and stations
			Expect(EquipmentValidator.ValidateUpgrade(null, ForgeType.Original, true, 2), ForgeValidationStatus.InvalidItem, "Null item rejected");

			item.m_quality = definition.NaturalMaxQuality;

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.None, true, 2), ForgeValidationStatus.InvalidForge, "Non-FOP station rejected");

			// Below natural maximum
			for (int quality = 1; quality < definition.NaturalMaxQuality; quality++)
			{
				item.m_quality = quality;

				Require(!EquipmentValidator.CanShowUpgrade(item, ForgeType.Original), $"Q{quality} hidden in Upgrade tab");
				Require(!EquipmentValidator.CanShowEnchantment(item, ForgeType.Original), $"Q{quality} hidden in Enchant tab");

				Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 2), ForgeValidationStatus.BelowNaturalMaximum, $"Q{quality} upgrade rejected");
				Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, EnchantmentRegistry.FireSpecialization, 1), ForgeValidationStatus.NotEnhanced, $"Q{quality} enchantment rejected");
			}

			// Natural maximum
			item.m_quality = definition.NaturalMaxQuality;

			Require(EquipmentValidator.CanShowUpgrade(item, ForgeType.Original), "Q4 visible in Upgrade tab");
			Require(!EquipmentValidator.CanShowEnchantment(item, ForgeType.Original), "Q4 hidden in Enchant tab");

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, false, 2), ForgeValidationStatus.ProgressionLocked, "Locked natural maximum rejected");

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 0), ForgeValidationStatus.InsufficientIdols, "Upgrade with zero idols rejected");
			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 1), ForgeValidationStatus.InsufficientIdols, "Upgrade with one idol rejected");

			ForgeValidationResult validUpgrade = EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 2);

			Expect(validUpgrade, ForgeValidationStatus.Allowed, "Q4 upgrade with two idols allowed");
			Require(validUpgrade.IdolCost == 2, "Correct upgrade idol cost");

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 10), ForgeValidationStatus.Allowed, "Upgrade with surplus idols allowed");
			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Lesser, true, 2), ForgeValidationStatus.Allowed, "LFOP Bronze Sword upgrade permitted");

			Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, EnchantmentRegistry.FireSpecialization, 1), ForgeValidationStatus.NotEnhanced, "Q4 enchantment rejected");

			Require(item.m_quality == definition.NaturalMaxQuality, "Upgrade validation does not modify quality");

			// Enhanced quality
			item.m_quality = definition.EnhancedMaxQuality;

			Require(!EquipmentValidator.CanShowUpgrade(item, ForgeType.Original), "Q5 hidden in Upgrade tab");
			Require(EquipmentValidator.CanShowEnchantment(item, ForgeType.Original), "Q5 visible in Enchant tab");

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 10), ForgeValidationStatus.AlreadyEnhanced, "Repeated quality upgrade rejected");

			Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, "invalid_test_enchantment", 1), ForgeValidationStatus.InvalidEnchantment, "Unknown enchantment rejected");

			Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, EnchantmentRegistry.FireSpecialization, 0), ForgeValidationStatus.InsufficientIdols, "Enchantment without idols rejected");

			ForgeValidationResult validEnchantment = EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, EnchantmentRegistry.FireSpecialization, 1);

			Expect(validEnchantment, ForgeValidationStatus.Allowed, "Q5 enchantment with one idol allowed");
			Require(validEnchantment.IdolCost == 1, "Correct enchantment idol cost");
			Require(!ItemDataManager.HasEnchantment(item), "Enchantment validation does not modify item data");

			Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Lesser, EnchantmentRegistry.FireSpecialization, 1), ForgeValidationStatus.Allowed, "LFOP Bronze Sword enchantment permitted");

			Require(ItemDataManager.SetEnchantment(item, EnchantmentRegistry.FireSpecialization), "Test enchantment assigned");

			Require(EquipmentValidator.CanShowEnchantment(item, ForgeType.Original), "Already enchanted equipment remains visible");

			Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, EnchantmentRegistry.FireSpecialization, 10), ForgeValidationStatus.AlreadyEnchanted, "Identical enchantment rejected");

			// Invalid quality values
			item.m_quality = definition.EnhancedMaxQuality + 1;

			Require(!EquipmentValidator.CanShowUpgrade(item, ForgeType.Original), "Q6 hidden in Upgrade tab");
			Require(!EquipmentValidator.CanShowEnchantment(item, ForgeType.Original), "Q6 hidden in Enchant tab");

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 10), ForgeValidationStatus.InvalidQuality, "Q6 upgrade rejected");
			Expect(EquipmentValidator.ValidateEnchantment(item, ForgeType.Original, EnchantmentRegistry.FireSpecialization, 10), ForgeValidationStatus.InvalidQuality, "Q6 enchantment rejected");

			item.m_quality = 0;

			Expect(EquipmentValidator.ValidateUpgrade(item, ForgeType.Original, true, 2), ForgeValidationStatus.InvalidQuality, "Q0 upgrade rejected");

			// Unsupported equipment
			var unsupportedPrefab = ObjectDB.instance.GetItemPrefab("Wood");

			if (unsupportedPrefab == null)
				throw new InvalidOperationException("Could not find Wood prefab.");

			ItemDrop.ItemData unsupported = unsupportedPrefab.GetComponent<ItemDrop>().m_itemData.Clone();
			unsupported.m_dropPrefab = unsupportedPrefab;

			Expect(EquipmentValidator.ValidateUpgrade(unsupported, ForgeType.Original, true, 2), ForgeValidationStatus.UnsupportedEquipment, "Unregistered item rejected");

			Require(!EquipmentValidator.CanShowUpgrade(unsupported, ForgeType.Original), "Unregistered item hidden");
		}

		private static void Expect(ForgeValidationResult result, ForgeValidationStatus expected, string description)
		{
			Require(result.Status == expected, $"{description} | Expected: {expected} | Actual: {result.Status}");
		}

		private static void Require(bool condition, string description)
		{
			if (!condition)
				throw new InvalidOperationException(description);

			log.Info($"PASS: {description}");
		}
	}
}
