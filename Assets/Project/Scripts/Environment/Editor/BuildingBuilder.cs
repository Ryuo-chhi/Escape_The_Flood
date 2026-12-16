#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using EscapeTheFlood.GameCore;
using EscapeTheFlood.Player;
using EscapeTheFlood.UI;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Environment.Editor
{
    /// <summary>
    /// Deterministic Unity Editor builder that connects LowPolyInteriorsFree room prefabs
    /// into a 3-story + Rooftop cutaway survival building scaled for the 2x Player Variant,
    /// saves it as ConnectedBuilding.prefab, and wires up TestingBuilding.unity for playtesting.
    /// </summary>
    public static class BuildingBuilder
    {
        private const string TestingScenePath = "Assets/Project/Scenes/TestScenes/TestingBuilding.unity";
        private const string OutputPrefabPath = "Assets/Project/Prefabs/Environment/ConnectedBuilding.prefab";

        // LowPolyInteriorsFree asset paths
        private const string RoomGaragePath = "Assets/LowPolyInteriorsFree/Prefabs/Rooms/SM_LPI_Room_Garage.prefab";
        private const string RoomUtilityPath = "Assets/LowPolyInteriorsFree/Prefabs/Rooms/SM_LPI_Room_Utility.prefab";
        private const string RoomLivingPath = "Assets/LowPolyInteriorsFree/Prefabs/Rooms/SM_LPI_Room_Living.prefab";
        private const string RoomKitchenPath = "Assets/LowPolyInteriorsFree/Prefabs/Rooms/SM_LPI_Room_Kitchen.prefab";
        private const string RoomBedroomPath = "Assets/LowPolyInteriorsFree/Prefabs/Rooms/SM_LPI_Room_Bedroom.prefab";
        private const string RoomOfficePath = "Assets/LowPolyInteriorsFree/Prefabs/Rooms/SM_LPI_Room_Office.prefab";
        private const string StairFlightPath = "Assets/LowPolyInteriorsFree/Prefabs/03_Stairs/SM_LPI_Stair_Flight_01.prefab";
        private const string ArchitravePath = "Assets/LowPolyInteriorsFree/Prefabs/01_Structure/SM_LPI_Struct_Architrave_01.prefab";

        // Project gameplay prefab paths
        private const string PlayerPrefabPath = "Assets/Project/Prefabs/Player/Player Variant.prefab";
        private const string WaterPrefabPath = "Assets/Project/Prefabs/Water/Simple Cartoon Water.prefab";
        private const string SharkPrefabPath = "Assets/Project/Prefabs/Enemy/Shark_Root.prefab";
        private const string FinishPadPrefabPath = "Assets/Project/Prefabs/Rescue/Finish Pad.prefab";
        private const string FloorSlabMaterialPath = "Assets/Project/Materials/Environment";

        // Scale matched to 2x Player Variant (~3.4m tall, 2.8m jump, 7m camera distance)
        private const float RoomScale = 2.6f;
        private const float SlabThickness = 0.35f;
        private const float ParapetHeight = 1.4f;
        private const float WallThickness = 0.5f;

        private struct FloorSpec
        {
            public string ZoneName;
            public string LeftRoomPath;
            public string RightRoomPath;
            public bool StairOnRight; // true = stair climbs on Right (+X) side, false = Left (-X) side
        }

        private struct BuiltFloorInfo
        {
            public GameObject Root;
            public GameObject LeftRoom;
            public GameObject RightRoom;
            public Bounds CombinedBounds;
            public float FloorY;
            public float TopY;
        }

        private static readonly FloorSpec[] Floors = new[]
        {
            new FloorSpec
            {
                ZoneName = "Floor1_Zone1_Basement",
                LeftRoomPath = RoomGaragePath,
                RightRoomPath = RoomUtilityPath,
                StairOnRight = true
            },
            new FloorSpec
            {
                ZoneName = "Floor2_Zone2_LivingDining",
                LeftRoomPath = RoomLivingPath,
                RightRoomPath = RoomKitchenPath,
                StairOnRight = false
            },
            new FloorSpec
            {
                ZoneName = "Floor3_Zone3_UpperFloor",
                LeftRoomPath = RoomBedroomPath,
                RightRoomPath = RoomOfficePath,
                StairOnRight = true
            }
        };

        private static readonly string[] SmallClutterKeywords =
        {
            "book", "cup", "mug", "plate", "bowl", "glass", "wine", "bottle", "fork", "knife",
            "spoon", "pan", "pot", "picture", "frame", "clock", "lamp", "plant", "vase", "candle",
            "pillow", "cushion", "rug", "carpet", "curtain", "towel", "paper", "pen", "mouse",
            "keyboard", "trophy", "toy", "plush", "broom", "mop", "basket", "trash", "bin",
            "hanger", "cloth", "shoe", "decor", "food", "fruit", "bread", "jar", "can", "box_small",
            "cam", "eye", "aim"
        };

        private static readonly string[] FloorTileKeywords =
        {
            "struct_floor", "floor_plank", "floor_parquet", "floor_tile", "floor_block"
        };

        [MenuItem("Tools/Escape The Flood/Build Connected Building (TestingBuilding Scene)")]
        public static void BuildInTestingScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene;
            if (System.IO.File.Exists(TestingScenePath))
            {
                scene = EditorSceneManager.OpenScene(TestingScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            }

            BuildSceneContents(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TestingScenePath);

            Debug.Log($"[BuildingBuilder] Built ConnectedBuilding prefab at '{OutputPrefabPath}' and wired playable scene at '{TestingScenePath}'.");
            EditorUtility.DisplayDialog(
                "Connected Building Built!",
                "ConnectedBuilding.prefab has been created and TestingBuilding.unity is ready to press Play!\n\n" +
                "• 3 Floors + Rooftop (Garage+Utility → Living+Kitchen → Bedroom+Office → Roof)\n" +
                "• Zig-zag stairs with smooth ramps & carved floor openings\n" +
                "• Player, ThirdPersonCamera, WaterBody, Shark, Finish Pad, GameManager & HUD wired.",
                "Awesome"
            );
        }

        [MenuItem("Tools/Escape The Flood/Build Connected Building Prefab Only (Active Scene)")]
        public static void BuildPrefabInActiveScene()
        {
            GameObject existing = GameObject.Find("ConnectedBuilding");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            GameObject building = AssembleBuilding(out _, out _, out _);
            SaveBuildingPrefab(building);
            Selection.activeGameObject = building;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[BuildingBuilder] Built and saved '{OutputPrefabPath}' in active scene.");
        }

        private static void BuildSceneContents(Scene scene)
        {
            // Clear existing root objects except Directional Light and Main Camera
            GameObject mainCamObj = null;
            GameObject dirLightObj = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<Camera>() != null && mainCamObj == null)
                {
                    mainCamObj = root;
                    continue;
                }

                Light l = root.GetComponent<Light>();
                if (l != null && l.type == LightType.Directional && dirLightObj == null)
                {
                    dirLightObj = root;
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(root);
            }

            if (dirLightObj == null)
            {
                dirLightObj = new GameObject("Directional Light");
                Light light = dirLightObj.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                light.shadows = LightShadows.Soft;
            }
            dirLightObj.transform.SetPositionAndRotation(new Vector3(12f, 25f, -18f), Quaternion.Euler(42f, -28f, 0f));

            // 1. Assemble the connected 3-story + rooftop building
            GameObject buildingRoot = AssembleBuilding(out Bounds totalBounds, out Vector3 playerSpawnPos, out Vector3 finishPadPos);

            // 2. Save reusable prefab
            SaveBuildingPrefab(buildingRoot);

            // 3. Instantiate Player Variant
            GameObject playerObj = InstantiatePrefabSafe(PlayerPrefabPath, "Player");
            if (playerObj != null)
            {
                playerObj.transform.position = playerSpawnPos;
                playerObj.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }

            // 4. Configure Main Camera with ThirdPersonCamera
            if (mainCamObj == null)
            {
                mainCamObj = new GameObject("Main Camera");
                mainCamObj.tag = "MainCamera";
                mainCamObj.AddComponent<Camera>();
                mainCamObj.AddComponent<AudioListener>();
            }

            ThirdPersonCamera tpc = mainCamObj.GetComponent<ThirdPersonCamera>();
            if (tpc == null) tpc = mainCamObj.AddComponent<ThirdPersonCamera>();
            SimpleFollowCamera sfc = mainCamObj.GetComponent<SimpleFollowCamera>();
            if (sfc != null) UnityEngine.Object.DestroyImmediate(sfc);

            if (playerObj != null)
            {
                SerializedObject tpcSO = new SerializedObject(tpc);
                SerializedProperty targetProp = tpcSO.FindProperty("target");
                if (targetProp != null) targetProp.objectReferenceValue = playerObj.transform;
                tpcSO.ApplyModifiedPropertiesWithoutUndo();
            }
            mainCamObj.transform.position = playerSpawnPos + new Vector3(0f, 4f, -10f);
            mainCamObj.transform.LookAt(playerSpawnPos + Vector3.up * 2.5f);

            // 5. Instantiate and size WaterBody to the building footprint
            GameObject waterObj = InstantiatePrefabSafe(WaterPrefabPath, "FloodWater");
            if (waterObj != null)
            {
                float waterWidth = totalBounds.size.x + 2f;
                float waterDepth = totalBounds.size.z + 2f;
                float waterFloorY = totalBounds.min.y - 0.5f;
                float waterMaxHeight = (totalBounds.max.y - waterFloorY) - 1.5f;

                waterObj.transform.position = new Vector3(totalBounds.center.x, waterFloorY + 0.5f, totalBounds.center.z);
                waterObj.transform.localScale = new Vector3(waterWidth, 1f, waterDepth);

                WaterBody waterBody = waterObj.GetComponent<WaterBody>();
                if (waterBody != null)
                {
                    SerializedObject wbSO = new SerializedObject(waterBody);
                    SetFloatProp(wbSO, "floorY", waterFloorY);
                    SetFloatProp(wbSO, "maxHeight", Mathf.Max(10f, waterMaxHeight));
                    SetFloatProp(wbSO, "riseSpeed", 0.35f);
                    SetFloatProp(wbSO, "currentHeight", 0.4f);
                    SetBoolProp(wbSO, "isRising", true);
                    wbSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 6. Instantiate Shark inside the lower/mid flooded interior
            GameObject sharkObj = InstantiatePrefabSafe(SharkPrefabPath, "Shark_Root");
            if (sharkObj != null)
            {
                sharkObj.transform.position = new Vector3(
                    totalBounds.center.x + totalBounds.extents.x * 0.35f,
                    totalBounds.min.y + 3.0f,
                    totalBounds.center.z
                );
            }

            // 7. Instantiate Finish Pad on the Rooftop
            GameObject finishObj = InstantiatePrefabSafe(FinishPadPrefabPath, "Finish Pad");
            WinTrigger winTrigger = null;
            if (finishObj != null)
            {
                finishObj.transform.position = finishPadPos;
                winTrigger = finishObj.GetComponentInChildren<WinTrigger>();
            }

            // 8. Wire GameManager + PlayerHUD + EventSystem
            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            SerializedObject gmSO = new SerializedObject(gm);
            if (playerObj != null)
            {
                SerializedProperty pProp = gmSO.FindProperty("player");
                if (pProp != null) pProp.objectReferenceValue = playerObj.GetComponent<PlayerMovement>();
            }
            if (winTrigger != null)
            {
                SerializedProperty wProp = gmSO.FindProperty("winTrigger");
                if (wProp != null) wProp.objectReferenceValue = winTrigger;
            }
            gmSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject hudObj = new GameObject("PlayerHUD_Manager");
            PlayerHUD hud = hudObj.AddComponent<PlayerHUD>();
            hud.GenerateRuntimeHUD();

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                esObj.AddComponent<InputSystemUIInputModule>();
#else
                esObj.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        private static GameObject AssembleBuilding(out Bounds totalBounds, out Vector3 playerSpawnPos, out Vector3 finishPadPos)
        {
            GameObject buildingRoot = new GameObject("ConnectedBuilding");
            int sharkObstacleLayer = LayerMask.NameToLayer("SharkObstacle");
            if (sharkObstacleLayer < 0) sharkObstacleLayer = 0;

            Material slabMat = CreateDefaultMaterial("BuildingSlabMat", new Color(0.28f, 0.30f, 0.33f));
            Material parapetMat = CreateDefaultMaterial("BuildingParapetMat", new Color(0.36f, 0.38f, 0.42f));

            List<BuiltFloorInfo> builtFloors = new List<BuiltFloorInfo>();
            float currentFloorY = 0f;
            float backWallZ = 0f;

            // --- Phase 1: Instantiate, orient, and stack all 3 floors ---
            for (int i = 0; i < Floors.Length; i++)
            {
                FloorSpec spec = Floors[i];
                GameObject floorRoot = new GameObject(spec.ZoneName);
                floorRoot.transform.SetParent(buildingRoot.transform, false);

                GameObject leftRoom = InstantiateRoom(spec.LeftRoomPath, floorRoot.transform, isRightSide: false);
                GameObject rightRoom = InstantiateRoom(spec.RightRoomPath, floorRoot.transform, isRightSide: true);

                Bounds leftBounds = CalculateHierarchyBounds(leftRoom);
                Bounds rightBounds = CalculateHierarchyBounds(rightRoom);

                // Snap Left room: max.x == 0, min.y == currentFloorY, max.z == backWallZ
                Vector3 leftOffset = new Vector3(
                    -leftBounds.max.x,
                    currentFloorY - leftBounds.min.y,
                    backWallZ - leftBounds.max.z
                );
                leftRoom.transform.position += leftOffset;

                // Snap Right room: min.x == 0 (flush seam!), min.y == currentFloorY, max.z == backWallZ
                Vector3 rightOffset = new Vector3(
                    -rightBounds.min.x,
                    currentFloorY - rightBounds.min.y,
                    backWallZ - rightBounds.max.z
                );
                rightRoom.transform.position += rightOffset;

                // Recompute snapped bounds
                leftBounds = CalculateHierarchyBounds(leftRoom);
                rightBounds = CalculateHierarchyBounds(rightRoom);
                Bounds combined = leftBounds;
                combined.Encapsulate(rightBounds);

                // Optional architectural archway trim at the center seam (x = 0)
                TryPlaceCenterArch(floorRoot.transform, combined, currentFloorY);

                float floorHeight = Mathf.Max(leftBounds.size.y, rightBounds.size.y);
                float nextFloorY = currentFloorY + floorHeight + SlabThickness;

                builtFloors.Add(new BuiltFloorInfo
                {
                    Root = floorRoot,
                    LeftRoom = leftRoom,
                    RightRoom = rightRoom,
                    CombinedBounds = combined,
                    FloorY = currentFloorY,
                    TopY = nextFloorY
                });

                currentFloorY = nextFloorY;
            }

            // Compute overall building X/Z envelope across all floors
            totalBounds = builtFloors[0].CombinedBounds;
            for (int i = 1; i < builtFloors.Count; i++)
            {
                totalBounds.Encapsulate(builtFloors[i].CombinedBounds);
            }

            // --- Phase 2: Zig-zag stairs + carved stairwell openings + structural slabs ---
            List<Bounds> stairShafts = new List<Bounds>();

            for (int i = 0; i < builtFloors.Count; i++)
            {
                BuiltFloorInfo floor = builtFloors[i];
                FloorSpec spec = Floors[i];
                float targetTopY = floor.TopY;
                float riseHeight = targetTopY - floor.FloorY;

                // Choose staircase X position near the outer side of the designated room
                float stairWidth = 3.2f;
                float stairX = spec.StairOnRight
                    ? floor.CombinedBounds.max.x - stairWidth * 0.75f
                    : floor.CombinedBounds.min.x + stairWidth * 0.75f;

                // Place stair slightly toward the back half of the room so front stays open for sightlines
                float stairCenterZ = floor.CombinedBounds.center.z + floor.CombinedBounds.extents.z * 0.15f;

                Bounds shaftBounds = BuildStaircase(
                    floor.Root.transform,
                    $"Stair_F{i + 1}_To_{(i + 1 < builtFloors.Count ? $"F{i + 2}" : "Roof")}",
                    stairX,
                    floor.FloorY,
                    targetTopY,
                    stairCenterZ,
                    climbTowardCenter: true,
                    onRightSide: spec.StairOnRight,
                    sharkObstacleLayer
                );

                stairShafts.Add(shaftBounds);

                // Carve stairwell opening in the floor ABOVE (if there is an upper room floor)
                if (i + 1 < builtFloors.Count)
                {
                    BuiltFloorInfo upperFloor = builtFloors[i + 1];
                    CarveOpeningInRoom(upperFloor.LeftRoom, shaftBounds);
                    CarveOpeningInRoom(upperFloor.RightRoom, shaftBounds);

                    // Add a clean structural bridge slab between floors (leaving the shaft open)
                    BuildSplitFloorSlab(
                        floor.Root.transform,
                        $"InterFloorSlab_F{i + 1}_F{i + 2}",
                        totalBounds.min.x,
                        totalBounds.max.x,
                        totalBounds.min.z,
                        totalBounds.max.z,
                        targetTopY - SlabThickness * 0.5f,
                        SlabThickness,
                        shaftBounds,
                        slabMat,
                        sharkObstacleLayer
                    );
                }
            }

            // --- Phase 3: Rooftop Deck with stairwell cutout & Parapet ---
            float roofY = builtFloors[builtFloors.Count - 1].TopY;
            Bounds roofShaft = stairShafts[stairShafts.Count - 1];
            GameObject roofRoot = new GameObject("Rooftop_Finish");
            roofRoot.transform.SetParent(buildingRoot.transform, false);

            BuildSplitFloorSlab(
                roofRoot.transform,
                "RooftopSlab",
                totalBounds.min.x,
                totalBounds.max.x,
                totalBounds.min.z,
                totalBounds.max.z,
                roofY - SlabThickness * 0.5f,
                SlabThickness,
                roofShaft,
                slabMat,
                sharkObstacleLayer
            );

            BuildRooftopParapet(roofRoot.transform, totalBounds, roofY, parapetMat, sharkObstacleLayer);

            // Expand totalBounds to include rooftop
            totalBounds.Encapsulate(new Vector3(totalBounds.min.x, roofY + ParapetHeight, totalBounds.min.z));
            totalBounds.Encapsulate(new Vector3(totalBounds.max.x, roofY + ParapetHeight, totalBounds.max.z));

            // --- Phase 4: Solid Ground Foundation + Exterior Containment & FrontInvisibleBarrier ---
            BuildSolidSlab(
                buildingRoot.transform,
                "BasementFoundationSlab",
                new Vector3(totalBounds.center.x, totalBounds.min.y - SlabThickness * 0.5f, totalBounds.center.z),
                new Vector3(totalBounds.size.x + 1f, SlabThickness, totalBounds.size.z + 1f),
                slabMat,
                sharkObstacleLayer
            );

            BuildInvisibleContainment(buildingRoot.transform, totalBounds, sharkObstacleLayer);

            // --- Phase 5: Auto-assign colliders & SharkObstacle layer on rooms ---
            foreach (BuiltFloorInfo floor in builtFloors)
            {
                SetupRoomColliders(floor.LeftRoom, sharkObstacleLayer);
                SetupRoomColliders(floor.RightRoom, sharkObstacleLayer);
            }

            // --- Phase 6: Compute clear spawn & finish positions ---
            BuiltFloorInfo f1 = builtFloors[0];
            playerSpawnPos = new Vector3(
                f1.CombinedBounds.min.x + f1.CombinedBounds.size.x * 0.22f,
                f1.FloorY + 0.5f,
                f1.CombinedBounds.min.z + f1.CombinedBounds.size.z * 0.35f
            );

            // Place Finish Pad on the Left side of the Rooftop (opposite the Right-side roof stair)
            finishPadPos = new Vector3(
                totalBounds.min.x + totalBounds.size.x * 0.25f,
                roofY + 0.05f,
                totalBounds.center.z
            );

            return buildingRoot;
        }

        /// <summary>
        /// Instantiates a LowPolyInteriorsFree room prefab, scales it to RoomScale, removes demo camera markers,
        /// and rotates it in 90-degree increments so its open cutaway faces Front (-Z) and Inner-Center (X=0).
        /// </summary>
        private static GameObject InstantiateRoom(string prefabPath, Transform parent, bool isRightSide)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[BuildingBuilder] Could not load room prefab at '{prefabPath}'.");
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = "MissingRoomFallback";
                fallback.transform.SetParent(parent, false);
                fallback.transform.localScale = new Vector3(10f, 8f, 10f);
                return fallback;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            // Unpack outermost prefab so we can cleanly disable camera markers and carve stairwell floor tiles
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            instance.transform.localScale = Vector3.one * RoomScale;

            // Detect the room's natural cutaway open direction from its demo camera marker (Aim -> Eye)
            float yRot = ComputeCutawayRotationY(instance, isRightSide);
            instance.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

            // Remove demo camera markers
            List<GameObject> toDestroy = new List<GameObject>();
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("roomcam") || n.Contains("cameye") || n.Contains("camaim"))
                {
                    toDestroy.Add(t.gameObject);
                }
            }
            foreach (GameObject go in toDestroy)
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }

            return instance;
        }

        private static float ComputeCutawayRotationY(GameObject room, bool isRightSide)
        {
            Transform camAim = null;
            Transform camEye = null;

            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("camaim")) camAim = t;
                else if (n.Contains("cameye")) camEye = t;
            }

            // Desired open-corner direction in world space:
            // Left room: open toward Front (-Z) and Inner-Right (+X) => (+1, 0, -1)
            // Right room: open toward Front (-Z) and Inner-Left (-X) => (-1, 0, -1)
            Vector3 desiredOpenDir = isRightSide ? new Vector3(-1f, 0f, -1f) : new Vector3(1f, 0f, -1f);

            if (camAim != null && camEye != null)
            {
                Vector3 localOpenDir = camEye.position - camAim.position;
                localOpenDir.y = 0f;
                if (localOpenDir.sqrMagnitude > 0.001f)
                {
                    float currentAngle = Mathf.Atan2(localOpenDir.x, localOpenDir.z) * Mathf.Rad2Deg;
                    float desiredAngle = Mathf.Atan2(desiredOpenDir.x, desiredOpenDir.z) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(currentAngle, desiredAngle);
                    // Snap to nearest 90 degrees so walls remain strictly axis-aligned
                    return Mathf.Round(delta / 90f) * 90f;
                }
            }

            // Default fallback if no demo camera markers exist (e.g. Garage)
            return isRightSide ? 90f : 0f;
        }

        private static Bounds BuildStaircase(
            Transform parent,
            string stairName,
            float stairX,
            float bottomY,
            float topY,
            float centerZ,
            bool climbTowardCenter,
            bool onRightSide,
            int sharkObstacleLayer)
        {
            GameObject stairRoot = new GameObject(stairName);
            stairRoot.transform.SetParent(parent, false);

            float riseHeight = topY - bottomY;
            float runLength = riseHeight * 1.15f; // Comfortable ~41-degree walkable ramp angle
            float stairWidth = 3.0f;

            // Direction of climb along X: climb from outer wall inward toward center
            float climbDirX = (onRightSide ? -1f : 1f) * (climbTowardCenter ? 1f : -1f);
            float startX = stairX - climbDirX * (runLength * 0.5f);
            float endX = stairX + climbDirX * (runLength * 0.5f);

            // Visual stair mesh from LowPolyInteriorsFree
            GameObject stairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StairFlightPath);
            if (stairPrefab != null)
            {
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(stairPrefab, stairRoot.transform);
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                visual.name = "StairVisual";

                // Remove any step colliders so CharacterController only rides our smooth ramp
                foreach (Collider col in visual.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }

                // Orient stair so its climb matches climbDirX
                visual.transform.rotation = Quaternion.Euler(0f, climbDirX > 0 ? 90f : -90f, 0f);
                Bounds rawBounds = CalculateHierarchyBounds(visual);
                if (rawBounds.size.x > 0.01f && rawBounds.size.y > 0.01f && rawBounds.size.z > 0.01f)
                {
                    // Because visual is rotated +-90 deg around Y, local X and Z swap
                    visual.transform.localScale = new Vector3(
                        stairWidth / rawBounds.size.z,
                        riseHeight / rawBounds.size.y,
                        runLength / rawBounds.size.x
                    );

                    Bounds scaledBounds = CalculateHierarchyBounds(visual);
                    Vector3 targetCenter = new Vector3(stairX, bottomY + riseHeight * 0.5f, centerZ);
                    visual.transform.position += (targetCenter - scaledBounds.center);
                }
            }

            // Smooth invisible ramp collider for buttery CharacterController climbing
            GameObject rampObj = new GameObject("StairRampCollider");
            rampObj.transform.SetParent(stairRoot.transform, false);
            rampObj.layer = sharkObstacleLayer;

            float slopeLength = Mathf.Sqrt(runLength * runLength + riseHeight * riseHeight);
            float slopeAngleDeg = Mathf.Atan2(riseHeight, runLength) * Mathf.Rad2Deg;

            rampObj.transform.position = new Vector3(stairX, bottomY + riseHeight * 0.5f - 0.12f, centerZ);
            // Pitch ramp along X axis using Z rotation
            rampObj.transform.rotation = Quaternion.Euler(0f, 0f, climbDirX > 0 ? slopeAngleDeg : -slopeAngleDeg);

            BoxCollider rampCol = rampObj.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(slopeLength + 0.6f, 0.25f, stairWidth);

            // Return stairwell shaft bounds (padded slightly for 2x player headroom)
            Bounds shaft = new Bounds(
                new Vector3(stairX, topY, centerZ),
                new Vector3(runLength + 1.8f, 3.5f, stairWidth + 1.4f)
            );
            return shaft;
        }

        /// <summary>
        /// Removes floor tiles and furniture inside the stairwell opening on the upper floor
        /// so the player can walk cleanly up onto the next floor without hitting their head or ceiling.
        /// </summary>
        private static void CarveOpeningInRoom(GameObject room, Bounds shaftBounds)
        {
            if (room == null) return;

            List<GameObject> toDisable = new List<GameObject>();
            foreach (Renderer r in room.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                string n = r.gameObject.name.ToLowerInvariant();

                // Don't delete the main room wall shell itself
                if (n.StartsWith("sm_lpi_room_") && !n.Contains("glass"))
                    continue;

                // Check horizontal overlap (XZ) with the stairwell shaft
                Bounds b = r.bounds;
                bool overlapsXZ =
                    b.max.x > shaftBounds.min.x && b.min.x < shaftBounds.max.x &&
                    b.max.z > shaftBounds.min.z && b.min.z < shaftBounds.max.z;

                if (!overlapsXZ) continue;

                // Remove floor tiles inside the shaft AND furniture blocking the landing
                bool isFloorTile = MatchesAnyKeyword(n, FloorTileKeywords);
                bool isInVerticalClearance = b.min.y < shaftBounds.max.y + 3.5f && b.max.y > shaftBounds.min.y - 1.0f;

                if (isFloorTile || isInVerticalClearance)
                {
                    toDisable.Add(r.gameObject);
                }
            }

            foreach (GameObject go in toDisable)
            {
                if (go != null) go.SetActive(false);
            }
        }

        /// <summary>
        /// Builds a solid horizontal floor/roof slab split around a rectangular stairwell opening (shaftBounds).
        /// </summary>
        private static void BuildSplitFloorSlab(
            Transform parent,
            string baseName,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float centerY,
            float thickness,
            Bounds hole,
            Material mat,
            int layer)
        {
            GameObject container = new GameObject(baseName);
            container.transform.SetParent(parent, false);

            float hMinX = Mathf.Clamp(hole.min.x, minX, maxX);
            float hMaxX = Mathf.Clamp(hole.max.x, minX, maxX);
            float hMinZ = Mathf.Clamp(hole.min.z, minZ, maxZ);
            float hMaxZ = Mathf.Clamp(hole.max.z, minZ, maxZ);

            // 1. Left strip (minX -> hMinX, full Z)
            if (hMinX - minX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Left",
                    new Vector3((minX + hMinX) * 0.5f, centerY, (minZ + maxZ) * 0.5f),
                    new Vector3(hMinX - minX, thickness, maxZ - minZ), mat, layer);
            }

            // 2. Right strip (hMaxX -> maxX, full Z)
            if (maxX - hMaxX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Right",
                    new Vector3((hMaxX + maxX) * 0.5f, centerY, (minZ + maxZ) * 0.5f),
                    new Vector3(maxX - hMaxX, thickness, maxZ - minZ), mat, layer);
            }

            // 3. Front strip under hole (hMinX -> hMaxX, minZ -> hMinZ)
            if (hMinZ - minZ > 0.2f && hMaxX - hMinX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Front",
                    new Vector3((hMinX + hMaxX) * 0.5f, centerY, (minZ + hMinZ) * 0.5f),
                    new Vector3(hMaxX - hMinX, thickness, hMinZ - minZ), mat, layer);
            }

            // 4. Back strip behind hole (hMinX -> hMaxX, hMaxZ -> maxZ)
            if (maxZ - hMaxZ > 0.2f && hMaxX - hMinX > 0.2f)
            {
                BuildSolidSlab(container.transform, "Slab_Back",
                    new Vector3((hMinX + hMaxX) * 0.5f, centerY, (hMaxZ + maxZ) * 0.5f),
                    new Vector3(hMaxX - hMinX, thickness, maxZ - hMaxZ), mat, layer);
            }
        }

        private static void BuildRooftopParapet(Transform parent, Bounds b, float roofY, Material mat, int layer)
        {
            float cy = roofY + ParapetHeight * 0.5f;
            // Back parapet
            BuildSolidSlab(parent, "Parapet_Back",
                new Vector3(b.center.x, cy, b.max.z + WallThickness * 0.5f),
                new Vector3(b.size.x + WallThickness * 2f, ParapetHeight, WallThickness), mat, layer);
            // Left parapet
            BuildSolidSlab(parent, "Parapet_Left",
                new Vector3(b.min.x - WallThickness * 0.5f, cy, b.center.z),
                new Vector3(WallThickness, ParapetHeight, b.size.z), mat, layer);
            // Right parapet
            BuildSolidSlab(parent, "Parapet_Right",
                new Vector3(b.max.x + WallThickness * 0.5f, cy, b.center.z),
                new Vector3(WallThickness, ParapetHeight, b.size.z), mat, layer);
        }

        private static void BuildInvisibleContainment(Transform parent, Bounds b, int layer)
        {
            GameObject container = new GameObject("ContainmentBarriers");
            container.transform.SetParent(parent, false);

            float height = b.size.y + 8f;
            float centerY = b.min.y + height * 0.5f;

            // FrontInvisibleBarrier (renderer disabled so ThirdPersonCamera ignores it!)
            CreateInvisibleBarrier(container.transform, "FrontInvisibleBarrier",
                new Vector3(b.center.x, centerY, b.min.z - WallThickness * 0.5f),
                new Vector3(b.size.x + 2f, height, WallThickness), layer);

            // Back, Left, Right invisible safety containment so shark/player never clip out of seams
            CreateInvisibleBarrier(container.transform, "BackSafetyBarrier",
                new Vector3(b.center.x, centerY, b.max.z + WallThickness * 0.5f),
                new Vector3(b.size.x + 2f, height, WallThickness), layer);

            CreateInvisibleBarrier(container.transform, "LeftSafetyBarrier",
                new Vector3(b.min.x - WallThickness * 0.5f, centerY, b.center.z),
                new Vector3(WallThickness, height, b.size.z + 2f), layer);

            CreateInvisibleBarrier(container.transform, "RightSafetyBarrier",
                new Vector3(b.max.x + WallThickness * 0.5f, centerY, b.center.z),
                new Vector3(WallThickness, height, b.size.z + 2f), layer);
        }

        private static void CreateInvisibleBarrier(Transform parent, string name, Vector3 pos, Vector3 size, int layer)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = layer;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = size;
            // ThirdPersonCamera ignores colliders whose Renderer exists and is disabled
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.enabled = false;
        }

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

        private static void TryPlaceCenterArch(Transform parent, Bounds floorBounds, float floorY)
        {
            GameObject archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArchitravePath);
            if (archPrefab == null) return;

            GameObject arch = (GameObject)PrefabUtility.InstantiatePrefab(archPrefab, parent);
            arch.name = "CenterSeamTrim";
            arch.transform.localScale = Vector3.one * RoomScale;
            arch.transform.position = new Vector3(0f, floorY, floorBounds.max.z - 0.5f);
        }

        private static void SetupRoomColliders(GameObject room, int sharkObstacleLayer)
        {
            if (room == null) return;

            foreach (MeshFilter mf in room.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                GameObject go = mf.gameObject;
                string lower = go.name.ToLowerInvariant();

                // Skip tiny decorative clutter so player doesn't snag on cups/books/rugs
                if (MatchesAnyKeyword(lower, SmallClutterKeywords))
                    continue;

                Renderer r = go.GetComponent<Renderer>();
                if (r != null && r.bounds.size.magnitude < 0.7f)
                    continue;

                if (go.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }

                // Assign structure & large furniture to SharkObstacle so SharkAI steers around them
                if (r == null || r.bounds.size.magnitude >= 2.0f || lower.Contains("room_") || MatchesAnyKeyword(lower, FloorTileKeywords))
                {
                    go.layer = sharkObstacleLayer;
                }
            }
        }

        private static void SaveBuildingPrefab(GameObject buildingRoot)
        {
            string dir = System.IO.Path.GetDirectoryName(OutputPrefabPath);
            if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            PrefabUtility.SaveAsPrefabAssetAndConnect(buildingRoot, OutputPrefabPath, InteractionMode.AutomatedAction);
        }

        private static GameObject InstantiatePrefabSafe(string path, string fallbackName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[BuildingBuilder] Prefab not found at '{path}'. Skipping '{fallbackName}'.");
                return null;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = fallbackName;
            return inst;
        }

        private static Bounds CalculateHierarchyBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.one);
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

        private static Material CreateDefaultMaterial(string name, Color color)
        {
            if (!System.IO.Directory.Exists(FloorSlabMaterialPath))
            {
                System.IO.Directory.CreateDirectory(FloorSlabMaterialPath);
            }

            string assetPath = $"{FloorSlabMaterialPath}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader) { name = name, color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static void SetFloatProp(SerializedObject so, string propName, float val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.floatValue = val;
        }

        private static void SetBoolProp(SerializedObject so, string propName, bool val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.boolValue = val;
        }
    }
}
#endif
