# Sky Vanguard

[Play the published game on itch.io](https://bughunterusman.itch.io/skyvanguard) · [Source](https://github.com/bughunterusman/SkyVanguard)

Fly six jets across five environments in a Unity 6 arcade flight game. Choose **Missions** for a six-operation campaign, **Quick Dogfight** for survival waves or **Free Flight** to practice a landing. Each campaign briefing runs for 30 seconds and can be skipped.

![F-16C over the city during a missile warning](Docs/Screenshots/CityLaunch.png)

## Run in Unity

1. Open the project folder in Unity Hub with **6000.6.4f1**. Allow the packages to resolve.
2. Import [DOTween Free 1.3.045](https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676) from My Assets and run its setup if it is missing. Import TMP Essential Resources when Unity prompts you.
3. Open `Assets/_Game/Scenes/MainMenu.unity` and press Play. Start with **Free Flight** and **Practice** for passive targets.
4. For Windows, install Windows Build Support and choose **Sky Vanguard → Build Windows Executable**. Then run [Play.cmd](Play.cmd) from the project folder.

## First flight

Choose a difficulty on the main menu. **Quick Dogfight** starts in the air over the selected map. Click the map selector above the aircraft card to cycle locations. **Free Flight** lets you choose the time of day and starting position. Select **Practice** for passive targets and route gates.

| Difficulty | Live Free Flight opponents | Enemy HP | Missile interval | Full rearm |
| --- | ---: | ---: | ---: | ---: |
| Easy | 2 | 40 | 14 s | 10 s |
| Medium | 3 | 60 | 10 s | 15 s |
| Hard | 4 | 75 | 8 s | 18 s |

Quick Dogfight starts with two aircraft. Clear each wave for a five-second break. The following waves bring three, four and then five fighters. Campaign and Free Flight use fixed groups. Each store refills independently when empty. A missile deals 25 damage and a cannon hit deals 4 or 5.

## Campaign briefings

Select **Missions**, choose an operation and press **Fly Mission**. A 30-second briefing shows the selected jet in the mission area. **Skip** in the upper right hands control back early. The mission timer, weapons and enemy AI wait for the briefing to end. In Scramble you take off yourself after taxiing into position. Free Flight and Quick Dogfight start directly.

| Operation | Location | Assignment |
| --- | --- | --- |
| Scramble | Nellis Desert Range | Protect the runway crew from a reconnaissance flight. |
| Valley Intercept | Emerald Basin | Clear the river route for a rescue flight. |
| Radar Strike | Obsidian Ridge | Silence three radars and defeat the defending flight. |
| Canyon Run | Red Rock Gorge | Follow five gates through the gorge and break the blockade. |
| Above the Clouds | Upper Troposphere | Clear the airspace over an island distress call. |
| Nightfall Raid | Meridian City | Stop the raid and disable the radar network near the bridges. |

The closing card uses the actual gate, aircraft and radar counts for your difficulty. Each operation requires the full route and all listed targets.

## Turning and visibility

- Press **P** to pause or resume, including in a browser. The browser version also pauses a flight if the window loses focus.
- Tap **A** or **D** to bank. Hold either key for about 1.5 seconds in assisted flight to roll once. The progress bar shows when the roll is about to start. Release to level out, then press again for another roll. Gear must be up, with enough airspeed and terrain clearance. You can turn this feature off in **Controls & Briefing**.
- Hold **W** to climb or **S** to dive. Use **Right Shift** for fine adjustments. **H** switches between assisted flight and manual control. In manual flight, bank and then pull back to turn.
- Hold **V** for a rear view, then release to return. Press **C** to switch between cockpit and chase cameras.
- A **Terrain ahead** warning appears when your flight path leads into terrain or a building with the gear raised. Climb or turn clear.
- To take off, hold **Left Shift**, pull up with **W** at the indicated speed and raise the gear with **G**.
- **MISSILE LAUNCH** counts missiles tracking you. Listen for the rising beep and tap the flare control repeatedly as the missile closes. Each press releases one flare.

## City and Jungle

These are Unity Play mode captures. The F-16C is under missile attack above the city. The F-35C is approaching a gate in the jungle valley.

![F-35C over a forested valley in Jungle](Docs/Screenshots/JungleFlight.png)

## Golden hour over the desert

![Free flight over the desert at golden hour](Docs/Screenshots/GoldenValley.png)

The aircraft skin shows seams, rivets and wear. Exhaust glow follows throttle. Layered clouds, distance haze and terrain shading change the appearance of each route as the light changes.

## Browser build

Install Web Build Support for Unity 6000.6.4f1. In the editor, choose **Sky Vanguard → Build itch.io Web Player**. The export goes to `Builds/Web`. Serve that folder over HTTP, with `index.html` at the site root. A browser cannot load the build by opening the HTML file directly from disk.

## Earlier screenshots

| Main Menu | Plane Hangar |
| --- | --- |
| ![Main Menu](Docs/Screenshots/01-main-menu.png) | ![Plane Hangar](Docs/Screenshots/02-hangar.png) |

| Campaign Missions | In-Flight Gameplay |
| --- | --- |
| ![Campaign Missions](Docs/Screenshots/03-missions.png) | ![Gameplay](Docs/Screenshots/04-gameplay.png) |

## Controls

| Action | Keyboard / Mouse | Gamepad |
| --- | --- | --- |
| Pitch (Nose Up / Down) | `W` / `S` | Left Stick Y |
| Turn / hold to roll | `A` / `D` | Left Stick X |
| Yaw / Runway Steering | `Z` / `E` | LB / RB |
| Throttle / Afterburner | `Left Shift` / `X` | Right Stick Y |
| 20mm Nose Cannon | `Space` or `Left Click` | Right Trigger |
| AIM-9 Guided Missile | `Q` or `F` | `A` / South Button |
| Release one flare | `Right Click` | — |
| Cycle Lock Target | `T` | `Y` / North Button |
| Rear view | Hold `V` | Hold right stick button |
| Cockpit / Chase Camera | `C` | Select / View |
| Landing Gear | `G` | D-Pad Down |
| Air Brake / Wheel Brake | Hold `B` | `B` / East Button |
| Pause / Restart | `Esc` or `P` / `R` | Start / D-Pad Up |
| Flight assist / manual | `H` | D-pad right |
| Fine control | Hold `Right Shift` | Hold left trigger |
| Flight Test Diagnostics | `I` | — |

## Key Features

- **6 Selectable Fighter Jets (`Assets/_Game/Resources/Jets/`):** Kestrel F-16C, Phantom F-35C, Hornet F/A-18E, Tomcat F-14D, Fulcrum MiG-29, and Felon Su-57 — each with a Blender airframe, three levels of detail, animated flight surfaces, a procedural fallback, single or twin exhausts, and `JetData` flight performance tuning.
- **6 campaign missions and 5 environments.** The Desert scene hosts the desert, jungle and city layouts. Terrain, scenery, routes and collision geometry are generated at runtime. Canyon and HighAltitude use their own scenes. All five locations support Day, Golden, Sunset and Night lighting.
- **Aerodynamic Flight Model:** 50 Hz fixed-timestep lift-curve evaluation, induced drag, air-density falloff, stall/recovery hysteresis, spring-damper landing gear, and G-load greyout.
- **3D Cockpit & Chase Cameras:** Toggle between Chase view (with afterburner plumes and wingtip contrails) and Cockpit view (canopy arch, transparent HUD glass, live radar MFD, and animated stick/throttle).
- **Combat & Interactive Objectives:** Swept-ray 20mm cannon, proportional-pursuit lock-on missiles, autonomous banking enemy fighter AI, rotating ground SAM radar sites, and tactical waypoint rings.
- **Procedural Audio:** 11 original synthesized `.wav` sound effects for turbine engine, afterburner roar, cannon, missile launch, lock tone, explosions, checkpoints, stall warning, gear motor, and UI feedback.
- **Visual details** include a procedural sky, drifting cloud layers, textured ridges, illuminated runway edges, animated tailplanes and airbrakes, and expanding fire and smoke.
- **Live opponents** follow your flight path from staggered positions behind you. They adjust speed as you accelerate or slow down, follow turns and make staggered passes before circling back. Terrain blocks shots. Practice targets never fire.

## Source guide

- [Flight and aircraft](Assets/_Game/Scripts/Flight) handle aerodynamics, controls and the six airframes.
- [Campaign logic](Assets/_Game/Scripts/Missions) controls the briefings, route gates and mission objectives.
- [Weapons](Assets/_Game/Scripts/Weapons) and [opponents](Assets/_Game/Scripts/AI) handle missiles, flares and combat.
- [Web and Windows test results](Docs/Verification.md) document what was verified.
- [Project license](LICENSES.md) and [credits](CREDITS.md) cover the assets and dependencies.
