using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using EscapeTheFlood.GameCore;
using EscapeTheFlood.Player;

/// <summary>
/// WinTrigger: Handles the victory condition when the player reaches the rooftop finish / rescue zone.
/// Activates the victory UI panel, unlocks the mouse cursor for UI navigation, pauses the gameplay
/// simulation, and provides scene reload / restart capabilities.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class WinTrigger : MonoBehaviour
{
    [Header("UI Reference")]
    [Tooltip("The Victory Panel UI GameObject to enable upon reaching the rooftop.")]
    public GameObject victoryPanel;

    [Header("Audio & Polish (Optional)")]
    [Tooltip("Optional sound effect to play when the victory condition is triggered.")]
    [SerializeField] private AudioClip victorySound;

    [Tooltip("Optional AudioSource to play victory sound. If unassigned, a 2D AudioSource is created at runtime.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Rooftop Helicopter Rotor Audio (3D Spatial)")]
    [Tooltip("Optional looping helicopter rotor audio clip audible across Zone 3 and loudest on the rooftop.")]
    [SerializeField] private AudioClip helicopterRotorClip;

    [Tooltip("Optional 3D AudioSource for the helicopter rotor loop. Auto-created if helicopterRotorClip is assigned without a source.")]
    [SerializeField] private AudioSource rotorAudioSource;

    [SerializeField] private float rotorMinDistance = 4f;
    [SerializeField] private float rotorMaxDistance = 28f;

    [Range(0f, 1f)]
    [SerializeField] private float rotorVolume = 0.45f;

    [Header("State (View Only)")]
    [Tooltip("Tracks whether the win condition has already been triggered.")]
    [SerializeField] private bool hasWon = false;

    private bool rotorPausedByGameState = false;

    /// <summary>
    /// Fired when the player enters the rooftop finish zone and triggers victory.
    /// </summary>
    public event Action OnVictoryTriggered;

    /// <summary>
    /// Public getter indicating if the player has triggered the win condition.
    /// </summary>
    public bool HasWon => hasWon;

    private void Awake()
    {
        // Ensure the attached collider is configured as a trigger so OnTriggerEnter works
        Collider col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
        {
            Debug.LogWarning($"[WinTrigger] Collider on '{gameObject.name}' is not marked as 'Is Trigger'. Automatically enabling isTrigger = true.", this);
            col.isTrigger = true;
        }
    }

    private void Start()
    {
        // 3. Automatically hide the victory UI screen at the start of the game
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
        else if (GameManager.Instance == null)
        {
            Debug.LogWarning("[WinTrigger] 'victoryPanel' is not assigned in the Inspector! Please assign your victory UI panel.", this);
        }

        SetupHelicopterRotorAudio();
    }

    private void SetupHelicopterRotorAudio()
    {
        if (rotorAudioSource == null && helicopterRotorClip == null) return;

        if (rotorAudioSource == null)
        {
            rotorAudioSource = gameObject.AddComponent<AudioSource>();
            rotorAudioSource.playOnAwake = false;
        }

        rotorAudioSource.spatialBlend = 1f;
        rotorAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        rotorAudioSource.minDistance = rotorMinDistance;
        rotorAudioSource.maxDistance = rotorMaxDistance;
        rotorAudioSource.loop = true;
        rotorAudioSource.volume = rotorVolume;

        if (helicopterRotorClip != null && rotorAudioSource.clip == null)
        {
            rotorAudioSource.clip = helicopterRotorClip;
        }

        if (rotorAudioSource.clip != null && !rotorAudioSource.isPlaying)
        {
            rotorAudioSource.Play();
        }
    }

    private void Update()
    {
        if (rotorAudioSource == null || GameManager.Instance == null) return;

        GameState state = GameManager.Instance.State;
        if (state == GameState.Paused)
        {
            if (rotorAudioSource.isPlaying)
            {
                rotorAudioSource.Pause();
                rotorPausedByGameState = true;
            }
        }
        else if (state == GameState.Playing)
        {
            if (rotorPausedByGameState)
            {
                rotorAudioSource.UnPause();
                rotorPausedByGameState = false;
            }
        }
        else
        {
            StopHelicopterRotorAudio();
        }
    }

    private void OnDisable()
    {
        StopHelicopterRotorAudio();
    }

    private void StopHelicopterRotorAudio()
    {
        rotorPausedByGameState = false;
        if (rotorAudioSource != null && rotorAudioSource.isPlaying)
        {
            rotorAudioSource.Stop();
        }
    }

    /// <summary>
    /// 1. Detects when an object enters this trigger volume.
    /// </summary>
    /// <param name="other">The collider that entered the trigger.</param>
    private void OnTriggerEnter(Collider other)
    {
        // 2. Prevent triggering multiple times
        if (hasWon) return;

        if (GameManager.Instance != null &&
            (GameManager.Instance.State == GameState.GameOver || GameManager.Instance.State == GameState.Victory))
        {
            return;
        }

        // Verify if the entering object is tagged "Player"
        if (other.CompareTag("Player") || (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")))
        {
            PlayerMovement pm = other.GetComponentInParent<PlayerMovement>() ?? PlayerMovement.Instance;
            if (pm != null && pm.IsDead) return;

            hasWon = true;
            TriggerWin();
        }
    }

    /// <summary>
    /// Executes the win sequence: notifies listeners, plays victory audio, and delegates to GameManager.
    /// </summary>
    private void TriggerWin()
    {
        Debug.Log("[WinTrigger] Player reached the rooftop finish zone! Victory triggered.");

        OnVictoryTriggered?.Invoke();
        StopHelicopterRotorAudio();
        PlayVictoryAudio();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory();
        }
        else
        {
            // 3. Enable the victory panel UI screen
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }

            // 4. Unlock and show the mouse cursor so the player can click UI buttons
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 5. Pause the game so rising water, enemies, and physics freeze
            Time.timeScale = 0f;
        }
    }

    /// <summary>
    /// Plays the optional victory audio clip via a 2D AudioSource unaffected by listener pause.
    /// </summary>
    private void PlayVictoryAudio()
    {
        if (victorySound == null) return;

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            audioSource.playOnAwake = false;
            audioSource.loop = false;
        }

        audioSource.ignoreListenerPause = true;
        audioSource.PlayOneShot(victorySound);
    }

    /// <summary>
    /// 6. Resets Time.timeScale to 1f and reloads the current active scene using SceneManager.
    /// Connect this method to the 'Restart' button's OnClick event in your Victory Panel.
    /// </summary>
    public void RestartGame()
    {
        // Always reset timeScale before loading so the next scene runs at normal speed
        Time.timeScale = 1f;

        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(currentScene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(currentScene.name);
        }
    }

    /// <summary>
    /// Resets Time.timeScale to 1f and loads the main menu scene.
    /// Connect this method to a 'Main Menu' button's OnClick event.
    /// </summary>
    /// <param name="menuSceneName">Name of the menu scene to load (default: "GameMenu").</param>
    public void LoadMainMenu(string menuSceneName = "GameMenu")
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    /// <summary>
    /// Quits the application or exits Play Mode in the Unity Editor.
    /// Connect this method to a 'Quit' button's OnClick event.
    /// </summary>
    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

#if UNITY_EDITOR
    /// <summary>
    /// Visualizes the finish zone volume with a translucent green highlight in the Scene view.
    /// </summary>
    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = new Color(0.1f, 1f, 0.2f, 0.35f);
        if (col is BoxCollider box)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else if (col is SphereCollider sphere)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawSphere(sphere.center, sphere.radius);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }
    }
#endif
}
