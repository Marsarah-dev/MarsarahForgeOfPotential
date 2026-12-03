
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential.Patches
{
	internal class QualityUpgrade
	{
		private static readonly LogManager log = new LogManager("Quality Upgrade", LogManager.LogLevel.Info);

		private static readonly MethodInfo InventoryChangedMethod = AccessTools.Method(typeof(Inventory), "Changed", new[] { typeof(bool), typeof(bool) });
		private static readonly MethodInfo UpdateCraftingPanelMethod = AccessTools.Method(typeof(InventoryGui), "UpdateCraftingPanel", new[] { typeof(bool) });
		private static readonly MethodInfo SetActiveGroupMethod = AccessTools.Method(typeof(InventoryGui), "SetActiveGroup", new[] { typeof(int), typeof(bool) });
		private static readonly MethodInfo SetupEquipmentMethod = AccessTools.Method(typeof(Humanoid), "SetupEquipment", Type.EmptyTypes);

		private static ItemDrop.ItemData pendingItem;
		private static CraftingStation pendingStation;


		[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
		private static class InventoryGui_AddRecipeToList_Patch
		{
			private static bool Prefix(Player player, Recipe recipe, ItemDrop.ItemData item, ref bool canCraft)
			{
				if (player == null)
					return true;

				ForgeType forge = ForgeController.GetForgeType(player.GetCurrentCraftingStation());

				if (forge != ForgeType.Original)
					return true;

				if (!MatchesRecipe(recipe, item))
					return false;

				if (!CanShowUpgrade(item, forge))
					return false;

				canCraft = ValidateUpgrade(player, item).IsAllowed;

				return true;
			}
		}


		[HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
		private static class InventoryGui_OnCraftPressed_Patch
		{
			private static bool Prefix(InventoryGui __instance, ref Recipe ___m_craftRecipe, ref ItemDrop.ItemData ___m_craftUpgradeItem, ref int ___m_craftVariant, ref bool ___m_multiCrafting, ref bool ___m_touchMultiCrafting, ref float ___m_craftTimer)
			{
				Player player = Player.m_localPlayer;

				if (player == null)
					return true;

				CraftingStation station = player.GetCurrentCraftingStation();

				if (ForgeController.GetForgeType(station) != ForgeType.Original)
				{
					ClearPendingUpgrade();
					return true;
				}

				if (___m_craftTimer >= 0f)
					return false;

				ClearPendingUpgrade();

				try
				{
					object selection = Traverse.Create(__instance).Field("m_selectedRecipe").GetValue();

					Recipe recipe = Traverse.Create(selection).Property("Recipe").GetValue<Recipe>();
					ItemDrop.ItemData item = Traverse.Create(selection).Property("ItemData").GetValue<ItemDrop.ItemData>();

					if (!ValidateRequest(player, recipe, item))
						return false;

					SetActiveGroupMethod?.Invoke(__instance, new object[] { 3, true });

					___m_craftRecipe = recipe;
					___m_craftUpgradeItem = item;
					___m_craftVariant = item.m_variant;
					___m_multiCrafting = false;
					___m_touchMultiCrafting = false;

					if (__instance.CraftingVibration != null)
						UnityEngine.Object.Instantiate(__instance.CraftingVibration);

					station.m_craftItemEffects.Create(player.transform.position, Quaternion.identity);

					pendingItem = item;
					pendingStation = station;

					___m_craftTimer = 0f;

					log.Info($"Upgrade started: {item.m_dropPrefab.name} Q{item.m_quality} -> Q{item.m_quality + 1}.");
				}
				catch (Exception ex)
				{
					ClearPendingUpgrade();
					___m_craftTimer = -1f;

					log.Error($"Could not start equipment upgrade: {ex}");
				}

				return false;
			}
		}


		[HarmonyPatch(typeof(InventoryGui), "DoCrafting", typeof(Player))]
		private static class InventoryGui_DoCrafting_Patch
		{
			[HarmonyPriority(Priority.Last)]
			private static bool Prefix(InventoryGui __instance, Player player, Recipe ___m_craftRecipe, ItemDrop.ItemData ___m_craftUpgradeItem)
			{
				CraftingStation station = player?.GetCurrentCraftingStation();

				bool isOriginalForge = ForgeController.GetForgeType(station) == ForgeType.Original;

				if (!isOriginalForge && pendingItem == null)
				{
					// Preserve the natural maximum at ordinary crafting stations.
					if ((station == null || !station.m_upgrader) && EquipmentDatabase.TryGetEquipmentDefinition(___m_craftUpgradeItem, out EquipmentDefinition equipment))
					{
						if (___m_craftUpgradeItem.m_quality >= equipment.NaturalMaxQuality)
							return false;
					}

					return true;
				}

				ItemDrop.ItemData expectedItem = pendingItem;
				CraftingStation expectedStation = pendingStation;

				ClearPendingUpgrade();

				try
				{
					if (!isOriginalForge || station != expectedStation || expectedItem == null || !ReferenceEquals(expectedItem, ___m_craftUpgradeItem))
					{
						log.Info("Upgrade cancelled because the crafting context changed.");
						return false;
					}

					if (!ValidateRequest(player, ___m_craftRecipe, expectedItem))
						return false;

					if (TryUpgrade(player, expectedItem, station))
						RefreshAfterUpgrade(__instance, player, expectedItem, station);
				}
				catch (Exception ex)
				{
					log.Error($"Equipment upgrade failed: {ex}");
				}

				// Never fall back to vanilla FOP RNG.
				return false;
			}
		}


		[HarmonyPatch]
		private static class InventoryGui_CancelUpgrade_Patch
		{
			private static IEnumerable<MethodBase> TargetMethods()
			{
				yield return AccessTools.Method(typeof(InventoryGui), "OnCraftCancelPressed");
				yield return AccessTools.Method(typeof(InventoryGui), nameof(InventoryGui.Hide));
			}

			private static void Postfix()
			{
				if (pendingItem != null)
				{
					ClearPendingUpgrade();

					log.Info("Pending equipment upgrade cancelled.");
				}
			}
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

			return ValidateUpgrade(item, forge, availableIdols);
		}

		private static void ClearPendingUpgrade()
		{
			pendingItem = null;
			pendingStation = null;
		}

		private static bool MatchesRecipe(Recipe recipe, ItemDrop.ItemData item)
		{
			if (recipe == null || recipe.m_item == null || item == null || item.m_dropPrefab == null)
				return false;

			return recipe.m_enabled && recipe.m_item.gameObject.name == item.m_dropPrefab.name;
		}

		private static bool ValidateRequest(Player player, Recipe recipe, ItemDrop.ItemData item)
		{
			if (player == null || player != Player.m_localPlayer || player.IsDead())
				return false;

			if (!MatchesRecipe(recipe, item) || item.m_stack != 1)
			{
				log.Info("Upgrade rejected: invalid equipment or recipe.");
				return false;
			}

			ForgeValidationResult validation = QualityUpgrade.ValidateUpgrade(player, item);

			if (!validation.IsAllowed)
			{
				log.Info($"Upgrade rejected: {item.m_dropPrefab.name} | Reason: {validation.Status}.");

				if (validation.Status == ForgeValidationStatus.InsufficientIdols)
					player.Message(MessageHud.MessageType.Center, $"Requires {validation.IdolCost} matching idols.");
				else
					player.Message(MessageHud.MessageType.Center, "This equipment cannot be upgraded.");

				return false;
			}

			CraftingStation station = player.GetCurrentCraftingStation();

			if (station == null || !station.CheckUsable(player, showMessage: true))
				return false;

			string dlc = item.m_shared.m_dlc;

			if (!string.IsNullOrEmpty(dlc) && !DLCMan.instance.IsDLCInstalled(dlc))
			{
				player.Message(MessageHud.MessageType.Center, "$msg_dlcrequired");
				return false;
			}

			if (InventoryChangedMethod == null)
			{
				log.Error("Could not resolve Inventory.Changed. Upgrade aborted.");
				return false;
			}

			return true;
		}

		private static bool TryUpgrade(Player player, ItemDrop.ItemData item, CraftingStation station)
		{
			ForgeValidationResult validation = QualityUpgrade.ValidateUpgrade(player, item);

			if (!validation.IsAllowed)
				return false;

			if (!EquipmentDatabase.TryGetEquipmentDefinition(item, out EquipmentDefinition definition))
				return false;

			Inventory inventory = player.GetInventory();
			List<ItemDrop.ItemData> items = inventory.GetAllItems();

			var consumptionPlan = new List<(ItemDrop.ItemData Item, int OriginalStack, int Amount)>();

			int remainingCost = validation.IdolCost;

			// Prepare the entire resource consumption plan before modifying anything.
			foreach (ItemDrop.ItemData resource in items)
			{
				if (!ForgeController.IsEligibleIdol(resource, definition))
					continue;

				int amount = Math.Min(resource.m_stack, remainingCost);

				consumptionPlan.Add((resource, resource.m_stack, amount));

				remainingCost -= amount;

				if (remainingCost == 0)
					break;
			}

			if (remainingCost != 0)
			{
				log.Warn("Could not prepare the complete idol consumption plan.");
				return false;
			}

			int originalQuality = item.m_quality;
			float originalDurability = item.m_durability;
			bool originalCheated = item.m_cheated;

			int targetQuality = definition.EnhancedMaxQuality;
			float targetDurability = item.GetMaxDurability(targetQuality);

			bool cheated = originalCheated;

			if (!PlayerProfile.s_bypassCheatChecks)
			{
				foreach (var entry in consumptionPlan)
				{
					if (entry.Item.m_cheated)
						cheated = true;
				}

				ZDO stationZdo = station.GetComponent<ZNetView>()?.GetZDO();

				if (stationZdo != null && stationZdo.GetInt(ZDOVars.s_cheated) == 2)
					cheated = true;

				if (player.NoCostCheat())
					cheated = true;
			}

			List<ItemDrop.ItemData> originalInventory = new List<ItemDrop.ItemData>(items);

			try
			{
				// Upgrade the existing instance rather than creating a replacement.
				item.m_quality = targetQuality;
				item.m_durability = targetDurability;
				item.m_cheated = cheated;

				// Consume only the exact idol stacks from the validated plan.
				foreach (var entry in consumptionPlan)
				{
					entry.Item.m_stack -= entry.Amount;

					if (entry.Item.m_stack == 0 && !items.Remove(entry.Item))
						throw new InvalidOperationException("Could not remove consumed idol stack.");
				}
			}
			catch (Exception ex)
			{
				// Restore both equipment and resources if the transaction fails.
				item.m_quality = originalQuality;
				item.m_durability = originalDurability;
				item.m_cheated = originalCheated;

				foreach (var entry in consumptionPlan)
					entry.Item.m_stack = entry.OriginalStack;

				items.Clear();
				items.AddRange(originalInventory);

				log.Error($"Upgrade transaction rolled back: {ex}");

				return false;
			}

			log.Info($"Upgrade successful: {definition.PrefabName} Q{originalQuality} -> Q{item.m_quality}.");
			log.Info($"Consumed {validation.IdolCost} x {definition.IdolPrefabName}.");
			log.Info($"Durability restored: {originalDurability:F2} -> {item.m_durability:F2}.");
			log.Info($"Inventory position: {item.m_gridPos.x}, {item.m_gridPos.y} | Equipped: {item.m_equipped}.");

			return true;
		}

		private static void RefreshAfterUpgrade(InventoryGui gui, Player player, ItemDrop.ItemData item, CraftingStation station)
		{
			// The transaction is committed. Refresh failures must not repeat it.
			RunPostCommit(() => InventoryChangedMethod.Invoke(player.GetInventory(), new object[] { false, false }), "inventory notification");

			if (item.m_equipped && SetupEquipmentMethod != null)
				RunPostCommit(() => SetupEquipmentMethod.Invoke(player, null), "equipment refresh");

			if (UpdateCraftingPanelMethod != null)
				RunPostCommit(() => UpdateCraftingPanelMethod.Invoke(gui, new object[] { false }), "crafting panel refresh");

			RunPostCommit(() => station.m_craftItemDoneEffects.Create(player.transform.position, Quaternion.identity), "success effects");

			RunPostCommit(() => player.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_upgrader_success", item.m_shared.m_name, item.m_quality.ToString()), 0, null, log: true), "success notification");
		}

		private static void RunPostCommit(Action action, string operation)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				log.Error($"Upgrade committed, but {operation} failed: {ex}");
			}
		}
	}
}
