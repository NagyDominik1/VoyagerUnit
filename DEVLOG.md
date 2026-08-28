# Voyager Unit — Development Log

## 2026-05-15 — Setup Day
- Unity 6 projekt létrehozva (Universal 2D template)
- Mappastruktúra kialakítva (_Project alatt minden)
- Claude Code integrálva
- Asset packek letöltve: Foozle Void packs, SteelSoldier tileset
- Git + GitHub repo inicializálva

## 2026-05-16 — Sprint 1 Day 1 — **Elso mozgo dron!**

**MILESTONE: Az elso igazi jatszhatosag elert!**

- DroneController.cs working: Rigidbody2D thrust + rotacio, uj Input System
- Cinemachine virtual camera follows drone (smooth, dead zone-nal)
- SteelSoldier Floor+Objects tileset sliced (16x16 grid)
- Tile Palette letrehozva
- 3 Tilemap layer kialakitva: Ground, Obstacles, Decoration
- Composite Collider 2D hatekonny utkozeshez
- Drone scale 5x-re allitva a lathatosag miatt

Ez az a pont, amikor a projekt ures Unity-bol "jatekka" valt.

## 2026-06-09 — Sprint 2 — **Teljes gameplay loop + polish!**

**MILESTONE: A jatek vegigjatszhato egy teljes kuldetes-korben!**

- Cinemachine Confiner 2D bekotve a kamera hatarainak korlatozasahoz
- Edge Collider 2D a vilag szeleinek lezarasahoz (a dron nem repulhet ki a palyarol)
- Polish layer: DOTween animaciok mindenhol (UI fade/slide, scale pop)
- NPC quest giver teljes dialogus rendszerrel (DialogData ScriptableObject)
- Typewriter szoveg effekt DOTween-nel, sorrol sorra leptetheto
- InteractionPrompt: vilagter-beli lebego "[F] Beszelgetes" felirat az NPC felett
- MissionManager: futasidoben kioszthato kuldetes az NPC-tol (AssignMission)
- MissionCompleteBanner: dramai teljesites-visszajelzes
- HUDPulse: vizualis visszajelzes az inventory valtozasokra
- Animalt NPC karakter idle animacioval

**Complete loop:** NPC megszolitas → kuldetes atvetel → eroforras gyujtes → visszateres → teljesites-dialog. Ez a projekt elso vegigvieheto jatekmenet-kore.

## 2026-07-07 — Sprint 3 — **Combat system + Sci-Fi UI overhaul!**

**MILESTONE: A jatek harcolhato — ellensegek, fegyverek, halal es ujraindulas!**

- Enemy AI teljes allapotgeppel (Patrol → Chase → Attack):
  * Line of Sight raycast — csak akkor eszlel, ha tenyleg latja a celt
  * Wall Avoidance whisker raycastek az akadalykerulesre
  * Waypoint patrol a spawn (home) korul
  * Smooth velocity (SmoothDamp) a rangatozas ellen
  * Debug gizmok a Scene nezetben (detect/attack range, LOS vonal)
- Dedikalt Obstacles layer a LOS/pathing pontossagert (a Default layer onutkozest okozott a raycasteknel)
- 3 Fighter ellenseg kihelyezve, sajat health bar-okkal
- Player fegyver rendszer: Space-re loves, cooldown, WeaponData ScriptableObject
- GameOver banner R-restart funkcioval
- Teljes UI redesign a Kenney Sci-Fi UI Pack-kel:
  * HealthPanel, MissionPanel, InventoryPanel
  * DialogBox, GameOverBanner

Data-driven design: EnemyData es WeaponData ScriptableObject-ek — uj ellenseg/fegyver = uj asset, kod nelkul.

## 2026-07-16 — Sprint 4 — **MainMenu + Persistent audio bootstrap!**

**MILESTONE: A jatek ipari-standard Bootstrap → MainMenu → Gameplay folyammal indul!**

- MainMenuBootstrap.cs: teljes menu UI proceduralisan, kodbol (Canvas, cim, subtitle, Start/Exit gombok, verzio felirat)
- Auto EventSystem generalas InputSystemUIInputModule-lal — a gombok kattinthatoak kezi setup nelkul
- DOTween fade-in animacio a menu megjelenesekor
- Animalt csillagos hatter a Foozle Environment Pack-bol
- GameBootstrap.cs: persistent manager-ek inicializalasa dedikalt Bootstrap scene-ben
- AudioManager singleton DontDestroyOnLoad-dal — tuleli a jelenetvaltasokat
- A zene folytonosan szol a scene-atmenetek kozben (nem szakad meg)
- SetMusicVolume metodus runtime hangero-vezerleshez
- Dialog blip fix: karakter-triggered + interval throttle
- Ambient music integralva az AudioManager prefabba
- Build Settings sorrend: Bootstrap (0) → MainMenu (1) → Planet_01 (2)

Ez a pont, amikor a projekt "Unity Play-bol inditott jelenet" helyett igazi jatek-belepesi ponttal (Bootstrap scene) mukodik.

## 2026-07-24 — Sprint 5 — **Teljes story loop: kuldetes-lanc + wave defense + shield reward!**

**MILESTONE: A jatek vegigjatszhato egy teljes tortenet-korben — harom kuldetes, hullamvedelem es jutalom-pajzs!**

- WaveManager: hullam-alapu ellenseg-spawnolas (2, majd 3 ellenseg), sajat szamlalassal
- 5 EnemySpawnPoint kihelyezve a bazis kore
- MissionData bovites: MissionGoalType enum (Collect / Wave / Return)
- MissionManager: a kuldetes tipusa szerinti routing (gyujtes / hullam / visszateres)
- NPC 4-fazisu dialog progresszio (initial → afterMission1 → afterMission2 → final)
- Uj dialog asset-ek: Dialog_AfterMission1, Dialog_AfterMission2, Dialog_Final
- Uj kuldetes asset-ek: Mission_Wave, Mission_Return
- PlayerShield: perzisztens pajzs allapot statikus mezoben — tuleli a scene-valtast
- Shield damage absorption: a beerkezo sebzest eloszor a pajzs nyeli el, csak a maradek jut a HP-re
- ShieldHUD: kulon pajzs-sav (Filled Image) DOTween animacioval + tores-villanas
- GoldenCrystal ResourceData (sarga kristaly jutalom)
- Kristaly trade-in mechanika: 5 kek kristaly → 1 arany kristaly + aktivalt pajzs
- GameCompletePanel: a final dialog utan M gombra ter vissza a fomenube (nincs auto-timer, van ido a HUD tesztelesere)
- Bugfixek: hullam-szamlalas, dialog-fazis atmenetek

Ez a projekt elso vegigjatszhato tortenet-kore: megszolitas → gyujtes → hullamvedelem → visszateres → jutalom-pajzs → jatek vege.

## 2026-08-04 — Sprint 6 Day 1 — **Planet_02 support: override-ok es bolygo-lanc**

**MILESTONE: A kodbazis felkeszult a masodik bolygora — egyetlen Planet_01 viselkedes valtozasa nelkul.**

Vezerelv: NEM irunk `if (sceneName == "Planet_02")` tipusu elagazast. Helyette
parameterezheto override mezoket kapnak a meglevo scriptek, es az Inspectorban
kulonul el a ket bolygo viselkedese. Minden uj mezo alapertelmezese a REGI
viselkedest tartja meg (ures string / null / false).

- `WaveManager.overrideEnemyData` (EnemyData, default null): spawn utan felulirja a
  prefab EnemyData-jat → ugyanaz az Enemy_Fighter prefab bolygonkent mas kemenyseggel
- `EnemyAI.SetEnemyData(EnemyData)`: futasideju adat-csere
- `EnemyHealth.SetEnemyData(EnemyData)`: adat-csere + teljes HP az uj maxHealth-re,
  `OnHealthChanged` esemennyel (a health bar azonnal az uj maximumhoz igazodik)
- `NPC.nextSceneName` (string, default ""): a final dialog utan a kovetkezo bolygo
  toltodik be a fomenu helyett → igy fuzhetok lancba a palyak
- `NPC.autoLoadNextScene` + `autoLoadDelay`: opcionalis automatikus jelenetvaltas
  (alapbol ki — marad a popup + M gomb, hogy legyen ido a jutalom-HUD megnezesere)
- `NPC.weaponReward` (WeaponData, default null): fegyver-upgrade jutalom a final dialog utan
- `PlayerWeapon.SetCurrentWeapon(WeaponData)` + `CurrentWeapon` property: futasideju fegyvercsere
- Uj `SceneStartPopup.cs` (UI): jelenet-indito felirat DOTween fade-in/out-tal,
  F gombbal azonnal bezarhato — pl. "Talald meg a bolygo tabornokat!"

- `Inventory.startingResources` (StartingResource[], default ures): a jelenet indulasakor
  kiosztott eroforrasok. Az Inventory nem eli tul a jelenetvaltast (jelenetenkent ujra
  letrejovo Dictionary), ezert a Planet_02 dronja igy indul 1 arany kristallyal.
  Logikailag helytallo: Planet_02-re csak az jut at, aki a Planet_01 final dialogjaban
  megkapta a kristalyt. Ures tomb → Planet_01 valtozatlanul ures inventoryval indul.

## 2026-08-10 — Sprint 6 Day 2 — **Tower defense + stats rendszer**

**MILESTONE: A Planet_02 mas mufaj mint a Planet_01 — waypoint-koveto bomberek
ellen vedjuk a bazist, a vegen statisztika-osszegzovel.**

Uj scriptek:
- `WaypointFollower.cs` — waypoint-lista menti mozgas + forgatas, az utolso pont
  elereseig; `SetWaypoints()` runtime utvonal-csere, Scene-gizmo az utvonal rajzolasahoz
- `PowerGenerator.cs` — a vedendo bazis kozos HP-ja (default 400), event-vezerelt
- `BaseEntrance.cs` — trigger a bazis bejaratanal: az atjuto Bomber sebzi a generatort
  es megsemmisul. A Rigidbody2D gyokeret torli, nem a collider objektumat (child hitbox biztos)
- `GameStatsTracker.cs` — megolt ellensegek + eltelt ido; a statikus
  `EnemyHealth.AnyEnemyDied` esemenyre iratkozik, igy a spawn-olt bomberek is szamitanak
- `BaseHUD.cs` — bazis HP sav DOTween fill-lel, pusztulaskor piros villanas
- `StatsResultPanel.cs` — jatek vegi osszegzo panel, sorok egymas utan usznak be

Meglevo scriptek bovitese (mind backward compatible):
- `EnemyHealth.AnyEnemyDied` — statikus `Action<EnemyHealth>` esemeny minden halalnal
- `DialogData.weaponReward` — BARMELYIK dialog vegen adhato fegyver-jutalom (nem csak a zaronal)
- `NPC.GrantDialogWeaponReward()` — minden dialog vegen ellenorzi a jutalmat
- `NPC.statsResultPanel` + `gameStatsTracker` — ha a panel be van kotve, a zaro dialog
  utan az jelenik meg a sima "GAME COMPLETE" popup helyett
- `MissionData.waveManagerName` — kuldetesenkent mas WaveManager objektum inditasa nevvel
- `MissionManager.ResolveWaveManager()` — nev alapjan keres, ES FEL IS IRATKOZIK az
  `OnAllWavesCompleted` esemenyere (enelkul a masodik hullam-kuldetes sosem teljesulne)
- `WaveManager.spawnPointWaypointMapping` — spawn pontonkent kulon utvonal a bombereknek

Megjegyzes: a `TMP_Text.DOFade` nem hasznalhato, mert a DOTween TextMeshPro modulja
nincs telepitve — helyette generikus `DOTween.To` animalja a szoveg alfajat.

## 2026-08-17 — Sprint 6 Day 3 — **Planet_02 kesz: tower defense teljes story loop**

**MILESTONE: A masodik bolygo vegigjatszhato — waypoint-koveto bomber-hullamok,
kozos generator-HP, fegyver-jutalom es statisztika-zaras.**

- `Bomber_P2` prefab a Kla'ed Battlecruiser sprite-tal, sajat `BomberData` EnemyData asset-tel
- 2 WaveManager a jelenetben: Wave1 (3 bomber), Wave2 (4 bomber) — kuldetesenkent
  kulon inditva a `MissionData.waveManagerName` mezovel
- Waypoint utvonalak kiepitve: 5 pontos bal oldali es 3 pontos jobb oldali utvonal,
  spawn pontonkent hozzarendelve (`spawnPointWaypointMapping`)
- Kozos 400 HP-s `PowerGenerator` 2 `BaseEntrance` triggerrel — barmelyik bejaraton
  atjuto bomber ugyanazt a generatort sebzi
- BigBullet fegyver-jutalom kuldetes kozben (`DialogData.weaponReward`) — szandekos
  power spike a masodik hullam elott
- `StatsResultPanel` zaro kepernyo: megolt ellensegek + eltelt ido a final dialog utan
- `SceneStartPopup`: "Talald meg a Kiralyt!" jelenet-indito felirat
- Uj asset-ek: `Dialog_AfterMission2_P2`, `ssMission_Wave1_P2`, `ssMission_Wave2_P2`
  (a regi osszevont `Mission_Wave_P2` helyett)

Minden bovites backward compatible — a Planet_01 egyetlen sora sem valtozott.

## 2026-08-27 — Sprint 6 Day 4 — **Scoreboard rendszer + nev bevitel**

**MILESTONE: A vegigjatszott futasok bekerulnek egy perzisztens top 10 ranglistara,
a jatekos sajat nevvel indul.**

### Bugfix: MissionHUD nem jott vissza Planet_02-n

A Planet_02 `MissionManager.currentMission` mezoje most mar uresen indul (nincs
"gyujts 5 kristalyt" a masodik bolygon), a HUD-ot a Kiraly dialogja hozza be.

Az ok nem a `MissionManager` volt: az `AssignMission` mindig eltuzeli az
`OnMissionAssigned` esemenyt. A jelenetben viszont a `MissionHUD.panelRoot` MAGA a
MissionHUD GameObject-je, igy az ures kuldetes-listaval indulo `Start()` a
`SetActive(false)`-szal sajat magat kapcsolta ki -> lefutott az `OnDisable()` ->
leiratkozott az esemenyrol -> a Kiraly altal adott kuldetes mar sosem ert el hozza.

- A feliratkozas `OnEnable`/`OnDisable` helyett `Awake`/`OnDestroy` parban tortenik
- Uj `SetPanelVisible()`: ha a `panelRoot` a sajat objektum (vagy annak ose),
  `SetActive` helyett `CanvasGroup`-pal rejt, igy a komponens fut tovabb
- Planet_01 valtozatlan — ott a `currentMission` be van kotve, a panel sosem rejtozik el

### Scoreboard rendszer

- `ScoreboardEntry` / `ScoreboardData` — JsonUtility-vel sorositheto rekord
  (nev, ido, killek, datum)
- `ScoreboardManager` (statikus) — JSON mentes/betoltes a `persistentDataPath`-ba
  (`voyager_scoreboard.json`), ido szerint rendezett top 10, reset, es a jatekosnev
  tarolasa PlayerPrefs-ben. Hianyzo/serult fajl eseten ures listaval ter vissza.
- `StatsResultPanel.Show()` — a futas automatikusan felkerul a ranglistara. Ide csak a
  Planet_02 zaro dialogja utan jutunk el, igy elrontott run (halal, bazis megsemmisules)
  NEM mentodik. `scoreSaved` flag vedi a duplikatumtol.

### MainMenu: nev bevitel + ranglista

- `NameInputPanel` — a START GAME mostantol ezt nyitja meg; az INDITAS menti a nevet,
  nullazza a perzisztens allapotot (`PlayerShield`, `GameStatsTracker`), es betolti a
  Planet_01-et. Enter is indit.
- `ScoreboardPanel` — top 10 lista (# | Nev | Ido | Killek | Datum), gorgetheto
  ScrollRect-tel, "Meg nincs rekord!" allapottal. A torles gomb ket kattintassal
  erosit meg (a felirat atvalt), igy nem kell kulon dialog objektum.
- Mindket panel procedurálisan epul a `MainMenuBootstrap`-bol (`BuildNameInputPanel()`,
  `BuildScoreboardPanel()`), a `ControlsPanel` mintajara: a komponens a Canvas-ra kerul,
  nem a panelre, mert a panel csukott allapotban inaktiv.
- Gombsorrend: START -> SCOREBOARD -> CONTROLS -> EXIT, futo Y-pozicioval (a kikapcsolt
  gombok helye nem marad uresen)

Backward compatible: ha a `showNameInput` ki van kapcsolva, a START GAME a regi modon
azonnal betolti a palyat. A Planet_01 es a Planet_02 logikaja nem valtozott.

## 2026-08-28 — MissionHUD: elo ellenseg szamlalo elrejtese

A hullam-kuldeteseknel a HUD eddig felulirta a kuldetes leirasat az elo ellensegek
szamaval ("Semmisitsd meg mind az ellenseget! / Elo: 3"). Ez a szam felrevezeto tud
lenni — a bazison atjuto ellensegek is kikerulnek a szamlalobol, es a Planet_01
wave-rendszerenek duplazasi eseteinel is pontatlan lesz.

- Uj `MissionHUD.showProgressForSurviveWave` flag (alapbol **false**)
- SurviveWave kuldetesnel mostantol csak a cim + leiras latszik
  (pl. "Tamadas alatt!" / "Az ellenseg ratamadt a bazisra!")
- `UpdateWaveText()` korai kilepessel hagyja a helyen a kuldetes leirasat
- `HandleMissionProgressChanged()` SurviveWave eseten szam nelkul irja ki a leirast
  (vedohalo: a MissionManager jelenleg nem tuzeli ezt wave-kuldetesre)
- A CollectResource es ReturnToNPC utvonal valtozatlan, ott marad az (x/y) allas
- A teljesiteskori CompletionMessage es a TELJESITVE! banner is valtozatlan

Backward compatible: a flag Inspectorban bekapcsolhato, ha megis kell a szamlalo.
A jelenetek szerializalt adataban nincs benne a mezo, igy alapertelmezetten false —
Unity-ben nincs teendo.
