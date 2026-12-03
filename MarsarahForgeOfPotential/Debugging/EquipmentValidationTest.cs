
using System;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Database;
using MarsarahForgeOfPotential.Patches;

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

			Enchantments.RemoveEnchantment(item);

			Require(EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition), "Equipment database lookup");


			// Native recipe configuration
			Recipe recipe = ObjectDB.instance.m_recipes.Find(r => r != null && r.m_item != null && r.m_item.gameObject.name == TestEquipment);

			Require(recipe != null, "Native equipment recipe found");
			Require(recipe.m_resources != null, "Native recipe requirements found");

			Piece.Requirement[] idolRequirements = Array.FindAll(recipe.m_resources, r => r != null && r.m_upgraderResource);

			Require(idolRequirements.Length == 1, "Exactly one idol requirement");

			Piece.Requirement idolRequirement = idolRequirements[0];

			Require(idolRequirement.m_resItem != null, "Idol resource assigned");
			Require(idolRequirement.m_resItem.gameObject.name == definition.IdolPrefabName, "Correct native idol type");
			Require(idolRequirement.GetAmount(definition.EnhancedMaxQuality) == definition.UpgradeCost, "Correct native idol cost");
			Require(idolRequirement.m_resItem.m_itemData.m_shared.m_upgradeChance == 1f, "Guaranteed upgrade success");
			Require(idolRequirement.m_resItem.m_itemData.m_shared.m_breakChance == 0f, "Equipment destruction disabled");
			Require(item.m_shared.m_maxQuality == definition.NaturalMaxQuality, "Native maximum quality preserved");


			// Invalid equipment and stations
			Require(!QualityUpgrade.IsEligibleRecipe(recipe, null, ForgeType.Original), "Null equipment rejected");

			item.m_quality = definition.NaturalMaxQuality;

			Require(!QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.None), "Non-FOP station rejected");


			// Below natural maximum
			for (int quality = 1; quality < definition.NaturalMaxQuality; quality++)
			{
				item.m_quality = quality;

				Require(!QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.Original), $"Q{quality} upgrade rejected");
				Require(!Enchantments.CanShowEnchantment(item, ForgeType.Original), $"Q{quality} hidden in Enchant tab");

				Expect(Enchantments.ValidateEnchantment(item, ForgeType.Original, EnchantmentDatabase.FireSpecialization, 1), ForgeValidationStatus.NotEnhanced, $"Q{quality} enchantment rejected");
			}


			// Natural maximum
			item.m_quality = definition.NaturalMaxQuality;

			Require(QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.Original), "Natural maximum quality upgrade permitted");
			Require(QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.Lesser), "LFOP upgrade eligibility permitted");
			Require(!Enchantments.CanShowEnchantment(item, ForgeType.Original), "Unenhanced equipment hidden in Enchant tab");

			Expect(Enchantments.ValidateEnchantment(item, ForgeType.Original, EnchantmentDatabase.FireSpecialization, 1), ForgeValidationStatus.NotEnhanced, "Unenhanced equipment enchantment rejected");


			// Enhanced quality
			item.m_quality = definition.EnhancedMaxQuality;

			Require(!QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.Original), "Repeated quality upgrade rejected");
			Require(Enchantments.CanShowEnchantment(item, ForgeType.Original), "Enhanced equipment visible in Enchant tab");

			Expect(Enchantments.ValidateEnchantment(item, ForgeType.Original, "invalid_test_enchantment", 1), ForgeValidationStatus.InvalidEnchantment, "Unknown enchantment rejected");

			Expect(Enchantments.ValidateEnchantment(item, ForgeType.Original, EnchantmentDatabase.FireSpecialization, 0), ForgeValidationStatus.InsufficientIdols, "Enchantment without idols rejected");

			ForgeValidationResult validEnchantment = Enchantments.ValidateEnchantment(item, ForgeType.Original, EnchantmentDatabase.FireSpecialization, definition.EnchantmentCost.Value);

			Expect(validEnchantment, ForgeValidationStatus.Allowed, "Enchantment with sufficient idols allowed");
			Require(validEnchantment.IdolCost == definition.EnchantmentCost.Value, "Correct enchantment idol cost");
			Require(!Enchantments.HasEnchantment(item), "Enchantment validation does not modify item data");

			Expect(Enchantments.ValidateEnchantment(item, ForgeType.Lesser, EnchantmentDatabase.FireSpecialization, definition.EnchantmentCost.Value), ForgeValidationStatus.Allowed, "LFOP enchantment permitted");

			Require(Enchantments.SetEnchantment(item, EnchantmentDatabase.FireSpecialization), "Test enchantment assigned");
			Require(Enchantments.CanShowEnchantment(item, ForgeType.Original), "Already enchanted equipment remains visible");

			Expect(Enchantments.ValidateEnchantment(item, ForgeType.Original, EnchantmentDatabase.FireSpecialization, 10), ForgeValidationStatus.AlreadyEnchanted, "Identical enchantment rejected");


			// Invalid quality values
			item.m_quality = definition.EnhancedMaxQuality + 1;

			Require(!QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.Original), "Excessive quality upgrade rejected");
			Require(!Enchantments.CanShowEnchantment(item, ForgeType.Original), "Invalid quality hidden in Enchant tab");

			Expect(Enchantments.ValidateEnchantment(item, ForgeType.Original, EnchantmentDatabase.FireSpecialization, 10), ForgeValidationStatus.InvalidQuality, "Invalid quality enchantment rejected");

			item.m_quality = 0;

			Require(!QualityUpgrade.IsEligibleRecipe(recipe, item, ForgeType.Original), "Zero quality upgrade rejected");


			// Unsupported equipment
			var unsupportedPrefab = ObjectDB.instance.GetItemPrefab("Wood");

			if (unsupportedPrefab == null)
				throw new InvalidOperationException("Could not find Wood prefab.");

			ItemDrop.ItemData unsupported = unsupportedPrefab.GetComponent<ItemDrop>().m_itemData.Clone();
			unsupported.m_dropPrefab = unsupportedPrefab;

			Require(!QualityUpgrade.IsEligibleRecipe(recipe, unsupported, ForgeType.Original), "Unsupported equipment upgrade rejected");

			Expect(Enchantments.ValidateEnchantment(unsupported, ForgeType.Original, EnchantmentDatabase.FireSpecialization, 10), ForgeValidationStatus.UnsupportedEquipment, "Unsupported equipment enchantment rejected");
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
