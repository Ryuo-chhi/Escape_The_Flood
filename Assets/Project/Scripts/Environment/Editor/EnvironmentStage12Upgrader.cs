#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using EscapeTheFlood.Environment;

namespace EscapeTheFlood.Environment.Editor
{
    /// <summary>
    /// Non-destructive, idempotent Unity Editor tool for Member 2 (Environment & Level Platforms):
    /// - Floor 1 (Zone 1): Preserves manual Floor 1 -> Floor 2 Half-Turn stair + easy warm-up jump.
    /// - Floor 2 (Zone 2): Removes stair; splits Kitchen (Right) & Living Room (Left) with a center
    ///   dividing wall (High Pass Opening + Low Flooded Swim Pass, no doors), 6-step calibrated furniture
    ///   climb, and a dynamic water-lifted FloatingPlatform.
    /// - Floor 3 (Zone 3): Removes stair; splits Bedroom (Left) & Office (Right) with a center dividing
    ///   wall (High Pass Opening, no doors), furniture climb, narrow cross-beam, and 2 CrumblingPlatform
    ///   rafters leading through the carved Rooftop opening to Finish Pad.
    /// - Automatically carves upper-floor slab openings, room ceilings (Living/Office), and Bedroom sub-floor.
    /// - Applies Stage 2 textured URP materials, Storm interior-to-rooftop lighting, back-wall seam seal,
    ///   and FrontInvisibleBarrier camera fix.
    /// </summary>
    public static class EnvironmentStage12Upgrader
    {
        private const string TestingScenePath = "Assets/Project/Scenes/TestScenes/TestingBuilding.unity";
        private const string EnvMaterialsDir = "Assets/Project/Materials/Environment";
        private const string EnvModelsDir = "Assets/Project/Models/Environment";

        // Verified LowPolyInteriorsFree furniture prefabs
        private const string WorkbenchPrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/20_Utility/SM_LPI_Util_Workbench_01.prefab";
        private const string StorageBoxPrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/06_Storage/SM_LPI_Storage_Box_01.prefab";
        private const string DiningTablePrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/05_Tables/SM_LPI_Table_Dining_01.prefab";
        private const string SideboardPrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/06_Storage/SM_LPI_Storage_Sideboard_01.prefab";
        private const string CabinetPrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/06_Storage/SM_LPI_Storage_Cabinet_01.prefab";
        private const string BookcasePrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/06_Storage/SM_LPI_Storage_Bookcase_01.prefab";
        private const string WardrobePrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/06_Storage/SM_LPI_Storage_Wardrobe_01.prefab";
        private const string BedPrefabPath = "Assets/LowPolyInteriorsFree/Prefabs/07_Bedroom/SM_LPI_Bed_Base_01.prefab";

        // Verified project environment textures
        private const string ConcreteTexPath = "Assets/Project/Textures/Environment/concrete.jpg";
        private const string InterFloorTexPath = "Assets/Project/Textures/Environment/oak-herringbone-floor.jpg";
        private const string RafterWoodTexPath = "Assets/Project/Textures/Environment/table-wood.jpg";
        private const string WallTexPath = "Assets/Project/Textures/Environment/Wall_Texture.jpg";

        // Container names (replaced cleanly on re-run so tool is idempotent)
        private const string Zone1RouteName = "Stage1_Zone1_PlatformRoute";
        private const string Zone2RouteName = "Stage1_Zone2_PlatformRoute";
        private const string Zone3RouteName = "Stage1_Zone3_PlatformRoute";
        private const string SeamSealName = "Stage1_CenterBackSeamWall";
        private const string LightingRootName = "Stage2_EnvironmentLighting";

        private const float SlabThickness = 0.35f;

        private static readonly string[] FloorTileKeywords =
        {
            "struct_floor", "floor_plank", "floor_parquet", "floor_tile", "floor_block"
        };

        [MenuItem("Tools/Escape The Flood/Apply Stage 1 & 2 Upgrade (TestingBuilding Scene)")]
        public static void ApplyToTestingBuildingScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!System.IO.File.Exists(TestingScenePath))
            {
                EditorUtility.DisplayDialog("Scene Not Found", $"Could not find '{TestingScenePath}'.", "OK");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestingScenePath, OpenSceneMode.Single);
            if (ApplyUpgradeToScene(scene))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, TestingScenePath);
            }
        }

        [MenuItem("Tools/Escape The Flood/Apply Stage 1 & 2 Upgrade (Active Scene)")]
        public static void ApplyToActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (ApplyUpgradeToScene(scene))
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        private static bool ApplyUpgradeToScene(Scene scene)
        {
            GameObject building = FindRootByName(scene, "ConnectedBuilding");
            if (building == null)
            {
                EditorUtility.DisplayDialog(
                    "ConnectedBuilding Not Found",
                    "Could not find a 'ConnectedBuilding' root GameObject in the active scene.",
                    "OK"
                );
                return false;
            }

            int sharkObstacleLayer = LayerMask.NameToLayer("SharkObstacle");
            if (sharkObstacleLayer < 0) sharkObstacleLayer = 0;

            Transform f1 = building.transform.Find("Floor1_Zone1_Basement");
            Transform f2 = building.transform.Find("Floor2_Zone2_LivingDining");
            Transform f3 = building.transform.Find("Floor3_Zone3_UpperFloor");
            Transform roof = building.transform.Find("Rooftop_Finish");

            if (f1 == null || f2 == null || f3 == null || roof == null)
            {
                EditorUtility.DisplayDialog(
                    "Unexpected Building Hierarchy",
                    "ConnectedBuilding is missing one of: Floor1_Zone1_Basement, Floor2_Zone2_LivingDining, Floor3_Zone3_UpperFloor, Rooftop_Finish.",
                    "OK"
                );
                return false;
            }

            Bounds b1 = CalculateRoomBoundsOnly(f1.gameObject);
            Bounds b2 = CalculateRoomBoundsOnly(f2.gameObject);
            Bounds b3 = CalculateRoomBoundsOnly(f3.gameObject);
            Bounds bRoof = CalculateHierarchyBounds(roof.gameObject);

            Bounds totalBounds = b1;
            totalBounds.Encapsulate(b2);
            totalBounds.Encapsulate(b3);
            totalBounds.Encapsulate(bRoof);

            float f1Y = b1.min.y;
            float f2Y = FindSlabTopY(f1, "InterFloorSlab_F1_F2", b2.min.y);
            float f3Y = FindSlabTopY(f2, "InterFloorSlab_F2_F3", b3.min.y);
            float roofY = FindSlabTopY(roof, "RooftopSlab", bRoof.min.y + SlabThickness);

            // Stage 2: Textured URP materials
            Material concreteMat = GetOrCreateTexturedMaterial(
                "Stage2_ConcreteSlabMat", ConcreteTexPath,
                new Color(0.72f, 0.75f, 0.78f, 1f), new Vector2(4f, 4f), smoothness: 0.15f);
            Material interFloorMat = GetOrCreateTexturedMaterial(
                "Stage2_InterFloorWoodMat", InterFloorTexPath,
                new Color(0.85f, 0.80f, 0.72f, 1f), new Vector2(6f, 4f), smoothness: 0.25f);
            Material rafterWoodMat = GetOrCreateTexturedMaterial(
                "Stage2_RafterWoodMat", RafterWoodTexPath,
                new Color(0.92f, 0.74f, 0.48f, 1f), new Vector2(2f, 1f), smoothness: 0.28f);
            Material crumblingWoodMat = GetOrCreateTexturedMaterial(
                "Stage2_CrumblingRafterMat", RafterWoodTexPath,
                new Color(0.82f, 0.52f, 0.34f, 1f), new Vector2(2f, 1f), smoothness: 0.20f);
            Material dividerWallMat = GetOrCreateTexturedMaterial(
                "Stage2_InteriorDividerWallMat", WallTexPath,
                new Color(0.76f, 0.78f, 0.80f, 1f), new Vector2(3f, 2f), smoothness: 0.12f);

            // Zone 1 (Floor 1): Keep clean Floor 1 -> Floor 2 half-turn stair + warm-up jump
            GameObject f1ManualStair = FindManualHalfTurnStair(scene);
            BuildZone1Route(f1, b1, f1Y, f1ManualStair, rafterWoodMat, sharkObstacleLayer);

            // Zone 2 (Floor 2 -> Floor 3): NO STAIR — Split Kitchen | Living Room with dividing wall,
            // 6-step calibrated furniture climb across the High Pass Opening, + FloatingPlatform raft!
            Bounds f2ExitOpening = BuildZone2SplitRoomCourse(
                f2, b2, f2Y, f3Y,
                dividerWallMat, rafterWoodMat, sharkObstacleLayer
            );

            RebuildSplitSlabWithHole(
                parent: f2,
                oldSlabName: "InterFloorSlab_F2_F3",
                newSlabName: "Stage1_InterFloorSlab_F2_F3",
                buildingBounds: totalBounds,
                topY: f3Y,
                holeBounds: f2ExitOpening,
                mat: interFloorMat,
                layer: sharkObstacleLayer
            );
            CarveCeilingInLowerFloor(f2.gameObject, f2ExitOpening);
            CarveOpeningInUpperFloor(f3.gameObject, f2ExitOpening, f3Y);

            // Zone 3 (Floor 3 -> Rooftop): NO STAIR — Split Bedroom | Office with dividing wall,
            // furniture climb across High Pass Opening + 2 CrumblingPlatform rafters to Rooftop!
            Bounds f3ExitOpening = BuildZone3SplitRoomCourse(
                f3, b3, f3Y, roofY,
                dividerWallMat, rafterWoodMat, crumblingWoodMat, sharkObstacleLayer
            );

            RebuildSplitSlabWithHole(
                parent: roof,
                oldSlabName: "RooftopSlab",
                newSlabName: "Stage1_RooftopSlab",
                buildingBounds: totalBounds,
                topY: roofY,
                holeBounds: f3ExitOpening,
                mat: concreteMat,
                layer: sharkObstacleLayer
            );
            CarveCeilingInLowerFloor(f3.gameObject, f3ExitOpening);

            // Seal center back-wall sky sliver & fix FrontInvisibleBarrier for ThirdPersonCamera
            BuildCenterBackSeamWall(building.transform, totalBounds, f1Y, roofY, concreteMat, sharkObstacleLayer);

            Bounds containmentBounds = totalBounds;
            if (f1ManualStair != null) containmentBounds.Encapsulate(CalculateHierarchyBounds(f1ManualStair));
            int fixedBarriers = FixAndFitInvisibleBarriers(building.transform, containmentBounds);

            // Stage 2: Materials & Storm Lighting Mood Pass
            int updatedSlabs = ApplyStage2SlabMaterials(building.transform, concreteMat, interFloorMat);

            GameObject finishPad = FindRootByName(scene, "Finish Pad");
            Vector3 finishPadPos = finishPad != null
                ? finishPad.transform.position
                : new Vector3(totalBounds.min.x + totalBounds.size.x * 0.25f, roofY + 0.2f, totalBounds.center.z);
            ApplyStage2LightingPass(scene, building.transform, totalBounds, f1Y, f2Y, f3Y, roofY, finishPadPos);

            AssetDatabase.SaveAssets();

            Debug.Log(
                $"[EnvironmentStage12Upgrader] Built Split-Room Vertical Obstacle Course (F2 & F3, no stairs) + Dynamic Platforms + Stage 2 polish in '{scene.name}'. " +
                $"Fixed {fixedBarriers} barrier(s), upgraded {updatedSlabs} slab/parapet renderer(s)."
            );

            EditorUtility.DisplayDialog(
                "Split-Room Obstacle Course Applied!",
                "Floor 2 & Floor 3 stairs removed and upgraded:\n\n" +
                "• Floor 1: Clean Half-Turn stair + Basement warm-up jump\n" +
                "• Floor 2 (Kitchen | Living Split): Center dividing wall with High Pass & Low Swim Pass, 6-step furniture climb, and water-lifted FloatingPlatform\n" +
                "• Floor 3 (Bedroom | Office Split): Center dividing wall with High Pass, furniture climb, narrow cross-beam, and 2 CrumblingPlatform rafters to Rooftop\n" +
                "• Carved open passages through Floor 2/3 ceilings & Floor 3/Rooftop slabs\n" +
                "• Textured URP materials & Storm interior-to-rooftop lighting\n\n" +
                "Press Play to test the new challenge!",
                "Awesome"
            );

            return true;
        }

        #region Zone 1, 2 & 3 Split-Room Vertical Courses

        private static void BuildZone1Route(
            Transform floor1,
            Bounds b1,
            float floorY,
            GameObject f1ManualStair,
            Material plankMat,
            int sharkObstacleLayer)
        {
            Transform routeRoot = RecreateContainer(floor1, Zone1RouteName);

            Transform oldStair1 = floor1.Find("Stair_F1_To_F2");
            if (f1ManualStair != null)
            {
                if (oldStair1 != null) oldStair1.gameObject.SetActive(false);
                EnsureMeshColliders(f1ManualStair, sharkObstacleLayer);
            }
            else if (oldStair1 != null)
            {
                oldStair1.gameObject.SetActive(true);
            }

            // Easy 2-step Basement warm-up jump
            float zLane = b1.min.z + b1.size.z * 0.36f;
            float xStep1 = Mathf.Lerp(b1.min.x, b1.max.x, 0.36f);
            float xStep2 = Mathf.Lerp(b1.min.x, b1.max.x, 0.54f);

            PlacePlatformPrefab(
                routeRoot, "Z1_Step1_Workbench", WorkbenchPrefabPath,
                new Vector3(xStep1, floorY, zLane),
                targetTopY: floorY + 1.45f,
                targetFootprint: new Vector2(3.0f, 2.2f),
                yRotation: 0f,
                fallbackMat: plankMat,
                layer: sharkObstacleLayer
            );

            PlacePlatformPrefab(
                routeRoot, "Z1_Step2_CrateStack", StorageBoxPrefabPath,
                new Vector3(xStep2, floorY, zLane + 0.6f),
                targetTopY: floorY + 2.65f,
                targetFootprint: new Vector2(2.6f, 2.4f),
                yRotation: 15f,
                fallbackMat: plankMat,
                layer: sharkObstacleLayer
            );
        }

        /// <summary>
        /// Floor 2 (NO STAIR): Splits Kitchen (Right) & Living Room (Left) with a center dividing wall (no doors).
        /// Player climbs Kitchen furniture -> jumps through High Pass Opening -> climbs Living Room shelves ->
        /// jumps up through the carved Floor 3 opening! Includes a water-lifted FloatingPlatform.
        /// </summary>
        private static Bounds BuildZone2SplitRoomCourse(
            Transform floor2,
            Bounds b2,
            float floor2Y,
            float floor3Y,
            Material wallMat,
            Material plankMat,
            int layer)
        {
            Transform routeRoot = RecreateContainer(floor2, Zone2RouteName);

            // Remove Floor 2 stair completely
            Transform oldStair2 = floor2.Find("Stair_F2_To_F3");
            if (oldStair2 != null) oldStair2.gameObject.SetActive(false);

            float rise = Mathf.Max(5.0f, floor3Y - floor2Y);
            float splitX = 0f;
            float passZ = b2.center.z - b2.extents.z * 0.12f;

            // 1. Center Dividing Wall (x = 0) with lowered High Pass Opening (y: +2.3m..top -> 5.5m tall!)
            //    so a 3.6m tall player standing at +2.65m has ~2.0m of clear jump headroom!
            BuildSplitRoomDividingWall(
                routeRoot, "Z2_CenterDividingWall",
                splitX: splitX,
                minZ: b2.min.z + 0.5f,
                maxZ: b2.max.z - 0.5f,
                bottomY: floor2Y,
                topY: floor3Y - SlabThickness,
                highPassCenterZ: passZ,
                highPassWidthZ: 4.6f,
                highPassBottomOffset: 2.3f,
                includeLowSwimPass: true,
                wallMat: wallMat,
                layer: layer
            );

            // 2. Room 2A (Kitchen — Right side, x > 0): 2-step climb up to +2.65m beside the wall opening
            PlacePlatformPrefab(
                routeRoot, "Z2_Step1_KitchenCounter", SideboardPrefabPath,
                new Vector3(5.4f, floor2Y, passZ - 0.8f),
                targetTopY: floor2Y + 1.45f,
                targetFootprint: new Vector2(3.2f, 2.4f),
                yRotation: 0f,
                fallbackMat: plankMat,
                layer: layer
            );

            PlacePlatformPrefab(
                routeRoot, "Z2_Step2_DiningTable", DiningTablePrefabPath,
                new Vector3(2.0f, floor2Y, passZ),
                targetTopY: floor2Y + 2.65f,
                targetFootprint: new Vector2(2.8f, 2.6f),
                yRotation: 0f,
                fallbackMat: plankMat,
                layer: layer
            );

            // Dynamic FloatingPlatform raft in Kitchen (rises with WaterBody for dynamic alternate/recovery route!)
            GameObject raft = BuildPlankPlatform(
                routeRoot, "Z2_FloatingRaft",
                centerTopPos: new Vector3(10.5f, floor2Y + 0.65f, passZ + 2.0f),
                size: new Vector3(3.4f, 0.35f, 2.6f),
                yRotation: 6f,
                mat: plankMat,
                layer: layer
            );
            FloatingPlatform fp = raft.AddComponent<FloatingPlatform>();
            fp.ConfigureBounds(floor2Y + 0.45f, floor3Y - 1.4f);

            // 3. Room 2B (Living Room — Left side, x < 0): Land cleanly through opening -> climb under open Floor 3 atrium
            BuildPlankPlatform(
                routeRoot, "Z2_Step3_PassThroughPlank",
                centerTopPos: new Vector3(-2.0f, floor2Y + 2.90f, passZ),
                size: new Vector3(2.8f, 0.32f, 2.6f),
                yRotation: 0f,
                mat: plankMat,
                layer: layer
            );

            PlacePlatformPrefab(
                routeRoot, "Z2_Step4_TallCabinet", CabinetPrefabPath,
                new Vector3(-5.4f, floor2Y, passZ + 0.3f),
                targetTopY: floor2Y + 4.35f,
                targetFootprint: new Vector2(2.8f, 2.4f),
                yRotation: 90f,
                fallbackMat: plankMat,
                layer: layer
            );

            PlacePlatformPrefab(
                routeRoot, "Z2_Step5_HighBookshelf", BookcasePrefabPath,
                new Vector3(-8.6f, floor2Y, passZ + 0.6f),
                targetTopY: floor2Y + 5.85f,
                targetFootprint: new Vector2(2.8f, 2.4f),
                yRotation: 0f,
                fallbackMat: plankMat,
                layer: layer
            );

            float exitLedgeX = -11.6f;
            float exitLedgeZ = passZ + 0.8f;
            BuildPlankPlatform(
                routeRoot, "Z2_Step6_ExitLedge",
                centerTopPos: new Vector3(exitLedgeX, floor2Y + Mathf.Min(rise - 0.85f, 7.25f), exitLedgeZ),
                size: new Vector3(3.0f, 0.34f, 2.8f),
                yRotation: 0f,
                mat: plankMat,
                layer: layer
            );

            // Clear any small room props blocking the landing near Step 1..6
            ClearBlockingPropsInBox(floor2.gameObject, new Bounds(new Vector3(-2.0f, floor2Y + 2.0f, passZ), new Vector3(24f, 4.5f, 6.0f)), floor2Y);

            // 4. Return widened Floor 3 atrium opening covering Steps 4, 5, and 6 so a 3.6m tall player NEVER bonks the ceiling!
            return new Bounds(
                new Vector3(-8.65f, floor3Y, passZ + 0.6f),
                new Vector3(9.8f, 4.0f, 5.6f)
            );
        }

        /// <summary>
        /// Floor 3 (NO STAIR): Splits Bedroom (Left) & Office (Right) with a center dividing wall (no doors).
        /// Player climbs Bedroom furniture -> crosses High Pass Opening -> jumps across narrow beam &
        /// 2 CrumblingPlatform rafters straight up through the carved Rooftop opening!
        /// </summary>
        private static Bounds BuildZone3SplitRoomCourse(
            Transform floor3,
            Bounds b3,
            float floor3Y,
            float roofY,
            Material wallMat,
            Material plankMat,
            Material crumblingMat,
            int layer)
        {
            Transform routeRoot = RecreateContainer(floor3, Zone3RouteName);

            // Remove Floor 3 stair completely
            Transform oldStair3 = floor3.Find("Stair_F3_To_Roof");
            if (oldStair3 != null) oldStair3.gameObject.SetActive(false);

            float rise = Mathf.Max(5.0f, roofY - floor3Y);
            float splitX = 0f;
            float passZ = b3.center.z - b3.extents.z * 0.10f;

            // 1. Center Dividing Wall (x = 0) with lowered High Pass Opening (y: +2.3m..top -> full jump headroom!)
            BuildSplitRoomDividingWall(
                routeRoot, "Z3_CenterDividingWall",
                splitX: splitX,
                minZ: b3.min.z + 0.5f,
                maxZ: b3.max.z - 0.5f,
                bottomY: floor3Y,
                topY: roofY - SlabThickness,
                highPassCenterZ: passZ,
                highPassWidthZ: 4.4f,
                highPassBottomOffset: 2.3f,
                includeLowSwimPass: false,
                wallMat: wallMat,
                layer: layer
            );

            // 2. Room 3A (Bedroom — Left side, x < 0): 2-step climb up to +2.65m beside the wall opening
            PlacePlatformPrefab(
                routeRoot, "Z3_Step1_BedPlatform", BedPrefabPath,
                new Vector3(-5.4f, floor3Y, passZ - 0.8f),
                targetTopY: floor3Y + 1.45f,
                targetFootprint: new Vector2(3.2f, 2.4f),
                yRotation: 0f,
                fallbackMat: plankMat,
                layer: layer
            );

            PlacePlatformPrefab(
                routeRoot, "Z3_Step2_Sideboard", SideboardPrefabPath,
                new Vector3(-2.0f, floor3Y, passZ),
                targetTopY: floor3Y + 2.65f,
                targetFootprint: new Vector2(2.8f, 2.4f),
                yRotation: 0f,
                fallbackMat: plankMat,
                layer: layer
            );

            // 3. Room 3B (Office — Right side, x > 0): Jump through opening -> climb under open Rooftop cutout!
            BuildPlankPlatform(
                routeRoot, "Z3_Step3_OfficeCrossBeam",
                centerTopPos: new Vector3(2.0f, floor3Y + 2.90f, passZ),
                size: new Vector3(2.8f, 0.30f, 2.0f),
                yRotation: 0f,
                mat: plankMat,
                layer: layer
            );

            PlacePlatformPrefab(
                routeRoot, "Z3_Step4_TallWardrobe", WardrobePrefabPath,
                new Vector3(5.4f, floor3Y, passZ + 0.3f),
                targetTopY: floor3Y + 4.35f,
                targetFootprint: new Vector2(2.6f, 2.2f),
                yRotation: 90f,
                fallbackMat: plankMat,
                layer: layer
            );

            GameObject crumbleA = BuildPlankPlatform(
                routeRoot, "Z3_Step5_CrumblingRafter_A",
                centerTopPos: new Vector3(8.6f, floor3Y + 5.85f, passZ + 0.6f),
                size: new Vector3(3.0f, 0.30f, 1.55f),
                yRotation: 5f,
                mat: crumblingMat,
                layer: layer
            );
            crumbleA.AddComponent<CrumblingPlatform>();

            float roofExitX = 11.6f;
            float roofExitZ = passZ + 0.8f;
            GameObject crumbleB = BuildPlankPlatform(
                routeRoot, "Z3_Step6_CrumblingRafter_B",
                centerTopPos: new Vector3(roofExitX, floor3Y + Mathf.Min(rise - 0.85f, 7.20f), roofExitZ),
                size: new Vector3(3.0f, 0.30f, 1.50f),
                yRotation: -4f,
                mat: crumblingMat,
                layer: layer
            );
            crumbleB.AddComponent<CrumblingPlatform>();

            // Warm spotlight accent over the Rooftop exit opening so the player immediately sees the escape!
            CreatePointLight(routeRoot, "Z3_RoofExitGuideLight",
                new Vector3(roofExitX, roofY - 1.2f, roofExitZ),
                new Color(0.55f, 1.0f, 0.78f), intensity: 3.2f, range: 12f);

            // Return widened Rooftop opening covering Steps 4, 5, and 6 so a 3.6m tall player has open sky above!
            return new Bounds(
                new Vector3(8.65f, roofY, passZ + 0.6f),
                new Vector3(9.8f, 4.0f, 5.6f)
            );
        }

        /// <summary>
        /// Builds an interior dividing wall at x = splitX splitting the floor into Left & Right rooms (no doors),
        /// with a clean High Pass Opening for vertical platforming and an optional Low Flooded Swim Pass.
        /// </summary>
        private static void BuildSplitRoomDividingWall(
            Transform parent,
            string name,
            float splitX,
            float minZ,
            float maxZ,
            float bottomY,
            float topY,
            float highPassCenterZ,
            float highPassWidthZ,
            float highPassBottomOffset,
            bool includeLowSwimPass,
            Material wallMat,
            int layer)
        {
            GameObject wallRoot = new GameObject(name);
            wallRoot.transform.SetParent(parent, false);

            float wallThickness = 0.45f;
            float fullHeight = Mathf.Max(3f, topY - bottomY);
            float passMinZ = Mathf.Clamp(highPassCenterZ - highPassWidthZ * 0.5f, minZ + 1.0f, maxZ - 1.0f);
            float passMaxZ = Mathf.Clamp(highPassCenterZ + highPassWidthZ * 0.5f, minZ + 1.0f, maxZ - 1.0f);

            // 1. Front solid wall segment (minZ -> passMinZ)
            if (passMinZ - minZ > 0.3f)
            {
                BuildSolidSlab(wallRoot.transform, "Divider_FrontSolid",
                    new Vector3(splitX, bottomY + fullHeight * 0.5f, (minZ + passMinZ) * 0.5f),
                    new Vector3(wallThickness, fullHeight, passMinZ - minZ), wallMat, layer);
            }

            // 2. Lower wall directly under the High Pass Opening (forces climbing to cross!)
            float lowerH = Mathf.Clamp(highPassBottomOffset, 1.5f, fullHeight - 2.5f);
            BuildSolidSlab(wallRoot.transform, "Divider_UnderHighPass",
                new Vector3(splitX, bottomY + lowerH * 0.5f, (passMinZ + passMaxZ) * 0.5f),
                new Vector3(wallThickness, lowerH, passMaxZ - passMinZ), wallMat, layer);

            // 3. Back wall segment (passMaxZ -> maxZ)
            if (maxZ - passMaxZ > 0.3f)
            {
                if (includeLowSwimPass && (maxZ - passMaxZ) > 3.5f)
                {
                    // Leave a 3.0m tall low flooded swim-through pass at the back-bottom
                    float swimHoleH = 3.0f;
                    float upperH = Mathf.Max(1.0f, fullHeight - swimHoleH);
                    BuildSolidSlab(wallRoot.transform, "Divider_AboveLowSwimPass",
                        new Vector3(splitX, bottomY + swimHoleH + upperH * 0.5f, (passMaxZ + maxZ) * 0.5f),
                        new Vector3(wallThickness, upperH, maxZ - passMaxZ), wallMat, layer);
                }
                else
                {
                    BuildSolidSlab(wallRoot.transform, "Divider_BackSolid",
                        new Vector3(splitX, bottomY + fullHeight * 0.5f, (passMaxZ + maxZ) * 0.5f),
                        new Vector3(wallThickness, fullHeight, maxZ - passMaxZ), wallMat, layer);
                }
            }
        }

        #endregion

        #region Stairwell Cutouts, Room Shell Carving & Containment

        private static void RebuildSplitSlabWithHole(
            Transform parent,
            string oldSlabName,
            string newSlabName,
            Bounds buildingBounds,
            float topY,
            Bounds holeBounds,
            Material mat,
            int layer)
        {
            Transform oldSlab = parent.Find(oldSlabName);
            if (oldSlab != null) oldSlab.gameObject.SetActive(false);

            Transform existingNew = parent.Find(newSlabName);
            if (existingNew != null) SafeRemoveObject(existingNew.gameObject);

            GameObject container = new GameObject(newSlabName);
            container.transform.SetParent(parent, false);

            float minX = buildingBounds.min.x;
            float maxX = buildingBounds.max.x;
            float minZ = buildingBounds.min.z;
            float maxZ = buildingBounds.max.z;
            float centerY = topY - SlabThickness * 0.5f;

            float hMinX = Mathf.Clamp(holeBounds.min.x, minX, maxX);
            float hMaxX = Mathf.Clamp(holeBounds.max.x, minX, maxX);
            float hMinZ = Mathf.Clamp(holeBounds.min.z, minZ, maxZ);
            float hMaxZ = Mathf.Clamp(holeBounds.max.z, minZ, maxZ);

            if (hMinX - minX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Left",
                    new Vector3((minX + hMinX) * 0.5f, centerY, (minZ + maxZ) * 0.5f),
                    new Vector3(hMinX - minX, SlabThickness, maxZ - minZ), mat, layer);
            }

            if (maxX - hMaxX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Right",
                    new Vector3((hMaxX + maxX) * 0.5f, centerY, (minZ + maxZ) * 0.5f),
                    new Vector3(maxX - hMaxX, SlabThickness, maxZ - minZ), mat, layer);
            }

            if (hMinZ - minZ > 0.2f && hMaxX - hMinX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Front",
                    new Vector3((hMinX + hMaxX) * 0.5f, centerY, (minZ + hMinZ) * 0.5f),
                    new Vector3(hMaxX - hMinX, SlabThickness, hMinZ - minZ), mat, layer);
            }

            if (maxZ - hMaxZ > 0.2f && hMaxX - hMinX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Back",
                    new Vector3((hMinX + hMaxX) * 0.5f, centerY, (hMaxZ + maxZ) * 0.5f),
                    new Vector3(hMaxX - hMinX, SlabThickness, maxZ - hMaxZ), mat, layer);
            }
        }

        private static void CarveCeilingInLowerFloor(GameObject lowerFloorRoot, Bounds openingBounds)
        {
            foreach (Renderer r in lowerFloorRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (IsInsideStage1OrSlab(r.transform, lowerFloorRoot.transform)) continue;

                string n = r.gameObject.name.ToLowerInvariant();
                if (!n.StartsWith("sm_lpi_room_") || n.Contains("glass")) continue;

                Bounds b = r.bounds;
                bool overlapsXZ =
                    b.max.x > openingBounds.min.x && b.min.x < openingBounds.max.x &&
                    b.max.z > openingBounds.min.z && b.min.z < openingBounds.max.z;

                if (!overlapsXZ) continue;

                CarveRoomShellHorizontalFaces(r.gameObject, stripBottom: false, bottomMaxY: 0f, stripTop: true, topMinY: b.max.y - 0.65f);
            }
        }

        private static void CarveOpeningInUpperFloor(GameObject upperFloorRoot, Bounds openingBounds, float upperFloorY)
        {
            List<GameObject> toDisable = new List<GameObject>();

            foreach (Renderer r in upperFloorRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (IsInsideStage1OrSlab(r.transform, upperFloorRoot.transform)) continue;

                string n = r.gameObject.name.ToLowerInvariant();
                Bounds b = r.bounds;
                bool overlapsXZ =
                    b.max.x > openingBounds.min.x && b.min.x < openingBounds.max.x &&
                    b.max.z > openingBounds.min.z && b.min.z < openingBounds.max.z;

                if (!overlapsXZ) continue;

                if (n.StartsWith("sm_lpi_room_") && !n.Contains("glass"))
                {
                    CarveRoomShellHorizontalFaces(r.gameObject, stripBottom: true, bottomMaxY: b.min.y + 0.55f, stripTop: false, topMinY: 0f);
                    continue;
                }

                bool isFloorTile = MatchesAnyKeyword(n, FloorTileKeywords);
                bool blocksLanding = b.min.y < upperFloorY + 3.8f && b.max.y > upperFloorY - 1.0f;

                if (isFloorTile || blocksLanding)
                {
                    toDisable.Add(r.gameObject);
                }
            }

            foreach (GameObject go in toDisable)
            {
                if (go != null) go.SetActive(false);
            }
        }

        private static void CarveRoomShellHorizontalFaces(
            GameObject roomObj,
            bool stripBottom,
            float bottomMaxY,
            bool stripTop,
            float topMinY)
        {
            MeshFilter mf = roomObj.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;

            Mesh srcMesh = mf.sharedMesh;

            if (!srcMesh.isReadable)
            {
                string assetPath = AssetDatabase.GetAssetPath(srcMesh);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                    if (importer != null && !importer.isReadable)
                    {
                        importer.isReadable = true;
                        importer.SaveAndReimport();
                        srcMesh = mf.sharedMesh;
                    }
                }
            }

            if (srcMesh == null || !srcMesh.isReadable) return;

            Vector3[] verts = srcMesh.vertices;
            Transform tr = roomObj.transform;

            Mesh carved = Object.Instantiate(srcMesh);
            carved.name = $"{roomObj.name}_CarvedShell";

            for (int sub = 0; sub < srcMesh.subMeshCount; sub++)
            {
                int[] tris = srcMesh.GetTriangles(sub);
                List<int> kept = new List<int>(tris.Length);

                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 w0 = tr.TransformPoint(verts[tris[i]]);
                    Vector3 w1 = tr.TransformPoint(verts[tris[i + 1]]);
                    Vector3 w2 = tr.TransformPoint(verts[tris[i + 2]]);

                    bool atBottom = stripBottom && w0.y <= bottomMaxY && w1.y <= bottomMaxY && w2.y <= bottomMaxY;
                    bool atTop = stripTop && w0.y >= topMinY && w1.y >= topMinY && w2.y >= topMinY;

                    if (atBottom || atTop)
                    {
                        Vector3 normal = Vector3.Cross(w1 - w0, w2 - w0).normalized;
                        if (Mathf.Abs(normal.y) > 0.75f)
                            continue;
                    }

                    kept.Add(tris[i]);
                    kept.Add(tris[i + 1]);
                    kept.Add(tris[i + 2]);
                }

                carved.SetTriangles(kept, sub);
            }

            carved.RecalculateBounds();

            if (!System.IO.Directory.Exists(EnvModelsDir))
            {
                System.IO.Directory.CreateDirectory(EnvModelsDir);
            }

            string carvedPath = $"{EnvModelsDir}/{roomObj.name}_CarvedShell.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(carvedPath) != null)
            {
                AssetDatabase.DeleteAsset(carvedPath);
            }
            AssetDatabase.CreateAsset(carved, carvedPath);

            mf.sharedMesh = carved;

            MeshCollider mc = roomObj.GetComponent<MeshCollider>();
            if (mc != null)
            {
                mc.sharedMesh = null;
                mc.sharedMesh = carved;
            }

            EditorUtility.SetDirty(roomObj);
        }

        private static void ClearBlockingPropsInBox(GameObject floorRoot, Bounds clearBox, float floorY)
        {
            List<GameObject> toDisable = new List<GameObject>();
            foreach (Renderer r in floorRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (IsInsideStage1OrSlab(r.transform, floorRoot.transform)) continue;

                string n = r.gameObject.name.ToLowerInvariant();
                if (n.StartsWith("sm_lpi_room_") || MatchesAnyKeyword(n, FloorTileKeywords)) continue;

                Bounds b = r.bounds;
                bool overlapsXZ =
                    b.max.x > clearBox.min.x && b.min.x < clearBox.max.x &&
                    b.max.z > clearBox.min.z && b.min.z < clearBox.max.z;

                if (overlapsXZ && b.min.y < floorY + 4.5f && b.max.y > floorY + 0.1f)
                {
                    toDisable.Add(r.gameObject);
                }
            }

            foreach (GameObject go in toDisable)
            {
                if (go != null) go.SetActive(false);
            }
        }

        private static bool IsInsideStage1OrSlab(Transform t, Transform stopAt)
        {
            Transform cur = t;
            while (cur != null && cur != stopAt)
            {
                if (cur.name.StartsWith("Stage1_") ||
                    cur.name.StartsWith("InterFloorSlab_") ||
                    cur.name == "RooftopSlab")
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static void BuildCenterBackSeamWall(
            Transform buildingRoot,
            Bounds totalBounds,
            float bottomY,
            float topY,
            Material wallMat,
            int layer)
        {
            Transform existing = buildingRoot.Find(SeamSealName);
            if (existing != null) SafeRemoveObject(existing.gameObject);

            float height = Mathf.Max(4f, topY - bottomY);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = SeamSealName;
            wall.transform.SetParent(buildingRoot, false);
            wall.transform.position = new Vector3(0f, bottomY + height * 0.5f, totalBounds.max.z + 0.15f);
            wall.transform.localScale = new Vector3(4.5f, height, 0.4f);
            wall.layer = layer;

            Renderer r = wall.GetComponent<Renderer>();
            if (r != null && wallMat != null) r.sharedMaterial = wallMat;
        }

        private static int FixAndFitInvisibleBarriers(Transform buildingRoot, Bounds expandedBounds)
        {
            int count = 0;
            float pad = 1.2f;
            float wallThickness = 0.5f;
            float height = expandedBounds.size.y + 8f;
            float centerY = expandedBounds.min.y + height * 0.5f;

            foreach (Transform t in buildingRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                bool isBarrier =
                    n == "FrontInvisibleBarrier" ||
                    n == "BackSafetyBarrier" ||
                    n == "LeftSafetyBarrier" ||
                    n == "RightSafetyBarrier";

                if (!isBarrier) continue;

                Renderer r = t.GetComponent<Renderer>();
                if (r == null)
                {
                    MeshRenderer mr = t.gameObject.AddComponent<MeshRenderer>();
                    mr.enabled = false;
                }
                else
                {
                    r.enabled = false;
                }

                BoxCollider col = t.GetComponent<BoxCollider>();
                if (col != null)
                {
                    if (n == "FrontInvisibleBarrier")
                    {
                        t.position = new Vector3(expandedBounds.center.x, centerY, expandedBounds.min.z - pad);
                        col.size = new Vector3(expandedBounds.size.x + pad * 2f + 2f, height, wallThickness);
                    }
                    else if (n == "BackSafetyBarrier")
                    {
                        t.position = new Vector3(expandedBounds.center.x, centerY, expandedBounds.max.z + pad);
                        col.size = new Vector3(expandedBounds.size.x + pad * 2f + 2f, height, wallThickness);
                    }
                    else if (n == "LeftSafetyBarrier")
                    {
                        t.position = new Vector3(expandedBounds.min.x - pad, centerY, expandedBounds.center.z);
                        col.size = new Vector3(wallThickness, height, expandedBounds.size.z + pad * 2f + 2f);
                    }
                    else if (n == "RightSafetyBarrier")
                    {
                        t.position = new Vector3(expandedBounds.max.x + pad, centerY, expandedBounds.center.z);
                        col.size = new Vector3(wallThickness, height, expandedBounds.size.z + pad * 2f + 2f);
                    }
                }

                count++;
            }

            return count;
        }

        private static GameObject FindManualHalfTurnStair(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name.Contains("Stair_HalfTurn"))
                    return root;
            }
            return null;
        }

        private static void EnsureMeshColliders(GameObject root, int layer)
        {
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                if (mf.gameObject.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                mf.gameObject.layer = layer;
            }
        }

        #endregion

        #region Stage 2 — Materials & Storm Lighting Mood Pass

        private static int ApplyStage2SlabMaterials(
            Transform buildingRoot,
            Material concreteMat,
            Material interFloorMat)
        {
            int updated = 0;
            foreach (Renderer r in buildingRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                string name = r.gameObject.name;
                string parentName = r.transform.parent != null ? r.transform.parent.name : string.Empty;

                if (name == "BasementFoundationSlab" ||
                    name.StartsWith("Parapet_") ||
                    parentName == "RooftopSlab" ||
                    parentName == "Stage1_RooftopSlab")
                {
                    r.sharedMaterial = concreteMat;
                    updated++;
                }
                else if (parentName.StartsWith("InterFloorSlab_") ||
                         parentName.StartsWith("Stage1_InterFloorSlab_"))
                {
                    r.sharedMaterial = interFloorMat;
                    updated++;
                }
            }
            return updated;
        }

        private static void ApplyStage2LightingPass(
            Scene scene,
            Transform buildingRoot,
            Bounds totalBounds,
            float f1Y,
            float f2Y,
            float f3Y,
            float roofY,
            Vector3 finishPadPos)
        {
            Light dirLight = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Light l = root.GetComponent<Light>();
                if (l != null && l.type == LightType.Directional)
                {
                    dirLight = l;
                    break;
                }
            }

            if (dirLight != null)
            {
                dirLight.color = new Color(0.72f, 0.80f, 0.90f, 1f);
                dirLight.intensity = 0.85f;
                dirLight.shadows = LightShadows.Soft;
                dirLight.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.26f, 0.34f, 0.44f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.21f, 0.27f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.10f, 0.14f, 1f);

            Transform lightRoot = RecreateContainer(buildingRoot, LightingRootName);

            float leftX = Mathf.Lerp(totalBounds.min.x, totalBounds.max.x, 0.28f);
            float rightX = Mathf.Lerp(totalBounds.min.x, totalBounds.max.x, 0.72f);
            float centerZ = totalBounds.center.z;

            CreatePointLight(lightRoot, "Light_Z1_Emergency_Left",
                new Vector3(leftX, f1Y + 4.8f, centerZ),
                new Color(1.0f, 0.62f, 0.28f), intensity: 1.8f, range: 16f);
            CreatePointLight(lightRoot, "Light_Z1_Emergency_Right",
                new Vector3(rightX, f1Y + 5.2f, centerZ),
                new Color(1.0f, 0.66f, 0.32f), intensity: 1.9f, range: 16f);

            CreatePointLight(lightRoot, "Light_Z2_Kitchen_Right",
                new Vector3(rightX, f2Y + 5.4f, centerZ),
                new Color(1.0f, 0.82f, 0.56f), intensity: 2.6f, range: 18f);
            CreatePointLight(lightRoot, "Light_Z2_Living_Left",
                new Vector3(leftX, f2Y + 5.8f, centerZ),
                new Color(1.0f, 0.84f, 0.60f), intensity: 2.7f, range: 18f);

            CreatePointLight(lightRoot, "Light_Z3_Bedroom_Left",
                new Vector3(leftX, f3Y + 5.6f, centerZ),
                new Color(0.68f, 0.84f, 1.0f), intensity: 2.8f, range: 18f);
            CreatePointLight(lightRoot, "Light_Z3_Office_Right",
                new Vector3(rightX, f3Y + 6.4f, centerZ),
                new Color(0.75f, 0.90f, 1.0f), intensity: 3.4f, range: 20f);

            CreatePointLight(lightRoot, "Light_Roof_StormFill",
                new Vector3(totalBounds.center.x, roofY + 6.5f, centerZ),
                new Color(0.84f, 0.92f, 1.0f), intensity: 2.4f, range: 26f);
            CreatePointLight(lightRoot, "Light_Roof_FinishPadBeacon",
                new Vector3(finishPadPos.x, finishPadPos.y + 3.8f, finishPadPos.z),
                new Color(0.30f, 1.0f, 0.62f), intensity: 4.5f, range: 14f);
        }

        private static void CreatePointLight(
            Transform parent,
            string name,
            Vector3 worldPos,
            Color color,
            float intensity,
            float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        #endregion

        #region Geometry, Prefab & Material Helpers

        private static void BuildSolidSlab(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.position = pos;
            cube.transform.localScale = scale;
            cube.layer = layer;
            Renderer r = cube.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static void PlacePlatformPrefab(
            Transform parent,
            string name,
            string prefabPath,
            Vector3 baseWorldPos,
            float targetTopY,
            Vector2 targetFootprint,
            float yRotation,
            Material fallbackMat,
            int layer)
        {
            float desiredHeight = Mathf.Max(0.6f, targetTopY - baseWorldPos.y);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            GameObject container = new GameObject(name);
            container.transform.SetParent(parent, false);
            container.transform.position = new Vector3(baseWorldPos.x, baseWorldPos.y + desiredHeight * 0.5f, baseWorldPos.z);
            container.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
            container.layer = layer;

            BoxCollider col = container.AddComponent<BoxCollider>();
            col.size = new Vector3(targetFootprint.x, desiredHeight, targetFootprint.y);

            if (prefab != null)
            {
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container.transform);
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;

                foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }

                Bounds raw = CalculateHierarchyBounds(visual);
                if (raw.size.x > 0.01f && raw.size.y > 0.01f && raw.size.z > 0.01f)
                {
                    visual.transform.localScale = new Vector3(
                        targetFootprint.x / raw.size.x,
                        desiredHeight / raw.size.y,
                        targetFootprint.y / raw.size.z
                    );

                    Bounds scaled = CalculateHierarchyBounds(visual);
                    visual.transform.position += (container.transform.position - scaled.center);
                }
            }
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = "VisualFallback";
                fallback.transform.SetParent(container.transform, false);
                fallback.transform.localScale = new Vector3(targetFootprint.x, desiredHeight, targetFootprint.y);
                Object.DestroyImmediate(fallback.GetComponent<Collider>());
                Renderer r = fallback.GetComponent<Renderer>();
                if (r != null && fallbackMat != null) r.sharedMaterial = fallbackMat;
            }
        }

        private static GameObject BuildPlankPlatform(
            Transform parent,
            string name,
            Vector3 centerTopPos,
            Vector3 size,
            float yRotation,
            Material mat,
            int layer)
        {
            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = name;
            plank.transform.SetParent(parent, false);
            plank.transform.position = new Vector3(centerTopPos.x, centerTopPos.y - size.y * 0.5f, centerTopPos.z);
            plank.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
            plank.transform.localScale = size;
            plank.layer = layer;

            Renderer r = plank.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return plank;
        }

        private static Material GetOrCreateTexturedMaterial(
            string matName,
            string texturePath,
            Color tint,
            Vector2 tiling,
            float smoothness)
        {
            if (!System.IO.Directory.Exists(EnvMaterialsDir))
            {
                System.IO.Directory.CreateDirectory(EnvMaterialsDir);
            }

            string matPath = $"{EnvMaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = tiling;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform RecreateContainer(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                SafeRemoveObject(existing.gameObject);
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void SafeRemoveObject(GameObject go)
        {
            if (go == null) return;
            if (PrefabUtility.IsPartOfPrefabInstance(go) && !PrefabUtility.IsAddedGameObjectOverride(go))
            {
                go.SetActive(false);
            }
            else
            {
                Object.DestroyImmediate(go);
            }
        }

        private static GameObject FindRootByName(Scene scene, string targetName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == targetName) return root;
            }
            return null;
        }

        private static float FindSlabTopY(Transform floorParent, string slabContainerName, float fallbackY)
        {
            Transform slab = floorParent.Find("Stage1_" + slabContainerName) ?? floorParent.Find(slabContainerName);
            if (slab == null) return fallbackY;
            Bounds b = CalculateHierarchyBounds(slab.gameObject);
            return b.size.sqrMagnitude > 0.01f ? b.max.y : fallbackY;
        }

        private static Bounds CalculateRoomBoundsOnly(GameObject floorRoot)
        {
            bool initialized = false;
            Bounds b = new Bounds(floorRoot.transform.position, Vector3.zero);

            foreach (Renderer r in floorRoot.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null) continue;
                Transform t = r.transform;
                bool skip = false;
                while (t != null && t != floorRoot.transform)
                {
                    if (t.name.StartsWith("Stair_F") || t.name.StartsWith("Stage1_"))
                    {
                        skip = true;
                        break;
                    }
                    t = t.parent;
                }
                if (skip) continue;

                if (!initialized)
                {
                    b = r.bounds;
                    initialized = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }

            return initialized ? b : CalculateHierarchyBounds(floorRoot);
        }

        private static Bounds CalculateHierarchyBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.zero);
            }

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }

        private static bool MatchesAnyKeyword(string value, string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (value.Contains(keywords[i])) return true;
            }
            return false;
        }

        #endregion
    }
}
#endif
