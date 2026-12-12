# Sky Vanguard

**Sky Vanguard** is a 3D arcade combat flight simulator built in **Unity 6000.6.4f1** and **C#** using the Universal Render Pipeline (URP) and the Unity Input System. Designed with a sleek dark-and-gold tactical aesthetic, it features six selectable fighter aircraft, a six-mission campaign across three distinct 3D environments (Desert Valley, Red Rock Canyon, and High-Altitude Cloud Stratosphere), free flight, interactive cockpit and chase cameras, guided missiles, 20mm nose cannon, enemy fighter AI, and ground SAM radar installations.

## Quick Launch

- **Play Standalone Windows Game:** Double-click **[Play Sky Vanguard.lnk](Play%20Sky%20Vanguard.lnk)** or run `Builds/Windows/Sky Vanguard.exe` (no Unity Editor required).
- **Open Unity Project:** Double-click **[Open Sky Vanguard.cmd](Open%20Sky%20Vanguard.cmd)** or open this folder in **Unity Hub (6000.6.4f1)**; startup automation opens `Assets/_Game/Scenes/MainMenu.unity`.

## Screenshots

| Main Menu | Plane Hangar |
| --- | --- |
| ![Main Menu](Docs/Screenshots/01-main-menu.png) | ![Plane Hangar](Docs/Screenshots/02-hangar.png) |

| Campaign Missions | In-Flight Gameplay |
| --- | --- |
| ![Campaign Missions](Docs/Screenshots/03-missions.png) | ![Gameplay](Docs/Screenshots/04-gameplay.png) |

## Controls

| Action | Keyboard / Mouse | Gamepad |
| --- | --- | --- |
| Pitch (Nose Up / Down) | `S` / `W` | Left Stick Y |
| Roll (Bank Left / Right) | `A` / `D` | Left Stick X |
| Yaw / Runway Steering | `Q` / `E` | LB / RB |
| Throttle / Afterburner | `Left Shift` / `Left Ctrl` | Right Stick Y |
| 20mm Nose Cannon | `Space` or `Left Click` | Right Trigger |
| AIM-9 Guided Missile | `F` or `Right Click` | `A` / South Button |
| Cycle Lock Target | `T` | `Y` / North Button |
| Cockpit / Chase Camera | `C` | Select / View |
| Landing Gear | `G` | D-Pad Down |
| Air Brake / Wheel Brake | Hold `B` | `B` / East Button |
| Pause / Restart | `Esc` / `R` | Start / D-Pad Up |
| Flight Test Diagnostics | `F2` | — |

## Key Features

- **6 Selectable Fighter Jets (`Assets/_Game/Resources/Jets/`):** Kestrel F-16C, Phantom F-35C, Hornet F/A-18E, Tomcat F-14D, Fulcrum MiG-29, and Felon Su-57 — each with distinct 3D lofted airframe geometry, single or twin exhausts, and `JetData` flight performance tuning.
- **6 Campaign Missions & 3 Environments:** `Desert`, `Canyon`, and `HighAltitude` scenes plus `MainMenu` and `Results`, supporting Day, Golden, Sunset, and Night lighting.
- **Aerodynamic Flight Model:** 50 Hz fixed-timestep lift-curve evaluation, induced drag, air-density falloff, stall/recovery hysteresis, spring-damper landing gear, and G-load greyout.
- **3D Cockpit & Chase Cameras:** Toggle between Chase view (with afterburner plumes and wingtip contrails) and Cockpit view (canopy arch, transparent HUD glass, live radar MFD, and animated stick/throttle).
- **Combat & Interactive Objectives:** Swept-ray 20mm cannon, proportional-pursuit lock-on missiles, autonomous banking enemy fighter AI, rotating ground SAM radar sites, and tactical waypoint rings.
- **Procedural Audio:** 11 original synthesized `.wav` sound effects for turbine engine, afterburner roar, cannon, missile launch, lock tone, explosions, checkpoints, stall warning, gear motor, and UI feedback.

## Project Documentation

- [Final Project Report](Docs/Project-Report.md) — Complete 10-section semester report including CCPC mapping, architecture, and QA summary.
- [Semester Submission Checklist](Docs/Semester-checklist.md) — Verification of all 15 mandatory technical minima and deliverables.
- [Phase 1 Flight Guide](Docs/Phase-1.md) — Detailed aerodynamics, Inspector setup, and flight-test parameters.
- [LinkedIn Showcase Draft](Docs/LinkedIn-Showcase.md) — Ready-to-publish post for final submission.
- [Asset Credits & Licenses](LICENSES.md) — Attribution for all original and Unity package resources.
