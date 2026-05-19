# Voyager Unit

2D sci-fi exploration game — diplomamunka projekt.

## Koncepció
Egy drón-szerű űrhajóval bolygófelszíneket fedezünk fel. Nem végtelen, de open-world jellegű pálya. Hangulatra a No Man's Sky light verziója: nyugodt felfedezés, sci-fi atmoszféra, kisebb scope.

## Tech stack
- Unity 6 LTS (6000.4.7f1)
- Universal 2D template (URP)
- C# (.NET Standard 2.1)
- Új Input System (nem a régi UnityEngine.Input)

## Projekt struktúra
Minden saját asset és script ide kerül: `Assets/_Project/`
- `Scripts/Player/` — drón irányítás, kamera
- `Scripts/World/` — pálya, terep, környezet
- `Scripts/Systems/` — scanner, inventory, save, általános rendszerek
- `Scripts/UI/` — HUD, menük
- `Art/Sprites/`, `Art/Models/`, `Art/Materials/`, `Art/Shaders/`
- `Audio/`, `Prefabs/`, `Scenes/`, `Settings/`

## Kód konvenciók
- Namespace: `VoyagerUnit.{Subfolder}` (pl. `VoyagerUnit.Player`)
- MonoBehaviour-höz mindig `[DisallowMultipleComponent]` attribútum
- Pattern: `[SerializeField] private` mező + nyilvános property getter
- Magyar kommentek megengedettek, de a kód angol
- Minden új scriptet a megfelelő almappába helyezz

## Tervezett rendszerek
1. Drone Controller — Rigidbody2D thrust + rotáció
2. Camera Follow — smooth follow dead zone-nal
3. Scanner — körkörös scan, point-of-interest highlighting
4. Resource Collection — interaktív objektumok, inventory
5. World System — open-world pálya, parallax háttér
6. Enemy AI — state machine (Patrol → Detect → Chase → Attack)
7. Atmosphere — 2D Lights, post-processing, részecskék

## Workflow
- Inkrementális fejlesztés, mindig játszható verziókkal
- A vizuális (Inspector, Scene) munkát én csinálom Unity-ben
- Te a kódra koncentrálj — scriptek, logika, refactoring
- Mielőtt új scriptet írsz, mindig nézd meg a meglévőeket
