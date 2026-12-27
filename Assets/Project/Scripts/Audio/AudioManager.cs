using UnityEngine;
using EscapeTheFlood.GameCore;
using EscapeTheFlood.Player;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Audio
{
    /// <summary>
    /// AudioManager: plays the level's ambience and player sounds by listening to events
    /// from the other systems (water, player, game state). It creates its own AudioSources.
    ///
    /// Sounds that other scripts already play themselves are NOT handled here:
    /// shark drone + bite (SharkAI), helicopter rotor + victory (WinTrigger), menu click (MainMenuController).
    ///
    /// Every clip is optional: if a clip is empty, that sound is simply skipped.
    /// In the menu scene, put only an Ambience / Music clip and it works as menu music.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Ambience / Music (looping)")]
        [Tooltip("Storm rain loop in the level, or music in the menu scene.")]
        [SerializeField] private AudioClip ambienceLoop;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.6f;

        [Tooltip("Optional thunder one-shots, played at random times.")]
        [SerializeField] private AudioClip[] thunderClips;
        [SerializeField, Range(0f, 1f)] private float thunderVolume = 0.8f;
        [SerializeField] private Vector2 thunderInterval = new Vector2(15f, 40f);

        [Header("Flood Water (looping)")]
        [Tooltip("Rushing water loop. Gets louder as the water gets closer to the player.")]
        [SerializeField] private AudioClip floodLoop;
        [SerializeField, Range(0f, 1f)] private float floodVolume = 0.35f;
        [Tooltip("Distance (m) between player and water surface at which the flood sound is quietest.")]
        [SerializeField] private float floodHearingRange = 12f;
        [Tooltip("Flood volume (0-1 of floodVolume) when the water is far away.")]
        [SerializeField, Range(0f, 1f)] private float floodMinFactor = 0.2f;

        [Header("Underwater Muffle")]
        [SerializeField] private float muffleCutoffUnderwater = 800f;
        [SerializeField] private float muffleCutoffAboveWater = 22000f;
        [Tooltip("How fast the muffle fades in and out (Hz per second).")]
        [SerializeField] private float muffleFadeSpeed = 60000f;

        [Header("Water Splash")]
        [SerializeField] private AudioClip splashIn;
        [SerializeField] private AudioClip splashOut;
        [SerializeField, Range(0f, 1f)] private float splashVolume = 0.9f;

        [Header("Player Movement")]
        [Tooltip("Random footstep clips (3-4 variants sound best).")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.5f;
        [SerializeField] private float footstepInterval = 0.35f;
        [SerializeField] private AudioClip jumpClip;
        [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.7f;
        [Tooltip("Random swim stroke clips.")]
        [SerializeField] private AudioClip[] swimStrokeClips;
        [SerializeField, Range(0f, 1f)] private float swimVolume = 0.6f;
        [SerializeField] private float swimStrokeInterval = 0.6f;
        [Tooltip("Horizontal speed (m/s) needed to count as moving.")]
        [SerializeField] private float movingSpeedThreshold = 0.5f;

        [Header("Breath")]
        [Tooltip("Heartbeat loop while breath is low. Gets louder and faster as breath drops.")]
        [SerializeField] private AudioClip heartbeatLoop;
        [SerializeField, Range(0f, 1f)] private float heartbeatVolume = 0.9f;
        [SerializeField] private AudioClip surfaceGasp;
        [SerializeField, Range(0f, 1f)] private float gaspVolume = 0.9f;
        [Tooltip("Gasp plays when surfacing with breath below this (0-1).")]
        [SerializeField, Range(0f, 1f)] private float gaspBreathThreshold = 0.35f;

        [Header("Game State")]
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField, Range(0f, 1f)] private float gameOverVolume = 1f;
        [Tooltip("Ambience/flood volume multiplier after Game Over or Victory.")]
        [SerializeField, Range(0f, 1f)] private float endScreenDuck = 0.3f;

        [Header("UI")]
        [Tooltip("Click sound for PlayUIClick(). Still plays while the game is paused.")]
        [SerializeField] private AudioClip uiClick;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.8f;

        private const float FadeSpeed = 2f; // volume units per second

        private AudioSource ambienceSource;
        private AudioSource floodSource;
        private AudioSource heartbeatSource;
        private AudioSource sfxSource;
        private AudioSource footstepSource;
        private AudioSource uiSource;
        private AudioLowPassFilter muffleFilter;

        private PlayerMovement player;
        private WaterBody waterBody;
        private UnderwaterVisualController underwaterVisuals;
        private WaterVFXController waterVfx;
        private GameManager gameManager;

        private bool cameraUnderwater;
        private bool lowBreath;
        private bool gameEnded;
        private float stepTimer;
        private float swimTimer;
        private float thunderTimer;
        private Vector3 lastPlayerPosition;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            AudioListener.pause = false;

            ambienceSource = CreateSource(ambienceLoop, true);
            floodSource = CreateSource(floodLoop, true);
            heartbeatSource = CreateSource(heartbeatLoop, true);
            sfxSource = CreateSource(null, false);
            footstepSource = CreateSource(null, false);
            uiSource = CreateSource(null, false);
            uiSource.ignoreListenerPause = true;

            ResetThunderTimer();
        }

        private void Start()
        {
            if (ambienceLoop != null)
            {
                ambienceSource.volume = ambienceVolume;
                ambienceSource.Play();
            }
            if (floodLoop != null)
            {
                floodSource.volume = 0f;
                floodSource.Play();
            }
            if (heartbeatLoop != null)
            {
                heartbeatSource.volume = 0f;
                heartbeatSource.Play();
            }

            SetupMuffleFilter();
            TryConnect();
        }

        private void OnDestroy()
        {
            Disconnect();
            if (Instance == this)
            {
                Instance = null;
                AudioListener.pause = false;
            }
        }

        private void Update()
        {
            // Some systems (UnderwaterVisualController, WaterVFXController) are created at runtime,
            // so keep trying until everything is found.
            TryConnect();

            float dt = Time.unscaledDeltaTime;
            UpdateFlood(dt);
            UpdateHeartbeat(dt);
            UpdateMuffle(dt);
            UpdateAmbienceDuck(dt);

            if (!gameEnded && Time.timeScale > 0f)
            {
                UpdateMovementSounds();
                UpdateThunder();
            }
        }

        // ---------- Public helpers ----------

        /// <summary>Plays the UI click. Hook it to any Button's OnClick (works while paused).</summary>
        public void PlayUIClick()
        {
            if (uiClick != null) uiSource.PlayOneShot(uiClick, uiVolume);
        }

        /// <summary>Plays any one-shot 2D sound through the manager.</summary>
        public void PlayOneShot(AudioClip clip, float volume = 1f)
        {
            if (clip != null) sfxSource.PlayOneShot(clip, volume);
        }

        // ---------- Connecting to other systems ----------

        private void TryConnect()
        {
            if (player == null && PlayerMovement.Instance != null)
            {
                player = PlayerMovement.Instance;
                player.OnJumped += HandleJumped;
                lastPlayerPosition = player.transform.position;
            }

            if (waterBody == null && WaterBody.Instance != null)
            {
                waterBody = WaterBody.Instance;
            }

            if (underwaterVisuals == null && UnderwaterVisualController.Instance != null)
            {
                underwaterVisuals = UnderwaterVisualController.Instance;
                underwaterVisuals.OnCameraSubmergedChanged += HandleCameraSubmergedChanged;
                underwaterVisuals.OnLowBreathWarningChanged += HandleLowBreathChanged;
                cameraUnderwater = underwaterVisuals.IsCameraUnderwater;
                lowBreath = underwaterVisuals.IsLowBreath;
            }

            if (waterVfx == null && WaterVFXController.Instance != null)
            {
                waterVfx = WaterVFXController.Instance;
                waterVfx.OnPlayerSplash += HandlePlayerSplash;
            }

            if (gameManager == null && GameManager.Instance != null)
            {
                gameManager = GameManager.Instance;
                gameManager.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void Disconnect()
        {
            if (player != null) player.OnJumped -= HandleJumped;
            if (underwaterVisuals != null)
            {
                underwaterVisuals.OnCameraSubmergedChanged -= HandleCameraSubmergedChanged;
                underwaterVisuals.OnLowBreathWarningChanged -= HandleLowBreathChanged;
            }
            if (waterVfx != null) waterVfx.OnPlayerSplash -= HandlePlayerSplash;
            if (gameManager != null) gameManager.OnStateChanged -= HandleGameStateChanged;
        }

        // ---------- Event handlers ----------

        private void HandleJumped()
        {
            if (jumpClip != null) sfxSource.PlayOneShot(jumpClip, jumpVolume);
        }

        private void HandlePlayerSplash(Vector3 position, bool isEntry)
        {
            AudioClip clip = isEntry ? splashIn : splashOut;
            if (clip == null) clip = isEntry ? splashOut : splashIn; // one clip is enough for both
            if (clip != null) AudioSource.PlayClipAtPoint(clip, position, splashVolume);
        }

        private void HandleCameraSubmergedChanged(bool submerged)
        {
            cameraUnderwater = submerged;

            // Surfacing gasp: camera came out of the water with low breath
            if (!submerged && surfaceGasp != null && player != null && !player.IsDead && player.MaxBreath > 0f)
            {
                if (player.Breath / player.MaxBreath < gaspBreathThreshold)
                {
                    sfxSource.PlayOneShot(surfaceGasp, gaspVolume);
                }
            }
        }

        private void HandleLowBreathChanged(bool isLow)
        {
            lowBreath = isLow;
        }

        private void HandleGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Paused:
                    AudioListener.pause = true;
                    break;

                case GameState.Playing:
                    AudioListener.pause = false;
                    break;

                case GameState.GameOver:
                    AudioListener.pause = false;
                    gameEnded = true;
                    lowBreath = false;
                    if (gameOverClip != null) uiSource.PlayOneShot(gameOverClip, gameOverVolume);
                    break;

                case GameState.Victory:
                    AudioListener.pause = false;
                    gameEnded = true;
                    lowBreath = false;
                    break;
            }
        }

        // ---------- Per-frame updates ----------

        private void UpdateFlood(float dt)
        {
            if (floodLoop == null) return;

            float target = 0f;
            if (waterBody != null)
            {
                float proximity = 1f;
                if (player != null && floodHearingRange > 0f)
                {
                    float distance = Mathf.Abs(player.transform.position.y - waterBody.CurrentWaterY);
                    proximity = 1f - Mathf.Clamp01(distance / floodHearingRange);
                }
                target = floodVolume * Mathf.Lerp(floodMinFactor, 1f, proximity);
                if (gameEnded) target *= endScreenDuck;
            }

            floodSource.volume = Mathf.MoveTowards(floodSource.volume, target, FadeSpeed * dt);
        }

        private void UpdateHeartbeat(float dt)
        {
            if (heartbeatLoop == null) return;

            float urgency = 0f;
            if (lowBreath && underwaterVisuals != null) urgency = underwaterVisuals.EvaluateLowBreathUrgency();

            float target = lowBreath ? heartbeatVolume * Mathf.Lerp(0.5f, 1f, urgency) : 0f;
            heartbeatSource.volume = Mathf.MoveTowards(heartbeatSource.volume, target, FadeSpeed * dt);
            heartbeatSource.pitch = Mathf.Lerp(1f, 1.35f, urgency);
        }

        private void UpdateMuffle(float dt)
        {
            if (muffleFilter == null) return;
            float target = cameraUnderwater ? muffleCutoffUnderwater : muffleCutoffAboveWater;
            muffleFilter.cutoffFrequency = Mathf.MoveTowards(muffleFilter.cutoffFrequency, target, muffleFadeSpeed * dt);
        }

        private void UpdateAmbienceDuck(float dt)
        {
            if (ambienceLoop == null) return;
            float target = gameEnded ? ambienceVolume * endScreenDuck : ambienceVolume;
            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, target, FadeSpeed * dt);
        }

        private void UpdateMovementSounds()
        {
            if (player == null || player.IsDead)
            {
                return;
            }

            Vector3 position = player.transform.position;
            Vector3 delta = position - lastPlayerPosition;
            lastPlayerPosition = position;
            delta.y = 0f;

            float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
            bool moving = speed > movingSpeedThreshold;

            if (player.IsUnderwater)
            {
                stepTimer = 0f;
                swimTimer -= Time.deltaTime;
                if (moving && swimTimer <= 0f)
                {
                    PlayRandom(footstepSource, swimStrokeClips, swimVolume, 0.9f, 1.1f);
                    swimTimer = swimStrokeInterval;
                }
            }
            else
            {
                swimTimer = 0f;
                stepTimer -= Time.deltaTime;
                if (moving && player.IsGrounded && stepTimer <= 0f)
                {
                    PlayRandom(footstepSource, footstepClips, footstepVolume, 0.9f, 1.1f);
                    stepTimer = footstepInterval;
                }
            }
        }

        private void UpdateThunder()
        {
            if (thunderClips == null || thunderClips.Length == 0) return;

            thunderTimer -= Time.deltaTime;
            if (thunderTimer <= 0f)
            {
                PlayRandom(sfxSource, thunderClips, thunderVolume, 0.95f, 1.05f, randomizePitch: false);
                ResetThunderTimer();
            }
        }

        // ---------- Helpers ----------

        private AudioSource CreateSource(AudioClip clip, bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D
            return source;
        }

        private void SetupMuffleFilter()
        {
            // A filter on the AudioListener's GameObject affects everything the player hears.
            AudioListener listener = FindAnyObjectByType<AudioListener>();
            if (listener == null) return;

            muffleFilter = listener.GetComponent<AudioLowPassFilter>();
            if (muffleFilter == null) muffleFilter = listener.gameObject.AddComponent<AudioLowPassFilter>();
            muffleFilter.cutoffFrequency = muffleCutoffAboveWater;
        }

        private static void PlayRandom(AudioSource source, AudioClip[] clips, float volume,
                                       float minPitch, float maxPitch, bool randomizePitch = true)
        {
            if (clips == null || clips.Length == 0) return;
            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;

            source.pitch = randomizePitch ? Random.Range(minPitch, maxPitch) : 1f;
            source.PlayOneShot(clip, volume);
        }

        private void ResetThunderTimer()
        {
            thunderTimer = Random.Range(thunderInterval.x, thunderInterval.y);
        }
    }
}
