using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A játék belépési pontja: a dedikált "Bootstrap" jelenetben él, egyetlen
    /// script formájában. Feladata a persistent manager-ek (pl.
    /// <see cref="AudioManager"/>) létrehozása és <see cref="Object.DontDestroyOnLoad"/>-ra
    /// rakása, végül a <see cref="mainMenuSceneName"/> jelenet betöltése.
    /// Így a menü és a játék-jelenetek biztosan futó manager-eket találnak.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Scene")]
        [Tooltip("A Bootstrap után betöltendő menü-jelenet neve.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Managers")]
        [Tooltip("Opcionális AudioManager prefab. Ha üres, runtime-ban jön létre egy alap példány.")]
        [SerializeField] private GameObject audioManagerPrefab;

        [Header("Audio")]
        [Tooltip("Opcionális persistent háttérzene, ami a Bootstrap-tól kezdve folyamatosan szól.")]
        [SerializeField] private AudioClip ambientMusic;

        private void Start()
        {
            EnsureAudioManager();
            StartAmbientMusic();

            // A persistent manager-ek megvannak — átvezetés a menübe.
            SceneManager.LoadScene(mainMenuSceneName);
        }

        /// <summary>
        /// Gondoskodik róla, hogy legyen élő <see cref="AudioManager"/> a jelenetben.
        /// Ha még nincs, prefabból vagy egy alap GameObject-ből hozza létre, és
        /// biztosítja, hogy túlélje a jelenetváltásokat.
        /// </summary>
        private void EnsureAudioManager()
        {
            // Ha már fut egy AudioManager singleton, nincs teendő.
            if (AudioManager.Instance != null)
                return;

            if (audioManagerPrefab != null)
            {
                // Prefabból: a benne beállított AudioSource-ok és klipek is jönnek.
                Instantiate(audioManagerPrefab);
            }
            else
            {
                // Fallback: egy csupasz AudioManager, ha nincs prefab megadva.
                GameObject audioManagerGO = new GameObject("AudioManager");
                audioManagerGO.AddComponent<AudioManager>();
            }

            // Dupla biztonság: az AudioManager Awake-je már DontDestroyOnLoad-ol,
            // de ha az Instance megvan, itt is garantáljuk a túlélést.
            if (AudioManager.Instance != null)
                DontDestroyOnLoad(AudioManager.Instance.gameObject);
        }

        /// <summary>
        /// Elindítja a persistent háttérzenét, ha van beállítva és él az AudioManager.
        /// </summary>
        private void StartAmbientMusic()
        {
            if (ambientMusic == null || AudioManager.Instance == null)
                return;

            AudioManager.Instance.PlayMusic(ambientMusic);
        }
    }
}
