# Dodge & Dislodge

**An online 1v1 dodgeball game for Windows, built in Unity 6.** Two players, one ball, a court that keeps shrinking.

![Unity 6000.6](https://img.shields.io/badge/Unity-6000.6-0B1F4B?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-gameplay%20%26%20netcode-0A94E3)
![Netcode for GameObjects 2.13](https://img.shields.io/badge/Netcode%20for%20GameObjects-2.13-0A94E3)
![URP 17.6](https://img.shields.io/badge/URP-17.6-0B1F4B)
![Windows](https://img.shields.io/badge/platform-Windows%20x64-F26A1B)
![In development](https://img.shields.io/badge/status-in%20development-F26A1B)

![Main menu](docs/images/main-menu.jpg)

[Gameplay](#gameplay) · [Features](#features) · [Networking](#networking) · [Tech stack](#tech-stack) · [Run it](#run-it) · [Status](#status)

## Gameplay

![A match in progress, with the ball and support items on both sides of the court](docs/images/gameplay.jpg)

Each player is confined to one half of a school gym. Pick up the ball, charge a throw, and knock your opponent down before they do it to you.

- **3 HP per round, first to 3 round wins, 5 rounds at most.** Every valid hit costs 1 HP and sends the target into a ragdoll.
- **Two throws, two dodges.** Jump over a ground throw; crouch under a lob.
- **One ball, on a clock.** You have 15 seconds to pick it up and 30 to throw it, or possession changes sides.
- **The safe zone shrinks** at 60, 90, 120, 150 and 180 seconds, down to nothing.

| Throwing | Support items |
|:---:|:---:|
| ![A lob in flight with a team-coloured trail](docs/images/closeup-throw.jpg) | ![Power Glove, Glue Grenade and Healpack on the court](docs/images/closeup-items.jpg) |
| The trail shows the thrower's team colour. | Items appear on both halves of the court. |

- **Power Glove**: a faster, quicker-charging next throw.
- **Glue Grenade**: a sticky patch that slows players and blocks dashing.
- **Healpack**: stand still to recover 1 HP.

## Features

### Character customization

Two characters, each with 6 hairstyles, 6 outfits and 6 accessories. Your saved look is synchronized, so your opponent sees it in the lobby and in the match.

| | |
|:---:|:---:|
| ![Hair selection](docs/images/character-hair.jpg) | ![Female character](docs/images/character-female.jpg) |
| ![Outfit selection](docs/images/character-outfit.jpg) | ![Accessory selection](docs/images/character-accessories.jpg) |

### Complete match flow

Private rooms joined by code, a ready-up lobby, countdown, rounds, results and rematch, plus reconnecting to a match after a dropped connection.

| | |
|:---:|:---:|
| ![Reconnecting screen with a countdown](docs/images/reconnecting.jpg) | ![Victory screen](docs/images/victory.jpg) |
| ![In-match menu](docs/images/match-menu.jpg) | ![Controls screen](docs/images/controls.jpg) |

### Presentation

- A gym with 96 animated spectators who react to confirmed hits and results.
- Low and High graphics profiles, plus resolution, window mode, VSync and FPS limit settings.
- Custom shaders for the matte cartoon characters, fireball, glue, healing and throw indicator.

## Networking

The match runs on Netcode for GameObjects with a **Distributed Authority** topology, using Unity Multiplayer Services for private rooms.

```mermaid
flowchart LR
    A["Player A<br/>input + own movement"] -- "pickup / throw / item requests" --> S
    B["Player B<br/>input + own movement"] -- "pickup / throw / item requests" --> S
    S["Session owner<br/>validates, resolves hits, commits"] -- "versioned match snapshot" --> V["Both clients<br/>HUD, ragdolls, effects, crowd"]
```

- **One writer, one snapshot.** Score, HP, ball, ragdolls, items and arena state travel in a single versioned snapshot. Only the current session owner can commit it.
- **Requests are checked before they count.** A pickup or throw carries the room, round, sequence and generation it was made in, so stale or mismatched input is rejected.
- **Reconnecting keeps the match.** A disconnect pauses play for up to 15 seconds. If the player returns, the match resumes from the same state after a 3-second countdown.
- **Hits are swept.** The ball is tested along its path as a sphere against a moving capsule, so a fast throw cannot skip through a player between frames.
- **Incompatible builds cannot meet.** A protocol version is raised whenever networked data changes, and a script checks that the code and scene agree on it.

**A bug worth telling:** joining players sometimes sat in the lobby for more than 22 seconds, unable to ready up. The match clock had started from process uptime *before* the room was bound, which made valid peers look stale. Giving each room its own monotonic clock, kept across reconnects, fixed it: the start countdown then measured 2.98–3.02 seconds. [Session notes](docs/networking.md)

## Tech stack

| Area | Tools |
|---|---|
| Engine | Unity 6000.6.5f1, C#, Universal Render Pipeline 17.6 |
| Multiplayer | Netcode for GameObjects 2.13.3, Unity Transport 6.6, Multiplayer Services 2.3.3 |
| UI | UI Toolkit (UXML / USS) |
| Art | Blender, with Python scripts for hair, outfits and accessories |
| Tooling | PowerShell and Python for builds and source validation |

About 16,000 lines of runtime C# and 14,000 lines of editor tools and automated checks.

### Repository layout

```text
Dodge&Dislodge/          Unity project
  Assets/Scripts/        Runtime code, grouped by development milestone
    M0a – M0c            Rooms, match state, reconnect
    M0d, M2              Ball, throwing, pickup
    M1, M3               Movement, characters, ragdolls
    M4a – M4c            Rounds, support items, shrinking arena
    M6a, M6b             Menus, lobby, HUD, settings
  Assets/Editor/         Build tools and gameplay checks
  scripts/               Build and validation scripts
docs/                    Technical notes (in Vietnamese)
tools/                   Blender, image and test utilities
```

## Run it

There is no public build yet. To run from source:

1. Clone the repository and open the `Dodge&Dislodge` folder in **Unity 6000.6.5f1**.
2. Open `Assets/Scenes/M6bFrontend.unity` and press **Play**.
3. For a match, start a second client from a Windows build of the same version. Create a room on one, then join with its code on the other.

Online rooms need a Unity project with Multiplayer Services enabled, linked in **Project Settings → Services**.

<details>
<summary><b>Controls</b></summary>

| Action | Input |
|---|---|
| Move / aim | `W` `A` `S` `D` / mouse |
| Sprint / crouch / jump / dash | `Shift` / `Ctrl` / `Space` / `C` |
| Ground throw / lob | Hold and release left / right mouse button |
| Cancel charge | `R` |
| Pick up | `F` |
| Use item / drop item | `Q` or `E` / `G` + `Q` or `E` |
| Match menu | `Esc` |

</details>

## Status

The 1v1 mode is playable from menu to rematch.

- [x] Private rooms, lobby, rounds, rematch and reconnect flow
- [x] Three support items and the shrinking arena
- [x] Synchronized character customization
- [x] Menus, HUD and settings
- [ ] Sound and music
- [ ] Testing across two separate PCs (online testing so far uses two clients on one machine)
- [ ] 2v2 and 3v3

## About the project

Dodge & Dislodge is a solo project by [@cuongdola7d-afk](https://github.com/cuongdola7d-afk). I set the game design, art direction and technical requirements, then review and playtest each change. AI coding agents are part of the workflow; the rules they work under are in [CLAUDE.md](CLAUDE.md) and [AGENTS.md](AGENTS.md). Some 2D art, including menu backgrounds and the current logo, was generated with AI image tools.

Screenshots were captured in-engine in November 2026. The Baloo 2 and Nunito fonts are used under the SIL Open Font License.
