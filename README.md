# Sky Vanguard

Fly six jets through desert valleys, red rock canyons and high cloud layers in this 3D arcade flight game. Play a six-mission campaign or switch to free flight to practice takeoffs and landings, try different lighting, or fly against opponents.

![Flying through the canyon](Docs/Screenshots/canyon.png)

## Run in Unity

1. Clone this repository or extract the GitHub source ZIP.
2. In Unity Hub, open the folder containing `Assets`, `Packages` and `ProjectSettings` with Unity **6000.6.4f1**. Allow the initial package import to finish.
3. Open `Assets/_Game/Scenes/MainMenu.unity` and press **Play**. Choose **Free Flight → Practice** for a quiet first flight or **Quick Dogfight** to start in the air.
4. For a standalone build, install Windows Build Support in Unity Hub and choose **Sky Vanguard → Build Windows Executable** in the editor. Run the executable from `Builds/Windows` with its data folder alongside it.

## Gameplay

| Cockpit instruments | Exterior camera |
| --- | --- |
| ![Cockpit view](Docs/Screenshots/pilot.png) | ![Desert flight](Docs/Screenshots/desert.png) |
| ![Runway](Docs/Screenshots/runway.png) | ![Night flight](Docs/Screenshots/night.png) |

The game uses C#, Unity 6, the Universal Render Pipeline and the Unity Input System. The flight controller updates lift and drag at 50 Hz. Small inputs support fine corrections, while larger inputs give faster turns, climbs and dives. Computer-controlled jets track altitude and speed from staggered positions. The cockpit and chase cameras share the same flight state.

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
| Flight assist / manual | `H` | D-pad right |
| Fine control | Hold `Left Alt` | Hold left trigger |
| Flight Test Diagnostics | `F2` | — |

## Source guide

- [Flight and aircraft systems](Assets/_Game/Scripts/Flight) cover the controls, landing gear, aircraft geometry and terrain.
- [Opponent behavior](Assets/_Game/Scripts/AI) and [mission flow](Assets/_Game/Scripts/Missions) control encounters and objectives.
- [Scenes](Assets/_Game/Scenes) include the main menu, all three environments and the debrief.
- [Asset credits and licenses](LICENSES.md) cover original work, development assistance and Unity resources.
