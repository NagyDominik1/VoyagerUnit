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
