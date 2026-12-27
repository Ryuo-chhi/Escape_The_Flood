using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using EscapeTheFlood.Audio;
using EscapeTheFlood.Player;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Water.Tests
{
    public class WaterVisualsTests
    {
        private GameObject waterGo;
        private GameObject cameraGo;
        private GameObject playerGo;
        private WaterBody waterBody;
        private Camera testCamera;
        private PlayerMovement playerMovement;
        private UnderwaterVisualController visualController;
        private WaterVFXController vfxController;

        [SetUp]
        public void SetUp()
        {
            waterGo = new GameObject("Test_WaterBody");
            BoxCollider col = waterGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(20f, 10f, 20f);
            waterBody = waterGo.AddComponent<WaterBody>();
            waterBody.SetWaterLevel(5f);

            cameraGo = new GameObject("Test_Camera");
            testCamera = cameraGo.AddComponent<Camera>();

            playerGo = new GameObject("Test_Player");
            playerGo.AddComponent<CharacterController>();
            playerMovement = playerGo.AddComponent<PlayerMovement>();

            visualController = waterGo.AddComponent<UnderwaterVisualController>();
            visualController.SetReferences(waterBody, playerMovement, testCamera);

            vfxController = waterGo.AddComponent<WaterVFXController>();
            vfxController.SetReferences(waterBody, playerMovement);
        }

        [TearDown]
        public void TearDown()
        {
            if (waterGo != null) Object.DestroyImmediate(waterGo);
            if (cameraGo != null) Object.DestroyImmediate(cameraGo);
            if (playerGo != null) Object.DestroyImmediate(playerGo);
        }

        [Test]
        public void EvaluateCameraSubmerged_TrueOnlyWhenBelowSurfaceAndInsideBounds()
        {
            float surfaceY = waterBody.CurrentWaterY;

            // Inside XZ bounds and clearly below water surface -> submerged
            cameraGo.transform.position = new Vector3(0f, surfaceY - 1.0f, 0f);
            Assert.IsTrue(visualController.EvaluateCameraSubmerged(), "Camera below surface inside bounds should be submerged.");

            // Inside XZ bounds but above water surface -> dry
            cameraGo.transform.position = new Vector3(0f, surfaceY + 1.0f, 0f);
            Assert.IsFalse(visualController.EvaluateCameraSubmerged(), "Camera above surface should not be submerged.");

            // Below water surface but far outside horizontal building bounds -> dry
            cameraGo.transform.position = new Vector3(100f, surfaceY - 1.0f, 100f);
            Assert.IsFalse(visualController.EvaluateCameraSubmerged(), "Camera outside horizontal water bounds should not be submerged.");
        }

        [Test]
        public void EvaluateLowBreathUrgency_ScalesCleanlyBelowThreshold()
        {
            // Default breath is 100/100 -> urgency must be 0
            Assert.AreEqual(0f, visualController.EvaluateLowBreathUrgency(), 0.001f);

            // Drop breath to 12.5% (halfway under the 25% threshold) -> urgency = 0.5
            SetPrivateField(playerMovement, "currentBreath", 12.5f);
            Assert.AreEqual(0.5f, visualController.EvaluateLowBreathUrgency(), 0.01f);

            // Drop breath to 0% -> urgency = 1.0
            SetPrivateField(playerMovement, "currentBreath", 0f);
            Assert.AreEqual(1.0f, visualController.EvaluateLowBreathUrgency(), 0.001f);
        }

        [Test]
        public void WaterVFXController_EmitSplash_RaisesAudioEventHook()
        {
            Vector3 capturedPos = Vector3.zero;
            bool capturedEntry = false;
            int callCount = 0;

            vfxController.OnPlayerSplash += (pos, isEntry) =>
            {
                capturedPos = pos;
                capturedEntry = isEntry;
                callCount++;
            };

            Vector3 expectedPos = new Vector3(2f, 5.05f, -3f);
            vfxController.EmitSplash(expectedPos, true);

            Assert.AreEqual(1, callCount);
            Assert.AreEqual(expectedPos, capturedPos);
            Assert.IsTrue(capturedEntry);
        }

        [Test]
        public void WaterBody_ZonePacing_IncreasesSpeedInZonesTwoAndThree()
        {
            // maxHeight defaults to 30f, floorY defaults to -4.16f
            float floor = waterBody.FloorY;
            float baseSpeed = waterBody.RiseSpeed;

            // Zone 1 (< 35% of 30m)
            waterBody.SetWaterLevel(floor + 2f);
            Assert.AreEqual(1, waterBody.CurrentZone);
            Assert.AreEqual(baseSpeed, waterBody.EffectiveRiseSpeed, 0.001f);

            // Zone 2 (35%..70% of 30m)
            waterBody.SetWaterLevel(floor + 15f);
            Assert.AreEqual(2, waterBody.CurrentZone);
            Assert.Greater(waterBody.EffectiveRiseSpeed, baseSpeed);

            // Zone 3 (>= 70% of 30m)
            waterBody.SetWaterLevel(floor + 24f);
            Assert.AreEqual(3, waterBody.CurrentZone);
            Assert.Greater(waterBody.EffectiveRiseSpeed, baseSpeed * 1.5f);
        }

        [Test]
        public void MainParkourScene_AudioManager_HasAllWaterAndBreathClipsAssigned()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Project/Scenes/Main_Parkour.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "Main_Parkour.unity should open cleanly.");

            AudioManager audioManager = Object.FindAnyObjectByType<AudioManager>();
            Assert.IsNotNull(audioManager, "AudioManager must exist in Main_Parkour.unity.");

            AssertValidClip(audioManager, "ambienceLoop", "amb_storm_loop");
            AssertValidClip(audioManager, "floodLoop", "amb_flood_loop");
            AssertValidClip(audioManager, "splashIn", "sfx_splash_in");
            AssertValidClip(audioManager, "splashOut", "sfx_splash_out");
            AssertValidClip(audioManager, "heartbeatLoop", "sfx_heartbeat_loop");
            AssertValidClip(audioManager, "surfaceGasp", "sfx_gasp");

            AudioClip[] thunderClips = GetPrivateField<AudioClip[]>(audioManager, "thunderClips");
            Assert.IsNotNull(thunderClips);
            Assert.GreaterOrEqual(thunderClips.Length, 1, "thunderClips should have at least 1 clip.");
            Assert.IsNotNull(thunderClips[0]);
            Assert.Greater(thunderClips[0].length, 0.5f);

            AudioClip[] swimClips = GetPrivateField<AudioClip[]>(audioManager, "swimStrokeClips");
            Assert.IsNotNull(swimClips);
            Assert.GreaterOrEqual(swimClips.Length, 1, "swimStrokeClips should have at least 1 clip.");
            Assert.IsNotNull(swimClips[0]);
            Assert.Greater(swimClips[0].length, 0.1f);
        }

        private static void AssertValidClip(AudioManager manager, string fieldName, string expectedName)
        {
            AudioClip clip = GetPrivateField<AudioClip>(manager, fieldName);
            Assert.IsNotNull(clip, $"AudioManager.{fieldName} must be assigned.");
            Assert.AreEqual(expectedName, clip.name, $"AudioManager.{fieldName} clip name mismatch.");
            Assert.Greater(clip.length, 0.1f, $"AudioManager.{fieldName} must have valid audio duration.");
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
