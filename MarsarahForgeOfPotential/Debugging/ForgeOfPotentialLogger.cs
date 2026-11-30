using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using MarsarahForgeOfPotential.Managers;

namespace MarsarahForgeOfPotential.Debugging
{
	internal class ForgeOfPotentialLogger
	{
		private static readonly LogManager log = new LogManager("Forge of Potential", LogManager.LogLevel.Info);

		// Debugging switches
		private static readonly bool Enabled = true;

		private static readonly bool LogIdolProperties = false;
		private static readonly bool LogEquipmentRecipes = false;
		private static readonly bool LogIdolDropSources = false;
		private static readonly bool LogCraftingTransactions = true;
		private static readonly bool TestItemPersistence = false;
		private static readonly bool TestEquipmentValidation = false;
		private static readonly bool TestForgeContext = false;

		// Investigation filters
		private const string EquipmentFilter = "SwordBronze";

		private sealed class CraftingTransactionState
		{
			public Recipe Recipe;
			public ItemDrop.ItemData OriginalItem;
			public int OriginalQuality;
			public Vector2i OriginalPosition;
			public string PrefabName;
			public List<ItemDrop.ItemData> ExistingItems;
			public Dictionary<string, int> ResourceCounts;
		}


		[HarmonyPatch(typeof(Game), "Start")]
		private static class Game_Start_Patch
		{
			[HarmonyPrepare]
			private static bool Prepare()
			{
				return Enabled && (LogIdolProperties || LogEquipmentRecipes || LogIdolDropSources || TestItemPersistence || TestEquipmentValidation);
			}

			private static void Postfix()
			{
				if (LogIdolProperties || LogEquipmentRecipes || LogIdolDropSources)
				{
					try
					{
						LogForgeOfPotential();
					}
					catch (Exception ex)
					{
						log.Error($"Failed to log Forge of Potential data: {ex}");
					}
				}

				if (TestItemPersistence)
					ItemPersistenceTest.Run();

				if (TestEquipmentValidation)
					EquipmentValidationTest.Run();
			}
		}


		[HarmonyPatch(typeof(Player), nameof(Player.SetCraftingStation), typeof(CraftingStation))]
		private static class Player_SetCraftingStation_Patch
		{
			[HarmonyPrepare]
			private static bool Prepare()
			{
				return Enabled && TestForgeContext;
			}

			private static void Postfix(Player __instance, CraftingStation station)
			{
				if (__instance == null || __instance != Player.m_localPlayer || station == null)
					return;

				if (__instance.GetCurrentCraftingStation() != station)
					return;

				ForgeContextTest.Run(__instance);
			}
		}


		[HarmonyPatch(typeof(InventoryGui), "DoCrafting", typeof(Player))]
		private static class InventoryGui_DoCrafting_Patch
		{
			[HarmonyPrepare]
			private static bool Prepare()
			{
				return Enabled && LogCraftingTransactions;
			}

			private static void Prefix(Player player, Recipe ___m_craftRecipe, ItemDrop.ItemData ___m_craftUpgradeItem, out CraftingTransactionState __state)
			{
				__state = null;

				try
				{
					if (player == null || ___m_craftRecipe == null || ___m_craftRecipe.m_item == null || ___m_craftUpgradeItem == null)
						return;

					string prefabName = ___m_craftRecipe.m_item.gameObject.name;

					if (!MatchesEquipment(prefabName))
						return;

					Inventory inventory = player.GetInventory();
					CraftingStation station = player.GetCurrentCraftingStation();
					ItemDrop.ItemData item = ___m_craftUpgradeItem;

					__state = new CraftingTransactionState
					{
						Recipe = ___m_craftRecipe,
						OriginalItem = item,
						OriginalQuality = item.m_quality,
						OriginalPosition = item.m_gridPos,
						PrefabName = prefabName,
						ExistingItems = new List<ItemDrop.ItemData>(inventory.GetAllItems()),
						ResourceCounts = new Dictionary<string, int>()
					};

					log.Info("=== CRAFTING TRANSACTION START ===", header: true);

					log.Info($"Equipment: {prefabName}");
					log.Info($"Station: {station?.name ?? "None"}");
					log.Info($"Forge of Potential: {station != null && station.m_upgrader}");
					log.Info($"Target quality: {item.m_quality + 1}");
					log.Info($"Item present in inventory: {inventory.ContainsItem(item)}");

					LogItemState("Original equipment", item);

					foreach (Piece.Requirement requirement in ___m_craftRecipe.m_resources)
					{
						if (requirement == null || requirement.m_resItem == null)
							continue;

						if (station != null && station.m_upgrader != requirement.m_upgraderResource)
							continue;

						if (station == null && requirement.m_upgraderResource)
							continue;

						string resourceName = requirement.m_resItem.m_itemData.m_shared.m_name;
						int available = inventory.CountItems(resourceName);
						int required = requirement.GetAmount(item.m_quality + 1);

						__state.ResourceCounts[resourceName] = available;

						log.Info($"Resource: {requirement.m_resItem.gameObject.name}");
						log.Info($"   Upgrader resource: {requirement.m_upgraderResource}");
						log.Info($"   Required amount: {required}");
						log.Info($"   Available amount: {available}");
					}
				}
				catch (Exception ex)
				{
					__state = null;
					log.Error($"Failed to capture crafting transaction: {ex}");
				}
			}

			private static void Postfix(Player player, CraftingTransactionState __state)
			{
				if (__state == null || player == null)
					return;

				try
				{
					Inventory inventory = player.GetInventory();

					bool originalPresent = inventory.ContainsItem(__state.OriginalItem);

					log.Info("=== CRAFTING TRANSACTION RESULT ===");

					log.Info($"Equipment: {__state.PrefabName}");
					log.Info($"Original quality: {__state.OriginalQuality}");
					log.Info($"Original instance retained: {originalPresent}");

					if (originalPresent)
						LogItemState("Retained equipment", __state.OriginalItem);

					foreach (ItemDrop.ItemData item in inventory.GetAllItems())
					{
						if (__state.ExistingItems.Contains(item))
							continue;

						if (item.m_dropPrefab == null || item.m_dropPrefab.name != __state.PrefabName)
							continue;

						bool samePosition = item.m_gridPos.x == __state.OriginalPosition.x && item.m_gridPos.y == __state.OriginalPosition.y;

						log.Info($"Replacement equipment detected. Same position: {samePosition}");

						LogItemState("Replacement equipment", item);
					}

					foreach (var resource in __state.ResourceCounts)
					{
						int remaining = inventory.CountItems(resource.Key);
						int difference = resource.Value - remaining;

						log.Info($"Resource: {resource.Key} | Before: {resource.Value} | After: {remaining} | Net consumed: {difference}");
					}

					log.Info("=== CRAFTING TRANSACTION END ===", footer: true);
				}
				catch (Exception ex)
				{
					log.Error($"Failed to log crafting transaction result: {ex}");
				}
			}
		}

		private static void LogForgeOfPotential()
		{
			if (ObjectDB.instance == null || ZNetScene.instance == null)
			{
				log.Warn("Cannot log Forge of Potential data because ObjectDB or ZNetScene is unavailable.");
				return;
			}

			log.Info("=== FORGE OF POTENTIAL LOGGER START ===", header: true);

			Dictionary<string, ItemDrop> idols = GetIdols();

			if (LogIdolProperties)
				LogIdolStats(idols);

			if (LogEquipmentRecipes)
				LogEquipmentMappings(idols);

			if (LogIdolDropSources)
				LogDropSources(idols);

			log.Info("=== FORGE OF POTENTIAL LOGGER END ===", footer: true);
		}

		private static void LogItemState(string label, ItemDrop.ItemData item)
		{
			if (item == null)
			{
				log.Info($"{label}: None");
				return;
			}

			log.Info($"{label}:");
			log.Info($"   Prefab: {item.m_dropPrefab?.name ?? "Unknown"}");
			log.Info($"   Quality: {item.m_quality}");
			log.Info($"   Shared maximum quality: {item.m_shared.m_maxQuality}");
			log.Info($"   Durability: {item.m_durability:F2}/{item.GetMaxDurability():F2}");
			log.Info($"   Equipped: {item.m_equipped}");
			log.Info($"   Position: {item.m_gridPos.x}, {item.m_gridPos.y}");
			log.Info($"   Variant: {item.m_variant}");
			log.Info($"   Stack: {item.m_stack}");
			log.Info($"   Custom data entries: {item.m_customData?.Count ?? 0}");

			if (item.m_customData != null)
			{
				foreach (var entry in item.m_customData)
					log.Info($"      {entry.Key} = {entry.Value}");
			}
		}

		private static Dictionary<string, ItemDrop> GetIdols()
		{
			Dictionary<string, ItemDrop> idols = new Dictionary<string, ItemDrop>();

			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (recipe == null || recipe.m_resources == null) continue;

				foreach (Piece.Requirement requirement in recipe.m_resources)
				{
					if (requirement == null || requirement.m_resItem == null || !requirement.m_upgraderResource) continue;

					ItemDrop idol = requirement.m_resItem;
					idols[idol.gameObject.name] = idol;
				}
			}

			foreach (GameObject prefab in ObjectDB.instance.m_items)
			{
				if (prefab == null || !prefab.name.StartsWith("Upgrader", StringComparison.OrdinalIgnoreCase)) continue;

				ItemDrop idol = prefab.GetComponent<ItemDrop>();

				if (idol != null)
				{
					idols[prefab.name] = idol;
				}
			}

			return idols;
		}

		private static void LogIdolStats(Dictionary<string, ItemDrop> idols)
		{
			log.Info("=== IDOL PROPERTIES ===", header: true);
			log.Info($"Total unique idols: {idols.Count}");

			foreach (var entry in idols.OrderBy(x => x.Key))
			{
				var shared = entry.Value.m_itemData.m_shared;

				float successChance = Mathf.Clamp01(shared.m_upgradeChance);
				float breakChance = Mathf.Min(Mathf.Clamp01(shared.m_breakChance), 1f - successChance);
				float downgradeChance = Mathf.Max(0f, 1f - successChance - breakChance);

				log.Info($"Idol: {entry.Key}");
				log.Info($"   Name: {shared.m_name}");
				log.Info($"   Success chance: {successChance:P2}");
				log.Info($"   Downgrade chance: {downgradeChance:P2}");
				log.Info($"   Destruction chance: {breakChance:P2}");
				log.Info($"   Raw success chance: {shared.m_upgradeChance:P2}");
				log.Info($"   Raw break chance: {shared.m_breakChance:P2}");
				log.Info($"   Material refund: {shared.m_breakReturnIngreientsAmount:P2}");
				log.Info($"   Success upgrade steps: {shared.m_successUpgradeSteps}");
				log.Info($"   Maximum stack: {shared.m_maxStackSize}");
			}
		}

		private static void LogEquipmentMappings(Dictionary<string, ItemDrop> idols)
		{
			log.Info("=== EQUIPMENT TO IDOL MAPPINGS ===", header: true);

			foreach (var idol in idols.OrderBy(x => x.Key))
			{
				int equipmentCount = 0;

				log.Info($"Idol: {idol.Key}");

				foreach (Recipe recipe in ObjectDB.instance.m_recipes.OrderBy(x => x == null ? string.Empty : x.name))
				{
					if (recipe == null || recipe.m_item == null || recipe.m_resources == null) continue;
					if (!MatchesEquipment(recipe.m_item.gameObject.name)) continue;

					Piece.Requirement requirement = recipe.m_resources.FirstOrDefault(x => x != null && x.m_resItem != null && x.m_upgraderResource && x.m_resItem.gameObject.name == idol.Key);

					if (requirement == null) continue;

					var shared = recipe.m_item.m_itemData.m_shared;

					equipmentCount++;

					log.Info($"   Equipment: {recipe.m_item.gameObject.name} | Name: {shared.m_name}");
					log.Info($"      Recipe: {recipe.name}");
					log.Info($"      Item type: {shared.m_itemType}");
					log.Info($"      Normal maximum quality: {shared.m_maxQuality}");
					log.Info($"      Idol amount: {requirement.m_amount}");
					log.Info($"      Idol amount per level: {requirement.m_amountPerLevel}");
					log.Info($"      Idol recoverable: {requirement.m_recover}");
					log.Info($"      Recipe enabled: {recipe.m_enabled}");
					log.Info($"      Upgrade only: {recipe.m_noCraftOnlyUpgrade}");
					log.Info($"      Crafting station: {recipe.m_craftingStation?.name ?? "None"}");
					log.Info($"      Repair station: {recipe.m_repairStation?.name ?? "None"}");
					log.Info($"      Minimum station level: {recipe.m_minStationLevel}");
					log.Info($"      Result amount: {recipe.m_amount}");
					log.Info($"      Requires only one ingredient: {recipe.m_requireOnlyOneIngredient}");

					for (int quality = 1; quality <= shared.m_maxQuality + 2; quality++)
					{
						log.Info($"      Target Q{quality}: Idol requirement = {requirement.GetAmount(quality)} | Required station level = {recipe.GetRequiredStationLevel(quality)}");
					}

					log.Info($"      Base damage: {shared.m_damages}");
					log.Info($"      Damage per level: {shared.m_damagesPerLevel}");
					log.Info($"      Base armor: {shared.m_armor}");
					log.Info($"      Armor per level: {shared.m_armorPerLevel}");
					log.Info($"      Base block power: {shared.m_blockPower}");
					log.Info($"      Block power per level: {shared.m_blockPowerPerLevel}");
					log.Info($"      Base durability: {shared.m_maxDurability}");
					log.Info($"      Durability per level: {shared.m_durabilityPerLevel}");

					foreach (Piece.Requirement resource in recipe.m_resources)
					{
						if (resource == null || resource.m_resItem == null || resource.m_upgraderResource) continue;

						log.Info($"      Resource: {resource.m_resItem.gameObject.name} | Base amount: {resource.m_amount} | Amount per level: {resource.m_amountPerLevel} | Recoverable: {resource.m_recover}");
					}
				}

				log.Info($"   Total mapped recipes: {equipmentCount}");
			}
		}

		private static void LogDropSources(Dictionary<string, ItemDrop> idols)
		{
			log.Info("=== IDOL DROP SOURCES ===", header: true);

			HashSet<string> foundIdols = new HashSet<string>();

			foreach (GameObject prefab in ZNetScene.instance.m_prefabs.Concat(ZNetScene.instance.m_nonNetViewPrefabs).Where(x => x != null).Distinct().OrderBy(x => x.name))
			{
				foreach (CharacterDrop characterDrop in prefab.GetComponentsInChildren<CharacterDrop>(true))
				{
					if (characterDrop.m_drops == null) continue;

					foreach (CharacterDrop.Drop drop in characterDrop.m_drops)
					{
						if (drop == null || drop.m_prefab == null || !idols.ContainsKey(drop.m_prefab.name)) continue;

						foundIdols.Add(drop.m_prefab.name);

						log.Info($"Creature: {prefab.name} | Component object: {characterDrop.gameObject.name} | Idol: {drop.m_prefab.name}");
						log.Info($"   Base drop chance: {drop.m_chance:P2}");
						log.Info($"   Amount: {drop.m_amountMin}-{drop.m_amountMax}");
						log.Info($"   One per player: {drop.m_onePerPlayer}");
						log.Info($"   Level multiplier: {drop.m_levelMultiplier}");
						log.Info($"   Level multiplier not amount: {drop.m_levelMultiplierNotAmount}");
						log.Info($"   Ignore resource scaling: {drop.m_dontScale}");
						log.Info($"   Eligible for pseudo drops at base chance: {drop.m_chance > 0f && drop.m_chance <= 0.3f}");
					}
				}

				foreach (Container component in prefab.GetComponentsInChildren<Container>(true))
				{
					LogDropTable(prefab.name, $"Container/{component.gameObject.name}", component.m_defaultItems, idols, foundIdols);
				}

				foreach (LootSpawner component in prefab.GetComponentsInChildren<LootSpawner>(true))
				{
					LogDropTable(prefab.name, $"LootSpawner/{component.gameObject.name}", component.m_items, idols, foundIdols);
				}

				foreach (DropOnDestroyed component in prefab.GetComponentsInChildren<DropOnDestroyed>(true))
				{
					LogDropTable(prefab.name, $"DropOnDestroyed/{component.gameObject.name}", component.m_dropWhenDestroyed, idols, foundIdols);
				}

				foreach (MineRock component in prefab.GetComponentsInChildren<MineRock>(true))
				{
					LogDropTable(prefab.name, $"MineRock/{component.gameObject.name}", component.m_dropItems, idols, foundIdols);
				}

				foreach (MineRock5 component in prefab.GetComponentsInChildren<MineRock5>(true))
				{
					LogDropTable(prefab.name, $"MineRock5/{component.gameObject.name}", component.m_dropItems, idols, foundIdols);
				}

				foreach (Pickable component in prefab.GetComponentsInChildren<Pickable>(true))
				{
					if (component.m_itemPrefab != null && idols.ContainsKey(component.m_itemPrefab.name))
					{
						foundIdols.Add(component.m_itemPrefab.name);

						log.Info($"Pickable: {prefab.name} | Idol: {component.m_itemPrefab.name} | Amount: {component.m_amount}");
					}

					LogDropTable(prefab.name, $"Pickable/{component.gameObject.name}", component.m_extraDrops, idols, foundIdols);
				}

				foreach (TreeBase component in prefab.GetComponentsInChildren<TreeBase>(true))
				{
					LogDropTable(prefab.name, $"TreeBase/{component.gameObject.name}", component.m_dropWhenDestroyed, idols, foundIdols);
				}

				foreach (TreeLog component in prefab.GetComponentsInChildren<TreeLog>(true))
				{
					LogDropTable(prefab.name, $"TreeLog/{component.gameObject.name}", component.m_dropWhenDestroyed, idols, foundIdols);
				}

				foreach (Fish component in prefab.GetComponentsInChildren<Fish>(true))
				{
					LogDropTable(prefab.name, $"Fish/{component.gameObject.name}", component.m_extraDrops, idols, foundIdols);
				}
			}

			log.Info("=== IDOLS WITHOUT IDENTIFIED DROP SOURCES ===", header: true);

			foreach (string idol in idols.Keys.OrderBy(x => x))
			{
				if (!foundIdols.Contains(idol))
				{
					log.Info($"No registered prefab drop source found: {idol}");
				}
			}
		}

		private static void LogDropTable(string prefabName, string sourceType, DropTable table, Dictionary<string, ItemDrop> idols, HashSet<string> foundIdols)
		{
			if (table == null || table.m_drops == null || table.m_drops.Count == 0) return;

			float totalWeight = table.m_drops.Sum(x => x.m_weight);

			foreach (DropTable.DropData drop in table.m_drops)
			{
				if (drop.m_item == null || !idols.ContainsKey(drop.m_item.name)) continue;

				foundIdols.Add(drop.m_item.name);

				float weightShare = totalWeight > 0f ? drop.m_weight / totalWeight : 0f;

				log.Info($"Source: {prefabName} | Type: {sourceType} | Idol: {drop.m_item.name}");
				log.Info($"   Table activation chance: {table.m_dropChance:P2}");
				log.Info($"   Table drop count: {table.m_dropMin}-{table.m_dropMax}");
				log.Info($"   One of each: {table.m_oneOfEach}");
				log.Info($"   Item weight: {drop.m_weight}");
				log.Info($"   Total table weight: {totalWeight}");
				log.Info($"   Initial weight share: {weightShare:P2}");
				log.Info($"   Stack amount: {drop.m_stackMin}-{drop.m_stackMax}");
				log.Info($"   Ignore resource scaling: {drop.m_dontScale}");
			}
		}
		private static bool MatchesEquipment(string prefabName)
		{
			return string.IsNullOrEmpty(EquipmentFilter) || string.Equals(prefabName, EquipmentFilter, StringComparison.OrdinalIgnoreCase);
		}
	}
}