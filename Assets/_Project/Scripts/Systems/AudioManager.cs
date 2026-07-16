using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Központi, event-driven hangkezelő singleton. Más scriptek nem kezelnek
    /// saját <see cref="AudioSource"/>-t: elég meghívniuk az <c>AudioManager.Instance</c>
    /// megfelelő metódusát (pl. <see cref="PlayShootPlayer"/>).
    /// Két forrást használ: egyet a zenéhez (loop), egyet a SFX one-shot-okhoz.
    /// A jelenetváltásokat túléli (<see cref="Object.DontDestroyOnLoad"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        /// <summary>A globálisan elérhető egyetlen példány.</summary>
        public static AudioManager Instance { get; private set; }

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;   // ambient zene, loop
        [SerializeField] private AudioSource sfxSource;     // SFX-ek, one-shot

        [Header("SFX Clips")]
        [SerializeField] private AudioClip shootPlayer;     // a drón lövése
        [SerializeField] private AudioClip shootEnemy;      // ellenség lövése
        [SerializeField] private AudioClip impactHit;       // találat (lövedék becsapódás)
        [SerializeField] private AudioClip collectCrystal;  // erőforrás felvétele
        [SerializeField] private AudioClip dialogBlip;      // dialog typewriter "blip"
        [SerializeField] private AudioClip missionComplete; // küldetés teljesítve
        [SerializeField] private AudioClip gameOver;        // a játékos halála
        [SerializeField] private AudioClip buttonClick;     // UI gomb kattintás

        [Header("Music Clips")]
        [SerializeField] private AudioClip ambientMusic;    // háttérzene (loop)

        [Header("Volume")]
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.7f;    // SFX hangerő
        [Range(0f, 1f)]
        [SerializeField] private float musicVolume = 0.4f;  // zene hangerő

        private void Awake()
        {
            // Singleton: ha már van példány, ez a duplikátum megsemmisül
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // Ha van beállítva háttérzene, indítsuk el
            if (ambientMusic != null)
                PlayMusic(ambientMusic);
        }

        // ------------------------------------------------------------
        // Alap lejátszó metódusok
        // ------------------------------------------------------------

        /// <summary>
        /// Lejátszik egy SFX klipet one-shot módban a <c>sfxSource</c>-on.
        /// Több SFX egyszerre is szólhat (nem vágja el egymást).
        /// </summary>
        /// <param name="clip">A lejátszandó hangklip (null esetén nem történik semmi).</param>
        public void PlaySFX(AudioClip clip)
        {
            if (clip == null || sfxSource == null)
                return;

            sfxSource.PlayOneShot(clip, sfxVolume);
        }

        /// <summary>
        /// Elindít egy zenei klipet loop-olva a <c>musicSource</c>-on.
        /// Ha ugyanaz a klip már szól, nem indítja újra (nem "akadozik").
        /// </summary>
        /// <param name="clip">A lejátszandó zene (null esetén nem történik semmi).</param>
        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || musicSource == null)
                return;

            // Ha már ez a zene szól, ne kezdjük elölről
            if (musicSource.clip == clip && musicSource.isPlaying)
                return;

            musicSource.clip = clip;
            musicSource.volume = musicVolume;
            musicSource.loop = true;
            musicSource.Play();
        }

        /// <summary>Leállítja az éppen szóló zenét.</summary>
        public void StopMusic()
        {
            if (musicSource != null)
                musicSource.Stop();
        }

        /// <summary>
        /// Beállítja a zene hangerejét (0–1 közé vágva), és azonnal alkalmazza
        /// az éppen szóló <c>musicSource</c>-ra. Használható pl. fade átmenetekhez.
        /// </summary>
        /// <param name="volume">A kívánt hangerő; a metódus 0 és 1 közé korlátozza.</param>
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicSource != null)
                musicSource.volume = musicVolume;
        }

        // ------------------------------------------------------------
        // Kényelmi metódusok — a hívó nem foglalkozik a konkrét klippel
        // ------------------------------------------------------------

        /// <summary>Lejátssza a drón lövés hangját.</summary>
        public void PlayShootPlayer() => PlaySFX(shootPlayer);

        /// <summary>Lejátssza az ellenség lövés hangját.</summary>
        public void PlayShootEnemy() => PlaySFX(shootEnemy);

        /// <summary>Lejátssza a találat (becsapódás) hangját.</summary>
        public void PlayImpact() => PlaySFX(impactHit);

        /// <summary>Lejátssza az erőforrás-gyűjtés hangját.</summary>
        public void PlayCollect() => PlaySFX(collectCrystal);

        /// <summary>Lejátssza a dialog typewriter "blip" hangját.</summary>
        public void PlayDialogBlip() => PlaySFX(dialogBlip);

        /// <summary>Lejátssza a küldetés-teljesítés hangját.</summary>
        public void PlayMissionComplete() => PlaySFX(missionComplete);

        /// <summary>Lejátssza a Game Over hangot.</summary>
        public void PlayGameOver() => PlaySFX(gameOver);

        /// <summary>Lejátssza a UI gomb kattanás hangját.</summary>
        public void PlayButtonClick() => PlaySFX(buttonClick);
    }
}
