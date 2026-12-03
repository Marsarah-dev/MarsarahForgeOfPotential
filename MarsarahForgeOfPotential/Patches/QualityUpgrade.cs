
using HarmonyLib;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential.Patches
{
	internal static class QualityUpgrade
	{
		private static readonly LogManager log = new LogManager("Quality Upgrade", LogManager.LogLevel.Info);


		// Native recipe modifications
		[HarmonyPatch(typeof(ObjectDB), "Awake")]
		private static class ObjectDB_Awake_Patch
		{
			[HarmonyPriority(Priority.Last)]
			private static void Postfix(ObjectDB __instance)
			{
				UpdateUpgradeRecipes(__instance);
			}
		}

		[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.CopyOtherDB))]
		private static class ObjectDB_CopyOtherDB_Patch
		{
			[HarmonyPriority(Priority.Last)]
			private static void Postfix(ObjectDB __instance)
			{
				UpdateUpgradeRecipes(__instance);
			}
		}


		// Equipment visibility
		[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
		private static class InventoryGui_AddRecipeToList_Patch
		{
			private static bool Prefix(Player player, Recipe recipe, ItemDrop.ItemData item)
			{
				if (player == null)
					return true;

				ForgeType forge = ForgeController.GetForgeType(player.GetCurrentCraftingStation());

				if (forge == ForgeType.None)
					return true;

				return IsEligibleRecipe(recipe, item, forge);
			}
		}


		// Final upgrade eligibility
		[HarmonyPatch(typeof(InventoryGui), "DoCrafting", typeof(Player))]
		private static class InventoryGui_DoCrafting_Patch
		{
			private static bool Prefix(Player player, Recipe ___m_craftRecipe, ItemDrop.ItemData ___m_craftUpgradeItem)
			{
				if (player == null)
					return true;

				ForgeType forge = ForgeController.GetForgeType(player.GetCurrentCraftingStation());

				if (forge == ForgeType.None)
					return true;

				if (!IsEligibleRecipe(___m_craftRecipe, ___m_craftUpgradeItem, forge))
				{
					log.Warn("Upgrade rejected: invalid equipment, quality or recipe.");
					return false;
				}

				return true;
			}
		}


		// Recipe configuration
		private static void UpdateUpgradeRecipes(ObjectDB objectDB)
		{
			if (objectDB == null)
				return;

			foreach (Recipe recipe in objectDB.m_recipes)
			{
				if (recipe == null || recipe.m_item == null)
					continue;

				if (!EquipmentDatabase.TryGet(recipe.m_item.gameObject.name, out EquipmentDefinition definition))
					continue;

				Piece.Requirement requirement = GetIdolRequirement(recipe);

				if (requirement == null)
				{
					log.Warn($"Could not find a unique idol requirement for {definition.PrefabName}.");
					continue;
				}

				ItemDrop idol = objectDB.GetItemPrefab(definition.IdolPrefabName)?.GetComponent<ItemDrop>();

				if (idol == null)
				{
					log.Warn($"Could not find idol prefab {definition.IdolPrefabName}.");
					continue;
				}

				requirement.m_resItem = idol;
				requirement.m_amount = definition.UpgradeCost;
				requirement.m_amountPerLevel = 0;

				idol.m_itemData.m_shared.m_upgradeChance = 1f;
				idol.m_itemData.m_shared.m_breakChance = 0f;

				log.Info($"Updated {recipe.name}: {definition.UpgradeCost} x {definition.IdolPrefabName} | Success chance: 100%.");
			}
		}

		private static Piece.Requirement GetIdolRequirement(Recipe recipe)
		{
			if (recipe == null || recipe.m_resources == null)
				return null;

			Piece.Requirement idolRequirement = null;

			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				if (requirement == null || !requirement.m_upgraderResource)
					continue;

				if (idolRequirement != null)
					return null;

				idolRequirement = requirement;
			}

			return idolRequirement;
		}

		private static bool IsEligibleRecipe(Recipe recipe, ItemDrop.ItemData item, ForgeType forge)
		{
			if (recipe == null || recipe.m_item == null || !recipe.m_enabled)
				return false;

			if (!CanShowUpgrade(item, forge))
				return false;

			if (recipe.m_item.gameObject.name != item.m_dropPrefab.name)
				return false;

			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return false;

			Piece.Requirement requirement = GetIdolRequirement(recipe);

			if (requirement == null || requirement.m_resItem == null)
				return false;

			return requirement.m_resItem.gameObject.name == definition.IdolPrefabName
				&& requirement.GetAmount(item.m_quality + 1) == definition.UpgradeCost
				&& requirement.m_resItem.m_itemData.m_shared.m_upgradeChance >= 1f;
		}


		// Quality and eligibility
		public static bool IsEnhanced(ItemDrop.ItemData item)
		{
			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return false;

			return item.m_quality > definition.NaturalMaxQuality;
		}

		public static bool CanShowUpgrade(ItemDrop.ItemData item, ForgeType forge)
		{
			ForgeValidationStatus status = ForgeController.ValidateEquipment(item, forge, out EquipmentDefinition definition);

			if (status != ForgeValidationStatus.Allowed)
				return false;

			return item.m_quality == definition.NaturalMaxQuality;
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

		public static ForgeValidationResult ValidateUpgrade(Player player, ItemDrop.ItemData item)
		{
			ForgeValidationStatus status = ForgeController.ValidatePlayerEquipment(player, item, out ForgeType forge, out int availableIdols);

			if (status != ForgeValidationStatus.Allowed)
				return new ForgeValidationResult(status);

			return ValidateUpgrade(item, forge, availableIdols);
		}
	}
}
