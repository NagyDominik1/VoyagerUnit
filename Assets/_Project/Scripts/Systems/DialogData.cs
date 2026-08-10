using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// ScriptableObject, ami egy beszélgetést és az ahhoz kapcsolódó küldetést definiál.
    /// Új beszélgetéshez hozz létre példányt: Create → Voyager Unit → Dialog Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialog", menuName = "Voyager Unit/Dialog Data")]
    public class DialogData : ScriptableObject
    {
        // --- Inspector mezők ---

        // A beszélő neve, ami a dialog ablak fejlécében jelenik meg
        [SerializeField] private string speakerName = "Bázis Parancsnok";

        // A beszélgetés sorai; soronként egy buborék
        [TextArea(2, 4)]
        [SerializeField] private string[] dialogLines;

        // Opcionális küldetés, amit a dialog VÉGÉN ad át a játékosnak (lehet null)
        [SerializeField] private MissionData missionToGive;

        // True, ha ez egy "köszönöm" dialog egy már teljesített küldetéshez
        [SerializeField] private bool isMissionCompleteDialog = false;

        // Opcionális fegyver-jutalom: ha be van állítva, a dialog VÉGÉN a játékos
        // erre a fegyverre vált. Bármelyik dialoghoz köthető, nem csak a záróhoz.
        // Üresen hagyva (alapértelmezés) a játékos fegyvere nem változik.
        [Tooltip("Opcionális fegyver-jutalom a dialog végén (pl. BigBullet). " +
                 "Üresen hagyva a játékos fegyvere nem változik.")]
        [SerializeField] private WeaponData weaponReward;

        // --- Property getterek ---

        /// <summary>A beszélő megjelenítési neve.</summary>
        public string SpeakerName => speakerName;

        /// <summary>A beszélgetés sorai sorrendben.</summary>
        public string[] DialogLines => dialogLines;

        /// <summary>A dialog végén átadandó küldetés, vagy null, ha nincs.</summary>
        public MissionData MissionToGive => missionToGive;

        /// <summary>True, ha ez egy küldetés-teljesítést megköszönő dialog.</summary>
        public bool IsMissionCompleteDialog => isMissionCompleteDialog;

        /// <summary>A dialog végén adott fegyver-jutalom, vagy null, ha nincs.</summary>
        public WeaponData WeaponReward => weaponReward;
    }
}
