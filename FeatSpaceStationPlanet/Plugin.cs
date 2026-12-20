// Copyright 2025-2026 Nicolas Schäfer & Contributors
// Licensed under Apache License, Version 2.0

using BepInEx;
using BepInEx.Logging;
using EVP;
using HarmonyLib;
using SpaceCraft;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.LowLevelPhysics2D.PhysicsComposer;

namespace Nicki0.FeatSpaceStationPlanet {

	[BepInPlugin("Nicki0.theplanetcraftermods.SpaceStationPlanet", "(Feat) Space Station", PluginInfo.PLUGIN_VERSION)]
	public class Plugin : BaseUnityPlugin {
		/*
		 *	TODO:
		 *	- Map Background should be black, not dust-orange
		 *	First fall quite extreme... bug in TPC: game does not reset fall speed while standing.
		 *	- Update "static void VehicleController_OnEnable(VehicleController __instance) {" to use the v2.1 anti gravity stuff
		 *	
		 *	
		 *	
		 *	Long-term:
		 *	
		 */

		private static Plugin Instance;

		static ManualLogSource log;

		//static MethodInfo method_Asteroid_SetFxStatuts;

		static readonly string planetName = "SpaceStation";
		static readonly string planetSceneName = "SpaceStation_EmptyScene";
		static readonly Vector3 planetPosition = new Vector3(2000, 200, 2000);
		static readonly Dictionary<string, string[]> planetNameLocalized = new() {
			{ "english", new string[] { "Space Station", "Terraform Space! Or at least create a livable environment inside your space station." } },
			{ "german", new string[] { "Raumstation", "Terraformiere den Weltraum! Oder immerhin das Innere deiner Raumstation." } }
		};

		public void Awake() {
			log = Logger;
			Instance = this;

			if (LibCommon.ModVersionCheck.Check(this, Logger.LogInfo, out bool hashError, out string repoURL)) {
				LibCommon.ModVersionCheck.NotifyUser(this, hashError, repoURL, Logger.LogInfo);
			}

			//method_Asteroid_SetFxStatuts = AccessTools.Method(typeof(Asteroid), "SetFxStatuts");

			Harmony.CreateAndPatchAll(typeof(Plugin));
			Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_GUID} is loaded!");
		}

		private static IEnumerator ExecuteLater(Action toExecute, int waitFrames = 1) {
			for (int i = 0; i < waitFrames; i++) yield return new WaitForEndOfFrame();
			toExecute.Invoke();
		}

		[HarmonyPrefix]
		//[HarmonyPatch(typeof(PlanetList), MethodType.Constructor)]
		[HarmonyPatch(typeof(PlanetList), nameof(PlanetList.InitPlanetList))]
		/*[HarmonyPatch(typeof(PlanetList), nameof(PlanetList.GetDefaultPlanet))]
		[HarmonyPatch(typeof(PlanetList), nameof(PlanetList.GetPlanetFromId))]
		[HarmonyPatch(typeof(PlanetList), nameof(PlanetList.GetPlanetFromIdHash))]*/
		public static void PlanetList_InitPlanetList(ref PlanetData[] ____planets) {
			foreach (PlanetData pd in ____planets) if (pd.id == planetName) return;


			foreach (MeteoEventData med in Array.Find(____planets, e => e.id == "Prime").meteoEventsWithAsteroids) {
				List<GroupDataItem> meteorMaterialGroups = med?.asteroidEventData?.asteroidGameObject?.GetComponent<Asteroid>()?.groupsSelected;
				if (meteorMaterialGroups == null) continue;
				foreach (GroupDataItem gdi in meteorMaterialGroups) {
					asteroidOresForHarvestingRobot.Add(gdi);
				}
			}


			List<PlanetData> newPlanetList = new List<PlanetData>();
			foreach (PlanetData pd in ____planets) {
				newPlanetList.Add(pd);
				log.LogInfo(pd.id + " : " + pd.steamAppId);
			}

			PlanetData newPlanet = PlanetData.Instantiate(Array.Find(____planets, e => e.id == "Selenea"));
			DontDestroyOnLoad(newPlanet); // Taken from FlatLands mod by akarnokd
			newPlanetList.Add(newPlanet);

			log.LogInfo(____planets[1].steamAppId);

			newPlanet.id = planetName;
			newPlanet.name = "PlanetData-" + planetName;
			newPlanet.steamAppId = 0;
			newPlanet.gogProductId = 0;
			newPlanet.sceneName = planetSceneName;
			newPlanet.showInBuild = true;
			newPlanet.startingPlanet = false;



			TerraformStage completeStage = Instantiate(newPlanet.allTerraStages.Last());
			newPlanet.allTerraStages.RemoveRange(1, newPlanet.allTerraStages.Count - 1);
			newPlanet.allTerraStages.Add(completeStage);
			completeStage.startValue = 1000100000000;//AccessTools.FieldRefAccess<TerraformStage, double>(completeStage, "startValue") = 1000100000000;


			TerraformStage neverStage = ScriptableObject.CreateInstance<TerraformStage>();//new TerraformStage();
			neverStage.id = "Never"; //AccessTools.FieldRefAccess<TerraformStage, string>(neverStage, "id") = "Never";
			neverStage.unitType = DataConfig.WorldUnitType.Terraformation; //AccessTools.FieldRefAccess<TerraformStage, DataConfig.WorldUnitType>(neverStage, "unitType") = DataConfig.WorldUnitType.Terraformation;
			neverStage.startValue = double.MaxValue; //AccessTools.FieldRefAccess<TerraformStage, double>(neverStage, "startValue") = double.MaxValue;
			neverStage.icon = Sprite.Create(Texture2D.blackTexture, new Rect(0.0f, 0.0f, 4, 4), new Vector2(0f, 0f), 100.0f); //AccessTools.FieldRefAccess<TerraformStage, Sprite>(neverStage, "icon") = Sprite.Create(Texture2D.blackTexture, new Rect(0.0f, 0.0f, 4, 4), new Vector2(0f, 0f), 100.0f);

			newPlanet.skyChangeTerraStage = neverStage;
			//newPlanet.startCloudsTerraStage = neverStage;
			newPlanet.noCloudsAtTheStart = true;
			newPlanet.fullCloudsTerraStage = neverStage;
			newPlanet.startMossTerraStage = neverStage;
			newPlanet.endMossTerraStage = neverStage;
			newPlanet.startBreathMoreStage = neverStage;
			newPlanet.noNeedForOxygenStage = neverStage;

			EnvironmentVolumeVariables envEmpty = Instantiate(newPlanet.envDataStart);
			envEmpty.fogColor = Color.black;

			newPlanet.envDataStart = envEmpty;
			newPlanet.envDataEnd = envEmpty;
			newPlanet.envDataNight = envEmpty;

			//newPlanet.layersToMoss.Clear();
			//newPlanet.mossPotentialColors.Clear();

			//newPlanet.meteoEvents.Clear();
			//newPlanet.evolutionners.Clear();
			newPlanet.disableMusicsSectorsLimitations = true;
			newPlanet.availableGeneticTraits.Clear();
			newPlanet.tutorialSteps.Clear();
			newPlanet.spawnPositions = new PlanetData.SpawnPositions[] {
				new PlanetData.SpawnPositions {
					id = "Standard",
					positions = new List<PositionAndRotation>() {
						new PositionAndRotation(
							planetPosition,
							Quaternion.identity
						)
					}
				}
			};
			newPlanet.availableStoryEvents.Clear();
			newPlanet.manualStoryEvents.Clear();

			newPlanet.planetSpaceViewPrefab = Instantiate(newPlanet.GetPlanetSpaceView());
			DontDestroyOnLoad(newPlanet.planetSpaceViewPrefab);
			newPlanet.planetSpaceViewPrefab.name = "PlanetView" + planetName;
			newPlanet.planetSpaceViewPrefab.GetComponent<PlanetChanger>().atmosphere.gameObject.SetActive(false);
			newPlanet.planetSpaceViewPrefab.GetComponentInChildren<Turn_Move>().transform.localScale = new Vector3(0.000001f, 0.000001f, 0.000001f);

			//RenderSettings.skybox = new Material(Material.GetDefaultParticleMaterial());
			//RenderSettings.skybox.color = Color.black;
			//RenderSettings.skybox.mainTexture = Texture2D.blackTexture;
			//RenderSettings.skybox.SetFloat("_Exposure",100);

			____planets = newPlanetList.ToArray();
		}

		static AssetBundle bundle;
		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlanetLoader), "LoadScene")]
		public static void PlanetLoader_LoadScene(PlanetData planetToLoad) {
			if (planetToLoad.id == planetName) {
				//RenderSettings.skybox = new Material(Material.GetDefaultParticleMaterial());
				//RenderSettings.skybox.color = Color.black;

				if (!SceneManager.GetSceneByName(planetSceneName).IsValid()) {
					//Scene newScene = SceneManager.CreateScene(planetSceneName); // For creating an empty map/scene

					// --- Load Custom Map ---
					if (bundle == null) {
						bundle ??= AssetBundle.LoadFromFile(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/spacestationmap");
					}

					string[] scenePath = bundle.GetAllScenePaths();
					Scene newScene = SceneManager.GetSceneByPath(scenePath[0]);
					//Instance.StartCoroutine(AddScripts());

				}
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlanetLoader), nameof(PlanetLoader.HandleDataAfterLoad))]
		static void PlanetLoader_HandleDataAfterLoad() {
			if (IsOnPlanet()) {
				GameObject worldObject = GameObject.Find("World");
				PlanetEnvironmentScene pes = worldObject.AddComponent<PlanetEnvironmentScene>();
				pes.planetEnvironmentData = ScriptableObject.CreateInstance<PlanetEnvironmentData>();
				pes.planetEnvironmentData.evolutionners = [];

				Instance.StartCoroutine(AddScripts());
			}
		}

		private static IEnumerator AddScripts() {
			WaitForSeconds wait = new WaitForSeconds(1);
			int counter = 60;
			/*while (GameObject.Find("World/OreVeins/Ores/MagnetarQuartz") == null && --counter > 0) {
				yield return wait;
			}*/
			while (!SceneManager.GetSceneByName(planetSceneName).isLoaded) {
				yield return wait;
			}

			

			GameObject goOreMagnetarQuartz = GameObject.Find("World/OreVeins/Ores/MagnetarQuartz");
			MachineGenerationGroupVein mggvMagnetarQuartz = goOreMagnetarQuartz.AddComponent<MachineGenerationGroupVein>();
			mggvMagnetarQuartz.SetGroups([GroupsHandler.GetGroupViaId("MagnetarQuartz").GetGroupData()]);
			mggvMagnetarQuartz.oreVeinIdentifer = DataConfig.OreVeinIdentifer.tier2;

			GameObject goOreAlgae = GameObject.Find("World/OreVeins/Ores/Algae");
			MachineGenerationGroupVein mggvAlgae = goOreAlgae.AddComponent<MachineGenerationGroupVein>();
			mggvAlgae.SetGroups([GroupsHandler.GetGroupViaId("Algae1Seed").GetGroupData()]);
			mggvAlgae.oreVeinIdentifer = DataConfig.OreVeinIdentifer.tier2;

			GameObject goOreIce = GameObject.Find("World/OreVeins/Ores/Ice");
			MachineGenerationGroupVein mggvIce = goOreIce.AddComponent<MachineGenerationGroupVein>();
			mggvIce.SetGroups([GroupsHandler.GetGroupViaId("ice").GetGroupData()]);
			mggvIce.oreVeinIdentifer = DataConfig.OreVeinIdentifer.tier1;

			GameObject goTerrain = GameObject.Find("World/Terrains/TerrainAsteroids");
			HomemadeTag ht = goTerrain.AddComponent<HomemadeTag>();
			ht.homemadeTag = DataConfig.HomemadeTag.SurfaceTerrain;
		}

		/*[HarmonyPrefix]
				[HarmonyPatch(typeof(PlanetLoader), "HandleDataAfterLoad")]
				static void PlanetLoader_HandleDataAfterLoad(PlanetData ____selectedPlanet){
			TerrainData terrainData = new TerrainData();
			//GameObject terrain = new Terrain();
			
			int res = terrainData.heightmapResolution;
			log.LogInfo(res);
						float[,] heights = terrainData.GetHeights(0, 0, res, res);
						for (int i = 0; i < res; i++)
						{
								for (int j = 0; j < res; j++)
								{
										heights[i, j] = i*j;//(Math.Abs(i-res/2) + Math.Abs(j-res/2))/(res/10);
								}
						}
			heights[1, 1] = 100;
						terrainData.SetHeights(0, 0, heights);
			
			//terrainData.size = new Vector3(1000, 100, 1000);
			
			GameObject go = Terrain.CreateTerrainGameObject(terrainData);
			go.SetActive(true);
		}*/

		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlanetUnlocker), nameof(PlanetUnlocker.LoadUnlockedPlanets))]
		static void PlanetUnlocker_LoadUnlockedPlanets() {// From Akarnokd "FlatLands"
														  // make sure planetlist is initialized
			Managers.GetManager<PlanetLoader>().planetList.GetPlanetList(true);
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Localization), "LoadLocalization")]
		private static void Localization_LoadLocalization(Dictionary<string, Dictionary<string, string>> ___localizationDictionary) {
			foreach (KeyValuePair<string, string[]> translation in planetNameLocalized) {
				if (___localizationDictionary.TryGetValue(translation.Key, out var dictionary)) {
					dictionary["Planet_" + planetName] = translation.Value[0];
					dictionary["Planet_Desc_" + planetName] = translation.Value[1];
				}
			}
		}


		/*[HarmonyPrefix]
		[HarmonyPatch(typeof(ConstraintOnSurfaces), "Start")]
		private static void ConstraintOnSurfaces_Start(ConstraintOnSurfaces __instance) {
			
			if (!__instance.allowedTaggedSurfaces.Contains(DataConfig.HomemadeTag.SurfaceFloor)) __instance.allowedTaggedSurfaces.Add(DataConfig.HomemadeTag.SurfaceFloor);
			if (!__instance.allowedTaggedSurfaces.Contains(DataConfig.HomemadeTag.SurfaceGrid)) __instance.allowedTaggedSurfaces.Add(DataConfig.HomemadeTag.SurfaceGrid);
		}*/

		private static List<GroupData> asteroidOresForHarvestingRobot = new List<GroupData>();
		[HarmonyPrefix]
		[HarmonyPatch(typeof(ActionGroupSelector), "OpenInventories")]
		private static void ActionGroupSelector_OpenInventories(WorldObject worldObject, /*List<GroupData> ___groupsForSelection*/ActionGroupSelector __instance) {
			if (worldObject?.GetGroup()?.GetId() == "HarvestingRobot1" &&
				worldObject?.GetPlanetHash() == planetName.GetStableHashCode()
			) {
				if (asteroidOresForHarvestingRobot.Count == 0) {
					log.LogWarning("asteroid list is empty!!!");
				}
				//___groupsForSelection.AddRange(asteroidOresForHarvestingRobot);
				foreach (var item in asteroidOresForHarvestingRobot) {
					__instance.AddGroupToList(item);
				}
				

			}
		}

		private static List<string> lockedGroupsOnNewPlanet = new List<string>() {
			/*"Drill0",
			"Drill1",
			"Drill2",
			"Drill3",
			"Drill4",*/
			"WindTurbine1",
			"PortalGenerator1",
			"WaterCollector1",
			"WaterCollector2",
			"GrassSpreader1",
			"SeedSpreader1",
			"SeedSpreader2",
			"AlgaeGenerator1",
			"AlgaeGenerator2",
			"TreeSpreader0",
			"TreeSpreader1",
			"TreeSpreader2",
			"ButterflyFarm1",
			"ButterflyFarm2",
			"ButterflyFarm3",
			"WaterLifeCollector1",
			"FishFarm1",
			"FishFarm2",
			"AmphibiansFarm1",
			"AnimalShelter1",
			"Ecosystem1"
		};
		private static Dictionary<string, List<DataConfig.HomemadeTag>> SurfaceConstraintsForGroupData = new Dictionary<string, List<DataConfig.HomemadeTag>>() {
			{ "Heater4", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "Heater5", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "Beehive1", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "Beehive2", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "OreBreaker1", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "OreBreaker2", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "OreBreaker3", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "DroneStation1", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "ComAntenna", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "VegetubeOutside1", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "Farm1", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "Farm2", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "FountainBig", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "TreePlanter", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "OutsideLamp1", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "EnergyGenerator4", [DataConfig.HomemadeTag.SurfaceFloor]},
			{ "EnergyGenerator5", [DataConfig.HomemadeTag.SurfaceFloor]}
		};
		[HarmonyPrefix]
		[HarmonyPriority(Priority.High)]
		[HarmonyPatch(typeof(StaticDataHandler), "LoadStaticData")]
		static void StaticDataHandler_LoadStaticData(ref List<GroupData> ___groupsData) {

			Managers.GetManager<PlanetLoader>()?.planetList?.GetPlanetList(); // Load PlanetList.InitPlanetList and therefore the space station planet // Using '?' because new save file creation crashes here

			PlanetData newPlanetData = Managers.GetManager<PlanetLoader>()?.planetList?.GetPlanetFromId(planetName);
			if (newPlanetData == null) {
				log.LogError("StaticDataHandler.LoadStaticData did not find " + planetName);
				return;
			}

			foreach (GroupData groupData in ___groupsData) {
				if (groupData != null && groupData is GroupDataConstructible gdc) {
					if (lockedGroupsOnNewPlanet.Contains(groupData.id)) {
						gdc.notAllowedPlanetsRequirement ??= new List<PlanetData>();
						gdc.notAllowedPlanetsRequirement.Add(newPlanetData);
					}
					if (SurfaceConstraintsForGroupData.ContainsKey(groupData.id) && gdc.associatedGameObject != null) {
						ConstraintOnSurfaces groupDataCOS = gdc.associatedGameObject.GetComponent<ConstraintOnSurfaces>();
						if (groupDataCOS != null && groupDataCOS.allowedTaggedSurfaces != null) {
							foreach (DataConfig.HomemadeTag constraintTag in SurfaceConstraintsForGroupData[groupData.id]) {
								groupDataCOS.allowedTaggedSurfaces.Add(constraintTag);
							}
						}
					}
				}
			}

			// make Aquarium2 be able to grow algae
			GroupData aquarium2 = ___groupsData.Find(e => e.id == "Aquarium2");
			GameObject waterGO = aquarium2.associatedGameObject.transform.Find("BiodomeBase/Water/MeshColliderWater").gameObject;
			if (waterGO == null) { return; }
			if (!waterGO.TryGetComponent<HomemadeTag>(out _)) return;
			waterGO.layer = LayerMask.NameToLayer(GameConfig.layerWaterName);
			HomemadeTag surfaceTag = waterGO.AddComponent<HomemadeTag>();
			surfaceTag.homemadeTag = DataConfig.HomemadeTag.SurfaceWater;
		}

		private static PlanetLoader planetLoader = null;
		private static bool IsOnPlanet() {
			if (planetLoader == null) {
				planetLoader = Managers.GetManager<PlanetLoader>();
			}
			return planetLoader.GetCurrentPlanetData()?.GetPlanetId() == planetName;
		}

		// --- Player Movement --->
		private static float lastJetpackFactor = 1;
		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlayerMovable), nameof(PlayerMovable.UpdatePlayerMovement))]
		static void Pre_PlayerMovable_UpdatePlayerMovement(ref float[] __state, ref float ___PlayerWeight, float ____jetpackFactor, ref float ___JumpImpulse, int ____jumpStatusInAir) {
			__state = new float[] { ___PlayerWeight, ___JumpImpulse };
			lastJetpackFactor = ____jetpackFactor;

			if (IsOnPlanet()) {
				___PlayerWeight *= 0.1f;
				if (____jumpStatusInAir == 2) ___JumpImpulse *= 0.2f;
			}
		}
		[HarmonyPostfix]
		[HarmonyPatch(typeof(PlayerMovable), nameof(PlayerMovable.UpdatePlayerMovement))]
		static void Post_PlayerMovable_UpdatePlayerMovement(ref float[] __state, ref float ___PlayerWeight, ref float ___JumpImpulse) {
			___PlayerWeight = __state[0];
			___JumpImpulse = __state[1];
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlayerGroundRelation), nameof(PlayerGroundRelation.GetGroundDistance))]
		static bool PlayerGroundRelation_GetGroundDistance(ref float __result) {
			if (IsOnPlanet()) {
				if (Managers.GetManager<PlayersManager>().GetActivePlayerController().GetPlayerMovable().enabled) {
				//if (!vehicleJetpackUpdate_height.HasValue) {
					__result = 3.5f + 2f * lastJetpackFactor - 0.1f;
				} else {
					float cameraPointUpDown = Camera.main.transform.forward.y;
					float directionChangeHeight = 0;
					if (cameraPointUpDown > 0) {
						directionChangeHeight = cameraPointUpDown * 20;
					}
					if (cameraPointUpDown < -0.7) {
						directionChangeHeight = (cameraPointUpDown + 0.7f) / (0.3f) * 20;
					}

					directionChangeHeight *= Managers.GetManager<PlayersManager>().GetActivePlayerController().GetPlayerMovable()._lastMoveAxis.y;

					__result = 15 - directionChangeHeight; //15 - 5 - 0.1f;//vehicleJetpackUpdate_height.Value - 0.1f;
				}
				return false;
			}
			return true;
		}
		// <--- Player Movement ---
		// --- Vehicle Jetpack --->
		static float originalBaseForceApplied = float.NaN;
		[HarmonyPrefix]
		[HarmonyPatch(typeof(VehicleController), "OnEnable")]
		static void VehicleController_OnEnable(VehicleController __instance) {
			Rigidbody body = __instance.GetComponent<Rigidbody>();
			ActionTakeControl action = __instance.GetComponentInChildren<ActionTakeControl>();
			if (float.IsNaN(originalBaseForceApplied)) originalBaseForceApplied = action._baseForceApplied;
			log.LogFatal("OnEnable called"); // This should probably be updated to just use the anti v2.1 anti gravity thing.
			if (IsOnPlanet()) {
				action._baseForceApplied = -10;
				action._forceToUpdateWhenNotGrounded.force = action._baseForceApplied * Vector3.up;
				if (body != null) {
					body.useGravity = false;
				}
			} else {
				action._baseForceApplied = originalBaseForceApplied;
				action._forceToUpdateWhenNotGrounded.force = action._baseForceApplied * Vector3.up;
				if (body != null) body.useGravity = true;
			}
		}
		// Remove flight max speed 50% cap
		[HarmonyTranspiler]
		[HarmonyPatch(typeof(VehicleJetpack), "Update")]
		static IEnumerable<CodeInstruction> VehicleJetpack_Update(IEnumerable<CodeInstruction> instructions) {
			List<CodeInstruction> instructionsAsList = instructions.ToList();

			for (int i = 2; i < instructionsAsList.Count; i++) {
				CodeInstruction ciP2 = instructionsAsList[i - 2]; // P = Previous
				CodeInstruction ciP1 = instructionsAsList[i - 1];
				CodeInstruction ci = instructionsAsList[i];
				if ((ciP2.opcode == OpCodes.Ldfld && ciP2.operand.ToString().Contains("maxSpeedReverse")
					|| ciP1.opcode == OpCodes.Ldfld && ciP1.operand.ToString().Contains("maxSpeedForward"))
					&& ci.opcode == OpCodes.Ldc_R4 && ci.operand is float && (float)ci.operand == 0.5) {

					ci.operand = 1f;
				}
			}
			return instructionsAsList.AsEnumerable();
		}
		// <--- Vehicle Jetpack ---

		// --- Meteors --->
		static readonly Vector3 meteorCenter = new Vector3(planetPosition.x, planetPosition.y + 1000, planetPosition.z);
		static readonly Vector3 meteorSize = new Vector3(500, 5, 500);
		[HarmonyPostfix]
		[HarmonyPatch(typeof(AsteroidsHandler), nameof(AsteroidsHandler.InitAsteroidsHandler))]
		static void AsteroidsHandler_InitAsteroidsHandler(List<Collider> ___spawnBoxes, List<Collider> ___authorizedPlaces) {
			if (IsOnPlanet()) {
				GameObject goSpawn = new GameObject();
				goSpawn.AddComponent<BoxCollider>();
				BoxCollider spawnCollider = goSpawn.GetComponent<BoxCollider>();
				//spawnCollider.enabled = false;
				spawnCollider.isTrigger = true;
				spawnCollider.providesContacts = false;
				spawnCollider.center = meteorCenter;
				spawnCollider.size = meteorSize;
				___spawnBoxes.Add(spawnCollider);

				log.LogInfo(spawnCollider.bounds.min + " :: " + spawnCollider.bounds.max);

				/*GameObject goPlace = new GameObject();
				goPlace.AddComponent<SphereCollider>();
				SphereCollider placeCollider = goPlace.GetComponent<SphereCollider>();
				//placeCollider.enabled = false;
				//placeCollider.isTrigger = true;
				//placeCollider.providesContacts = false;
				placeCollider.center = new Vector3(planetPosition.x, planetPosition.y, planetPosition.z);
				placeCollider.radius = 20;
				___authorizedPlaces.Add(placeCollider);*/
			}
		}


		[HarmonyPrefix]
		[HarmonyPatch(typeof(AsteroidsHandler), "IsInAuthorizedBounds")]
		static bool AsteroidsHandler_IsInAuthorizedBounds(ref bool __result, Vector3 position) {
			if (IsOnPlanet()) {
				__result = true;
				return false;
			}
			return true;
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Asteroid), "Start")]
		static bool Asteroid_Start(
					Asteroid __instance,
					ref Vector3 ____startPoint,
					ref Vector3 ____impactPoint,
					float ___maxLiveTime,
					List<GroupItem> ___associatedGroups
		) {
			if (!IsOnPlanet()) {
				return true;
			}
			bool hitSpot = Physics.Raycast(__instance.transform.position, __instance.transform.forward, out RaycastHit raycastHit, 10000f, ~LayerMask.GetMask(GameConfig.commonIgnoredAndWater));
			if (hitSpot) return true;

			____startPoint = __instance.transform.position;
			____impactPoint = __instance.transform.position + __instance.transform.forward * 4000;

			__instance.SetFxStatuts(__instance.fxContainerTail, true);//method_Asteroid_SetFxStatuts.Invoke(__instance, new object[] { __instance.fxContainerTail, true }); //this.SetFxStatuts(__instance.fxContainerTail, true);
			__instance.SetFxStatuts(__instance.fxContainerImpact, false);//method_Asteroid_SetFxStatuts.Invoke(__instance, new object[] { __instance.fxContainerImpact, false }); //this.SetFxStatuts(__instance.fxContainerImpact, false);
			UnityEngine.Object.Destroy(__instance.gameObject, ___maxLiveTime);
			__instance.audioExplosion?.Stop();
			__instance.audioTrail?.Play();
			foreach (GroupDataItem groupDataItem in __instance.groupsSelected) {
				___associatedGroups.Add((GroupItem)GroupsHandler.GetGroupViaId(groupDataItem.id));
			}
			PlanetLoader manager = Managers.GetManager<PlanetLoader>();
			//manager.planetIsLoaded = (Action)Delegate.Combine(manager.planetIsLoaded, new Action(__instance.Destroy));
			manager.planetIsLoaded = (Action)Delegate.Combine(manager.planetIsLoaded, new Action(delegate () { UnityEngine.Object.Destroy(__instance.gameObject); }));
			return false;
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(AsteroidEventData), nameof(AsteroidEventData.GetMaxAsteroidsTotal))]
		static void AsteroidEventData_GetMaxAsteroidsTotal(ref int __result) {
			if (IsOnPlanet()) {
				__result *= 10;
			}
		}
		[HarmonyPostfix]
		[HarmonyPatch(typeof(AsteroidEventData), nameof(AsteroidEventData.GetMaxAsteroidsSimultaneous))]
		static void AsteroidEventData_GetMaxAsteroidsSimultaneous(ref int __result) {
			if (IsOnPlanet()) {
				__result *= 10;
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(MeteoHandler), "UpdateCurrentMeteoEvent")]
		static bool MeteoHandler_UpdateCurrentMeteoEvent() {
			if (IsOnPlanet()) {
				return false;
			}
			return true;
		}
		// <--- Meteors ---

		[HarmonyPostfix]
		[HarmonyPatch(typeof(GaugesConsumptionHandler), nameof(GaugesConsumptionHandler.GetOxygenConsumptionRate))]
		private static void GaugesConsumptionHandler_GetOxygenConsumptionRate(ref float __result) {
			if (IsOnPlanet()) {
				__result *= 5;
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlayerCameraShake), nameof(PlayerCameraShake.SetShaking), new Type[] {typeof(float), typeof(float), typeof(bool) })]
		static void PlayerCameraShake_SetShaking(ref float shakeValue) {
			if (IsOnPlanet()) {
				shakeValue *= 0.2f;
			}
		}

		// --- Prevent Larvae Spawning --->
		[HarmonyPrefix]
		[HarmonyPatch(typeof(PlayerLarvaeAround), "PlaceLarvae")]
		static bool PlayerLarvaeAround_PlaceLarvae() {
			return !IsOnPlanet();
		}
		// <--- Prevent Larvae Spawning ---

		/*//[HarmonyPostfix] // Doesn't work, because it's needed before the space station planet is created and that is(?) not be possible before selenea is initialized
		//[HarmonyPatch(typeof(SystemViewHandler), nameof(SystemViewHandler.Start))]
		private static void SystemViewHandler_Start(List<SpacePlanetView> ___spacePlanetViews, SpacePlanetView ___spacePlanetViewHumble) {
			GameObject planetViewSpaceStation = new GameObject();
			planetViewSpaceStation.transform.position = new Vector3(-5049.94f, -4000.50f, 15.13f);
			SpacePlanetView spacePlanet = planetViewSpaceStation.AddComponent<SpacePlanetView>();
			spacePlanet.InitPlanetSpaceView(planetName);
			___spacePlanetViews.Add(spacePlanet);
		}*/
		[HarmonyPrefix]
		[HarmonyPatch(typeof(SystemViewHandler), nameof(SystemViewHandler.ZoomOnPlanet))]
		static bool SystemViewHandler_ZoomOnPlanet(PlanetData planetData, SystemViewHandler __instance, int ___zoomValueOnPlanets/*, List<SpacePlanetView> ___spacePlanetViews*/) {
			if (planetData == null) return true;
			if (planetData.GetPlanetId() != planetName) return true;

			//foreach (SpacePlanetView spacePlanetView in ___spacePlanetViews) log.LogInfo(spacePlanetView.transform.position);

			Vector3 vector = new Vector3(-39.7284f, 0.1491f, 19f); //spacePlanetView.transform.position; //new Vector3(-5049.94f, -4000.50f, 15.13f);
			vector += new Vector3((float)___zoomValueOnPlanets, 0f, 0f);
			log.LogInfo(vector + " is the space station zoom spot");
			__instance.ActivateZoomTarget(vector);//AccessTools.Method(typeof(SystemViewHandler), "ActivateZoomTarget").Invoke(__instance, new object[] { vector });
			return false;
		}
		//[Error  :  HarmonyX] Failed to patch void SpaceCraft.SystemViewHandler::ZoomOnPlanet(SpaceCraft.PlanetData planetData): HarmonyLib.InvalidHarmonyPatchArgumentException: (static bool SpaceStationPlanet.Plugin::SystemViewHandler_Start(SpaceCraft.PlanetData planetData, SpaceCraft.SystemViewHandler __instance, int ___zoomValueOnPlanets, System.Collections.Generic.List<SpaceCraft.SpacePlanetView> ___spacePlanetViews)): Return type of pass through postfix static bool SpaceStationPlanet.Plugin::SystemViewHandler_Start(SpaceCraft.PlanetData planetData, SpaceCraft.SystemViewHandler __instance, int ___zoomValueOnPlanets, System.Collections.Generic.List<SpaceCraft.SpacePlanetView> ___spacePlanetViews) does not match type of its first parameter
		//at HarmonyLib.Public.Patching.HarmonyManipulator.WritePostfixes (HarmonyLib.Internal.Util.ILEmitter+Label returnLabel) [0x0035a] in <474744d65d8e460fa08cd5fd82b5d65f>:0
		//at HarmonyLib.Public.Patching.HarmonyManipulator.WriteImpl () [0x00234] in <474744d65d8e460fa08cd5fd82b5d65f>:0
		//[Error  : Unity Log] InvalidHarmonyPatchArgumentException: (static bool SpaceStationPlanet.Plugin::SystemViewHandler_Start(SpaceCraft.PlanetData planetData, SpaceCraft.SystemViewHandler __instance, int ___zoomValueOnPlanets, System.Collections.Generic.List<SpaceCraft.SpacePlanetView> ___spacePlanetViews)): Return type of pass through postfix static bool SpaceStationPlanet.Plugin::SystemViewHandler_Start(SpaceCraft.PlanetData planetData, SpaceCraft.SystemViewHandler __instance, int ___zoomValueOnPlanets, System.Collections.Generic.List<SpaceCraft.SpacePlanetView> ___spacePlanetViews) does not match type of its first parameter

		static Color? defaultMapBackgroundColor;
		[HarmonyPrefix]
		[HarmonyPatch(typeof(UiWindowMap), nameof(UiWindowMap.OnOpen))]
		static void UiWindowMap_OnOpen(Camera ___cameraMap) {
			defaultMapBackgroundColor ??= new Color(___cameraMap.backgroundColor.r, ___cameraMap.backgroundColor.g, ___cameraMap.backgroundColor.b, ___cameraMap.backgroundColor.a);

			if (!IsOnPlanet()) {
				___cameraMap.backgroundColor = defaultMapBackgroundColor.Value;
			} else {
				___cameraMap.backgroundColor = Color.black;
			}
		}


		
	}
}
