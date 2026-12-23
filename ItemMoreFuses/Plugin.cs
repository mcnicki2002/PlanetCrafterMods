// Copyright 2025-2026 Nicolas Schäfer & Contributors
// Licensed under Apache License, Version 2.0

using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using SpaceCraft;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Nicki0.ItemMoreFuses {
	[BepInPlugin("Nicki0.theplanetcraftermods.ItemMoreFuses", "(Item) More Fuses", PluginInfo.PLUGIN_VERSION)]
	public class Plugin : BaseUnityPlugin {
		/*
		 * TODO
		 * - Add network IDs (e.g. like Tjatja has for the items) to reduce confusion in multiplayer
		 * - Icons / models with e.g. numbers
		 */
		class ItemConfig {
			public string gId;
			public int count;
			public int recipeQuantity;
			public int baseEfficiencyMultiplierValue;
			public ItemConfig(string pGId) {
				gId = pGId;
			}
		}
		class FuseItemConfig : ItemConfig {
			public FuseItemConfig(string pGId) : base(pGId) {
				base.count = 5;
				base.recipeQuantity = 9;
				base.baseEfficiencyMultiplierValue = 10;
			}
		}
		class RocketItemConfig : ItemConfig {
			public RocketItemConfig(string pGId) : base(pGId) {
				base.count = 2;
				base.recipeQuantity = 0;
				base.baseEfficiencyMultiplierValue = 1000;
			}
		}
		//static readonly List<string> fuses = new List<string> {"FuseProduction2","FuseProduction3","FuseProduction4","FuseProduction5","FuseEnergy2","FuseEnergy3","FuseEnergy4","FuseEnergy5","FuseOxygen2","FuseOxygen3","FuseOxygen4","FuseOxygen5","FuseHeat2","FuseHeat3","FuseHeat4","FuseHeat5","FusePressure2","FusePressure3","FusePressure4","FusePressure5","FusePlants2","FusePlants3","FusePlants4","FusePlants5", "FuseTradeRocketsSpeed2", "FuseTradeRocketsSpeed3", "FuseTradeRocketsSpeed4", "FuseTradeRocketsSpeed5", "FuseGrowth2", "FuseGrowth3", "FuseGrowth4", "FuseGrowth5", "FuseInsects2", "FuseInsects3", "FuseInsects4", "FuseInsects5", "FuseAnimals2", "FuseAnimals3", "FuseAnimals4", "FuseAnimals5"};
		static readonly List<ItemConfig> fuseType = new List<ItemConfig> {
			new FuseItemConfig("FuseProduction"),
			new FuseItemConfig("FuseEnergy"),
			new FuseItemConfig("FuseOxygen"),
			new FuseItemConfig("FuseHeat"),
			new FuseItemConfig("FusePressure"),
			new FuseItemConfig("FusePlants"),
			new FuseItemConfig("FuseTradeRocketsSpeed"),
			new FuseItemConfig("FuseGrowth"),
			new FuseItemConfig("FuseInsects"),
			new FuseItemConfig("FuseAnimals") { count = 8 },
			new FuseItemConfig("FusePurification")
		};
		static readonly List<ItemConfig> rocketType = new List<ItemConfig> {
			new RocketItemConfig("RocketOxygen1"),
			new RocketItemConfig("RocketOxygen2"),
			new RocketItemConfig("RocketHeat1"),
			new RocketItemConfig("RocketHeat2"),
			new RocketItemConfig("RocketPressure1"),
			new RocketItemConfig("RocketPressure2"),
			new RocketItemConfig("RocketBiomass1"),
			new RocketItemConfig("RocketBiomass2"),
			new RocketItemConfig("RocketInsects1"),
			new RocketItemConfig("RocketInsects2"),
			new RocketItemConfig("RocketAnimals1"),
			new RocketItemConfig("RocketAnimals2"),
			new RocketItemConfig("RocketPurification1")
		};



		static readonly string prefix = "Nicki0ModItem_";
		static readonly string prefixFuse = prefix + "Fuse-";
		static readonly string prefixRocket = prefix + "Rocket-";

		static string dir;

		public static Plugin Instance;
		static ManualLogSource log;

		static ConfigEntry<bool> config_replaceRockets;
		static ConfigEntry<int> config_craftStationT3ShowMax;

		public void Awake() {
			Logger.LogInfo($"Plugin is enabled.");

			Instance = this;
			log = Logger;

			if (LibCommon.ModVersionCheck.Check(this, Logger.LogInfo, out bool hashError, out string repoURL)) {
				LibCommon.ModVersionCheck.NotifyUser(this, hashError, repoURL, Logger.LogInfo);
			}

			Assembly me = Assembly.GetExecutingAssembly();
			dir = Path.GetDirectoryName(me.Location);

			config_replaceRockets = Config.Bind<bool>("Rockets", "replaceRocketsWithCompressedRockets", false, "WARNING: THIS CAN NOT BE UNDONE! The conversion can take a minute (or even longer)! Set this to true to automatically replace 1000 normal rockets with one T2 rocket. This can improve performance if you have many rockets in the save file. ");
			config_craftStationT3ShowMax = Config.Bind<int>("Fuses", "MaxTierToShowInAdvCraftStation", 3, "Configure the max tier of fuses that is available in the Advanced Craft Station.");

			Harmony.CreateAndPatchAll(typeof(Plugin));

			Logger.LogInfo("Plugin is loaded!");
		}

		static string GetNameFuse(string pName, int pLevel, bool addPrefix = true) {
			return ((pLevel <= 1 || !addPrefix ? "" : prefixFuse) + pName + pLevel);
		}

		static GroupDataItem GetFuseGroupDataItem(List<GroupData> ___groupsData, ItemConfig itemConfig, int pLevel) {
			// Extract infos from item name strings
			string fuseName = itemConfig.gId;
			int fuseId = pLevel;



			// Create / Config Item
			GroupDataItem groupDataItem = (GroupDataItem)Instantiate(___groupsData.Find(data => data.id == GetNameFuse(fuseName, 1)));
			groupDataItem.name = GetNameFuse(fuseName, fuseId);
			groupDataItem.id = GetNameFuse(fuseName, fuseId);

			// Apply Multiplier dependent of type of effect
			int efficiencyMultiplier = (int)Math.Pow(itemConfig.baseEfficiencyMultiplierValue, fuseId - 1);
			if (fuseName.Contains("Production") || fuseName.Contains("Trade") || fuseName.Contains("Growth")) {
				groupDataItem.value *= efficiencyMultiplier;
			} else if (fuseName.Contains("Energy")) {
				groupDataItem.unitMultiplierEnergy *= efficiencyMultiplier;
			} else if (fuseName.Contains("Oxygen")) {
				groupDataItem.unitMultiplierOxygen *= efficiencyMultiplier;
			} else if (fuseName.Contains("Heat")) {
				groupDataItem.unitMultiplierHeat *= efficiencyMultiplier;
			} else if (fuseName.Contains("Pressure")) {
				groupDataItem.unitMultiplierPressure *= efficiencyMultiplier;
			} else if (fuseName.Contains("Plants")) {
				groupDataItem.unitMultiplierPlants *= efficiencyMultiplier;
			} else if (fuseName.Contains("Insect")) {
				groupDataItem.unitMultiplierInsects *= efficiencyMultiplier;
			} else if (fuseName.Contains("Animal")) {
				groupDataItem.unitMultiplierAnimals *= efficiencyMultiplier;
			} else if (fuseName.Contains("Purification")) {
				groupDataItem.unitMultiplierPurification *= efficiencyMultiplier;
			}

			groupDataItem.terraformStageUnlock = null;
			groupDataItem.unlockingWorldUnit = DataConfig.WorldUnitType.Terraformation;
			groupDataItem.unlockingValue = (float)((fuseId <= 5) ? Math.Pow(1000, fuseId + 1) : Math.Pow(10, 3 * 6 + fuseId - 5)); // T2: GTi, T3: TTi, T4: PTi, T5: ETi, T6: 10 ETi, T7: 100 ETi
			groupDataItem.tradeValue *= (int)Math.Pow(itemConfig.recipeQuantity, fuseId - 1);
			groupDataItem.tradeCategory = ((groupDataItem.tradeValue > 0) && (fuseId >= 5) && (groupDataItem.tradeCategory == DataConfig.TradeCategory.Null || groupDataItem.tradeCategory == DataConfig.TradeCategory.tier1)) ? DataConfig.TradeCategory.tier1 : DataConfig.TradeCategory.Null;
			if (fuseId <= config_craftStationT3ShowMax.Value && !groupDataItem.craftableInList.Contains(DataConfig.CraftableIn.CraftStationT3)) groupDataItem.craftableInList.Add(DataConfig.CraftableIn.CraftStationT3);
			if (!groupDataItem.craftableInList.Contains(DataConfig.CraftableIn.CraftQuartzT1)) groupDataItem.craftableInList.Add(DataConfig.CraftableIn.CraftQuartzT1);
			groupDataItem.recipeIngredients = new List<GroupDataItem>();
			GroupDataItem ingredientItem = ___groupsData.Find(data => data.id == GetNameFuse(fuseName, fuseId - 1)) as GroupDataItem;
			for (int i = 0; i < itemConfig.recipeQuantity; i++) {
				groupDataItem.recipeIngredients.Add(Instantiate(ingredientItem));
			}

			groupDataItem.associatedGameObject = Instantiate(groupDataItem.associatedGameObject);
			groupDataItem.associatedGameObject.name = GetNameFuse(fuseName, fuseId, addPrefix: false);
			//groupDataItem.associatedGameObject.transform.position = new Vector3(1000000, -1000, 1000000);


			string iconPath = Path.Combine(dir, GetNameFuse(fuseName, fuseId, addPrefix: false) + ".png");
			if (File.Exists(iconPath)) {
				byte[] array = File.ReadAllBytes(iconPath);
				Texture2D texture2D = new Texture2D(1, 1);
				texture2D.LoadImage(array);
				groupDataItem.icon = Sprite.Create(texture2D, new Rect(0f, 0f, (float)texture2D.width, (float)texture2D.height), new Vector2(0f, 0f));
			}

			return groupDataItem;
		}

		static string GetNameRocket(string pName, int pLevel, bool addPrefix = true) {
			return ((pLevel <= 1 || !addPrefix ? "" : prefixRocket) + pName + (pLevel <= 1 ? "" : ("_" + pLevel)));
		}
		static GroupDataItem GetRocketGroupDataItem(List<GroupData> ___groupsData, ItemConfig itemConfig, int pLevel) {
			// Extract infos from item name strings
			string rocketName = itemConfig.gId;
			int rocketLvl = pLevel;



			// Create / Config Item
			GroupDataItem groupDataItem = (GroupDataItem)Instantiate(___groupsData.Find(data => data.id == GetNameRocket(rocketName, 1)));
			groupDataItem.name = GetNameRocket(rocketName, rocketLvl);
			groupDataItem.id = GetNameRocket(rocketName, rocketLvl);

			// Apply Multiplier dependent of type of effect
			int efficiencyMultiplier = (int)Math.Pow(itemConfig.baseEfficiencyMultiplierValue, rocketLvl - 1);

			groupDataItem.unitMultiplierOxygen *= efficiencyMultiplier;
			groupDataItem.unitMultiplierHeat *= efficiencyMultiplier;
			groupDataItem.unitMultiplierPressure *= efficiencyMultiplier;
			groupDataItem.unitMultiplierPlants *= efficiencyMultiplier;
			groupDataItem.unitMultiplierInsects *= efficiencyMultiplier;
			groupDataItem.unitMultiplierAnimals *= efficiencyMultiplier;
			groupDataItem.unitMultiplierPurification *= efficiencyMultiplier;
			groupDataItem.unitMultiplierMagneticStabilization *= efficiencyMultiplier;


			groupDataItem.unlockingWorldUnit = DataConfig.WorldUnitType.Terraformation;
			groupDataItem.unlockingValue = 0;
			groupDataItem.terraformStageUnlock = null;
			groupDataItem.unlockInPlanets?.Clear();

			//groupDataItem.terraformStageUnlock = null;
			//groupDataItem.unlockingWorldUnit = DataConfig.WorldUnitType.Terraformation;
			//groupDataItem.unlockingValue = (float) Math.Pow(1000, rocketLvl + 1); // T2: GTi, T3: TTi, T4: PTi, T5: ETi
			//groupDataItem.tradeValue *= (int) Math.Pow(9,rocketLvl - 1);
			//groupDataItem.tradeCategory = ((groupDataItem.tradeValue > 0) && (rocketLvl >= 5) && (groupDataItem.tradeCategory == DataConfig.TradeCategory.Null || groupDataItem.tradeCategory == DataConfig.TradeCategory.tier1)) ? DataConfig.TradeCategory.tier1 : DataConfig.TradeCategory.Null;

			groupDataItem.craftedInWorld = false;
			groupDataItem.craftableInList.Clear();
			groupDataItem.recipeIngredients = new List<GroupDataItem> { };
			/*GroupDataItem lastRocket = (GroupDataItem)___groupsData.Find((GroupData data) => data.id == GetNameRocket(rocketName, rocketLvl - 1));
			for (int i = 0; i < quantity; i++) {
				groupDataItem.recipeIngredients.Add(Instantiate(lastRocket));
			}*/

			//groupDataItem.associatedGameObject = Instantiate(groupDataItem.associatedGameObject);
			//groupDataItem.associatedGameObject.name = GetNameRocket(rocketName, rocketLvl, addPrefix: false);


			string iconPath = Path.Combine(dir, GetNameRocket(rocketName, rocketLvl, addPrefix: false) + ".png");
			if (File.Exists(iconPath)) {
				byte[] array = File.ReadAllBytes(iconPath);
				Texture2D texture2D = new Texture2D(1, 1);
				texture2D.LoadImage(array);
				groupDataItem.icon = Sprite.Create(texture2D, new Rect(0f, 0f, (float)texture2D.width, (float)texture2D.height), new Vector2(0f, 0f));
			}

			return groupDataItem;
		}

		[DllImport("User32.dll", SetLastError = true, CharSet = CharSet.Auto)]
		public static extern int MessageBox(
			IntPtr hWnd,
			string lpText,
			string lpCaption,
			uint uType
			);
		static bool ShowMessageBox_ConvertRocket() {
			int returnValue = Plugin.MessageBox(
				IntPtr.Zero,
				"Found >=1000 rockets of one type on a planet. \nDo you want to replace them with compressed rockets? \nInfo: This can take a minute or two.",
				"[MoreFuses] Replace rockets with compressed rockets?",
				0x00000134); // 1: NO as default, 3: warning icon, 4: MB_YESNO
			log.LogInfo("Messagebox ConvertRocket return value: " + returnValue);
			return (returnValue == 6); // YES=6, NO=7
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(PlanetLoader), "HandleDataAfterLoad")]
		static void PlanetLoader_HandleDataAfterLoad() {
			if (config_replaceRockets.Value) {
				ConvertRockets();
			}
		}
		static void ConvertRockets() {
			if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) {
				return;
			}

			bool okForConvertingRockets = false;

			// compress rockets
			foreach (KeyValuePair<DataConfig.WorldUnitType, string> kvp_spaceGlobalMultipliersGroupIds in GameConfig.spaceGlobalMultipliersGroupIds) {
				Group sGMGroup = GroupsHandler.GetGroupViaId(kvp_spaceGlobalMultipliersGroupIds.Value);
				log.LogError(sGMGroup.id);
				if (sGMGroup == null) { continue; }
				List<WorldObject> spaceMultiplierWOs = WorldObjectsHandler.Instance.GetAllWorldObjectOfGroup(sGMGroup);
				IEnumerable<IGrouping<int, WorldObject>> groupedSpaceMultiplierWOs = spaceMultiplierWOs.GroupBy(e => e.GetPlanetHash());//.ToDictionary(group => group.Key, group => group.ToList());

				foreach (IGrouping<int, WorldObject> rocketGroupLists in groupedSpaceMultiplierWOs) {
					int planetHash = rocketGroupLists.Key;
					log.LogWarning(planetHash);
					foreach (WorldObject rocketItem in rocketGroupLists) {
						log.LogInfo(rocketItem.GetId());
						Inventory inventory = InventoriesHandler.Instance.GetInventoryById(rocketItem.GetLinkedInventoryId());
						if (inventory == null) { continue; }

						IEnumerable<IGrouping<string, WorldObject>> allBasicRocketsGroupedByGroup = inventory.GetInsideWorldObjects().Where(e => !e.GetGroup().GetId().StartsWith("Nicki0ModItem_")).GroupBy(e => e.GetGroup().GetId());
						foreach (IGrouping<string, WorldObject> rocketOfGroup in allBasicRocketsGroupedByGroup) {
							string gId = rocketOfGroup.Key;
							log.LogDebug(gId);
							IEnumerable<ItemConfig> rocketCompressedConfig = rocketType.Where(e => e.gId == gId);
							if (!rocketCompressedConfig.Any()) { continue; }

							int t1Equivalent = rocketCompressedConfig.First().baseEfficiencyMultiplierValue;

							int replaceCount = rocketOfGroup.Count() / t1Equivalent;
							log.LogMessage(replaceCount);
							if (replaceCount <= 0) { continue; }

							// replaceCount >=1 => Ask if they should be converted.
							if (!okForConvertingRockets) {
								bool isOK = false;
								try {
									isOK = ShowMessageBox_ConvertRocket();
								} catch (Exception e) { }

								if (isOK) {
									okForConvertingRockets = true;

									SavedDataHandler sdh = Managers.GetManager<SavedDataHandler>();
									string newSaveFileName = "BeforeRocketConversion_Nicki0-ItemMoreFuses/" + sdh.saveFileName + "_" + DateTime.Now.ToString("yyyy-MM-ddThhmmss");
									sdh.SaveWorldData(newSaveFileName);
								} else {
									return;
								}
							}

							string rocketName = GetNameRocket(gId, 2);
							Group rocketT2Group = GroupsHandler.GetGroupViaId(rocketName);
							if (rocketT2Group == null) { continue; }

							int destroyCtr = replaceCount * t1Equivalent;
							foreach (WorldObject rocket in rocketOfGroup) {
								if (destroyCtr-- <= 0) break;
								WorldObjectsHandler.Instance.DestroyWorldObject(rocket, true);
							}
							for (int i = 0; i < replaceCount; i++) {
								InventoriesHandler.Instance.AddItemToInventory(rocketT2Group, inventory, null);
							}
						}
					}
				}
			}

			Managers.GetManager<RequireEnergyHandler>().UpdateAllEnergyRequesterDelayed(false);
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(UiWindowRockets), nameof(UiWindowRockets.OnOpen))]
		private static void UiWindowRockets_OnOpen(List<GroupData> ___rocketsGenerationGroups) {
			foreach (GroupData rocket in addedRocketGroupData)
				if (!___rocketsGenerationGroups.Contains(rocket)) ___rocketsGenerationGroups.Add(rocket);
		}

		private static List<GroupData> addedRocketGroupData = new List<GroupData>();

		[HarmonyPrefix]
		[HarmonyPatch(typeof(StaticDataHandler), "LoadStaticData")]
		private static void StaticDataHandler_LoadStaticData(List<GroupData> ___groupsData) {
			for (int i = ___groupsData.Count - 1; i >= 0; i--) {
				GroupData groupData = ___groupsData[i];
				if (groupData == null || (groupData.associatedGameObject == null && groupData.id.StartsWith(prefixFuse))) {
					___groupsData.RemoveAt(i);
				}
			}

			HashSet<string> existingGroups = ___groupsData.Select(gd => gd.id).ToHashSet();

			foreach (ItemConfig fuseConfig in fuseType) {
				string text = fuseConfig.gId;
				for (int lvl = 2; lvl <= fuseConfig.count; lvl++) {
					GroupDataItem fuseGroupDataItem = GetFuseGroupDataItem(___groupsData, fuseConfig, lvl);
					if (!existingGroups.Contains(fuseGroupDataItem.id)) {
						___groupsData.Add(fuseGroupDataItem);
						log.LogInfo("Added " + GetNameFuse(text, lvl));
					}
				}
			}
			foreach (ItemConfig rocketConfig in rocketType) {
				string text = rocketConfig.gId;
				for (int lvl = 2; lvl <= rocketConfig.count; lvl++) {
					GroupDataItem rocketGroupDataItem = GetRocketGroupDataItem(___groupsData, rocketConfig, lvl);
					if (!existingGroups.Contains(rocketGroupDataItem.id)) {
						addedRocketGroupData.Add(rocketGroupDataItem);
						___groupsData.Add(rocketGroupDataItem);
						log.LogInfo("Added " + GetNameRocket(text, lvl));
					}
				}
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Localization), "LoadLocalization")]
		private static void Localization_LoadLocalization(Dictionary<string, Dictionary<string, string>> ___localizationDictionary, string ___currentLangage) {
			if (string.IsNullOrEmpty(___currentLangage)) return;
			if (___localizationDictionary.TryGetValue(/*"english"*/___currentLangage, out Dictionary<string, string> dictionary)) {
				if (dictionary.ContainsKey("GROUP_NAME_Nicki0ModItem_Fuse-FuseProduction2")) {
					return;
				}

				foreach (ItemConfig fuseConfig in fuseType) {
					string text = fuseConfig.gId;
					for (int lvl = 2; lvl <= fuseConfig.count; lvl++) {
						dictionary["GROUP_NAME_" + GetNameFuse(text, lvl)] = dictionary[GameConfig.localizationGroupNameId + text + "1"] + " T" + lvl;//text.Substring(4) + " multiplier fuse T" + lvl;
						dictionary["GROUP_DESC_" + GetNameFuse(text, lvl)] = ((int)Math.Pow(fuseConfig.baseEfficiencyMultiplierValue, lvl - 1)) + " times as efficient. (" + ((int)Math.Pow(fuseConfig.recipeQuantity, lvl - 1)) + ")";
					}
				}
				foreach (ItemConfig rocketConfig in rocketType) {
					string text = rocketConfig.gId;
					for (int lvl = 2; lvl <= rocketConfig.count; lvl++) {
						dictionary["GROUP_NAME_" + GetNameRocket(text, lvl)] = dictionary[GameConfig.localizationGroupNameId + text] + " Compressed (" + ((int)Math.Pow(rocketConfig.baseEfficiencyMultiplierValue, lvl - 1)) + ")";//text.Substring(4) + " multiplier fuse T" + lvl;
						dictionary["GROUP_DESC_" + GetNameRocket(text, lvl)] = ((int)Math.Pow(rocketConfig.baseEfficiencyMultiplierValue, lvl - 1)) + " times as efficient";
					}
				}
			}
		}

		private static Vector2? defaultSizeDeltaVector;
		[HarmonyPostfix]
		[HarmonyPatch(typeof(UiWindowCraft), nameof(UiWindowCraft.SetCrafter))]
		static void UiWindowCraft_SetCrafter(UiWindowCraft __instance) {
			RectTransform t = (RectTransform)__instance.grid.transform;//.GetComponent<RectTransform>();
			if (!defaultSizeDeltaVector.HasValue) defaultSizeDeltaVector = t.sizeDelta;

			if (t.childCount > /*27*/35) {
				t.sizeDelta = new Vector2(1500, t.sizeDelta.y);
			} else {
				t.sizeDelta = defaultSizeDeltaVector.Value;
			}
		}

		// --- Format logistics menu --->
		[HarmonyPostfix]
		[HarmonyPatch(typeof(GroupSelector), nameof(GroupSelector.OnOpenList))]
		public static void GroupSelector_OnOpenList(GameObject ___listContainer, GroupList ___groupList) {
			GridLayoutGroup grid = ___groupList.grid.GetComponent<GridLayoutGroup>();
			RectTransform transform = ___listContainer.GetComponent<RectTransform>();

			RectTransform rect = grid.GetComponent<RectTransform>();
			int cols = Mathf.Max(1, Mathf.FloorToInt((rect.rect.width - grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
			int rows = Mathf.CeilToInt((float)grid.transform.childCount / cols);

			while (true) {
				if ((rows + 2) * (grid.cellSize.y + grid.spacing.y) < 1000) {
					break;
				}
				cols++;
				rows = Mathf.CeilToInt((float)grid.transform.childCount / cols);
			}
			float newHeight = grid.padding.vertical + (rows + 2) * grid.cellSize.y + (rows + 1) * grid.spacing.y;
			float newWidth = grid.padding.horizontal + (cols + 1) * grid.cellSize.x + (cols) * grid.spacing.x;

			transform.sizeDelta = new Vector2(newWidth, newHeight);
		}
		// <--- Format logistics menu ---
	}
}
