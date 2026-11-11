# ICE, local fork

A local build of ICE with a few changes around missions the game will not start:

- A mission the game refuses to start is skipped for 15 minutes instead of retried forever, and every start and refusal is logged to dalamud.log under `[ICE fork]`.
- A collectables mission is never started, not even as reroll fodder, while the character lacks Inscrutable Tastes: the board greys those out and a direct start fails without a word.
- When every mission of the rank ICE needs is blocked (refused, or collectables-locked), or every mission on the board is, ICE stops with the reason in chat and goes home through Lifestream (`/li auto`). Abandoning a mission of another rank never reshuffles the needed one, so looping there was pointless. Upstream's own collectables and reduction stops go home the same way.

- Build with `./build.sh`. It passes the Mac Dalamud path, which the NotificationMasterAPI submodule hardcodes for Windows, and enables Windows targeting for ICE's Windows Forms reference.
- Load `ICE/bin/Release/ICE.dll` as a dev plugin, with the repo version of ICE disabled. The internal name stays `ICE`, so both share `pluginConfigs/ICE` and must never be enabled together.
- Branch `patches` at github.com/jeoffersondelapena/Ices-Cosmic-Exploration; the upstream-sync workflow rebases it onto `upstream` (LeontopodiumNivale14/Ices-Cosmic-Exploration), builds it and publishes the build. A change made here is pushed first, then built and installed with the sync script (`upstream_sync.py --build ICE`, and `--install-now ICE` while the game runs).

# Ices Cosmic Exploration (ICE)

Repo: `https://puni.sh/api/repository/ice`

Welcome to the moon plugin that makes that dreadful grind of the moon into something that can be automated and made so much simplier.  
The overall purpose of this is to help you re-roll and grind out certain Cosmic Exploration missinos. From anywhere on trying to get gold on every mission for that title, to grinding out relic experience so you get your crafter/gathering tools. Or even if you're grinding up to 500k points on each and every class.

<img width="621" height="394" alt="image" src="https://github.com/user-attachments/assets/722c3e44-74d2-49d3-964a-de21e6a2cf87" />

Features:  
✔️ Re-roll until you get the missions that you would like to grind  
✔️ Allow it to automatically chose which one is most optimal with "Relic XP Grind" and find the missions that fit your relic experience needs so you can finish those tools  
✔️ Select at what point you would like to turn in a mission (Bronze, Silver, Gold) to select when you would like to turnin  
✔️ Be able to prioritize what classes you would like to farm with priority farm mode, and cycle through classes/mission types for weather/timed/sequence missions

Requirements: 
### Crafting
- Artisan | Repo: `https://github.com/PunishXIV/Artisan`

### Fishing
- Autohook | Repo: `https://github.com/InitialDet/AutoHook`
- How to auto-accept collectables: `https://github.com/PunishXIV/AutoHook/blob/main/AcceptCollectable.md`

### Gathering
Just need navmesh
- Vnavmesh | Repo: `https://github.com/awgil/ffxiv_navmesh`

There is an in plugin window that goes over the specifics of each kind/will also show give you buttons to install plugins if you don't have them already. 
