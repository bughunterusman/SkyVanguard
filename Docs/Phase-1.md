# Phase 1 · First flight

**Goal.** Take the Kestrel from a standstill to a controlled flight, recover it from a stall, and finish with a safe touchdown and stop. The flight display uses metres and metres per second for tuning, with knots alongside airspeed.

## First exercise

1. Open the saved Desert scene as described in the [README](../README.md). With throttle at zero the readout should show **ON WHEELS**, **GEAR DOWN**, and about **1 m** altitude at the aircraft origin. Press **G** while parked to check the gear interlock.
2. Hold **Left Shift**. The displayed throttle rises and **AB** appears at full power. At roughly **85 m/s** give short **S** inputs to raise the nose. Release when the climb is established. Lift-off speed varies with the rotation input. Retract the gear with **G** after the wheels are clear.
3. Climb with room to recover. At **150–220 m/s**, tap **D** to bank right, then pull gently with **S**. The bank tips the lift vector and curves the flight path. Tap **A** to level the wings.
4. At several hundred metres or higher, reduce throttle with **Left Ctrl** and raise the nose. Watch for **STALL** and the repeating pulse. Press **W** to lower the nose and add power. The warning clears when both speed and angle of attack recover.
5. For an easier landing practice, restart and make a short straight-ahead hop above the same runway. Extend the gear early. Aim for roughly **90–105 m/s** on approach. Use brief pitch inputs and small throttle changes to bring the vertical-speed display toward **−1 to −3 m/s** near the ground. Keep the wings nearly level. The single tall orange post marks the north end of the runway and the pair marks the south end.
6. On a safe touchdown **LANDINGS** increases. Reduce throttle to zero and hold **B** to stop. A hard touchdown, excessive bank or pitch, or contact with the fuselage ends the attempt. Press **R** or **D-pad up** to retry.

## Editor and Inspector

The archive contains the saved scene, prefab, materials, input asset and tuning asset. Their references are already assigned. To inspect the aircraft, double-click `Assets/_Game/Prefabs/Kestrel.prefab` in the Project window. Apply shared flight tuning in **Kestrel.asset**. Play Mode changes to scene components are temporary.

| Object or setting | Components and Inspector values |
| --- | --- |
| Project → Player → Other Settings | Active Input Handling = Input System Package (New). The Flight action map is assigned directly on Player Input Reader. |
| Project → Time and Physics | Fixed Timestep 0.02 s. Gravity (0, −9.81, 0). Keep Rigidbody simulation in Fixed Update. |
| Kestrel scene instance | Position (0, 1.40, −1120), rotation (0, 0, 0), scale (1, 1, 1), Player layer. Local +Z is the nose and +Y is up. |
| Kestrel Rigidbody | Mass 9000, Use Gravity on, Is Kinematic off, damping 0 on both axes, Interpolate, Continuous Dynamic, no frozen axes. The controller copies mass and speed limit from JetData at startup. |
| Fuselage and Main wing | Box Colliders sized by their unit cubes' local scales of (1.5, 0.85, 7.8) and (8.8, 0.18, 1.8). Wing centre (0, 0, −0.2). No Rigidbody on children. |
| Landing Gear | Terrain mask. Nose mount (0, −0.24, 2.65), left (−1.5, −0.24, −0.75), right (1.5, −0.24, −0.75). Assign each mount's **Wheel** child to the corresponding array entry. Reach 1.2 m, radius 0.22 m, spring 240000 N/m, damper 34000 N·s/m. |
| Landing Gear tuning | Travel 0.70 s, wheel brake 13 m/s², rolling resistance 0.18 m/s², lateral grip 3.5/s and taxi yaw 24°/s. Safe touchdown limits are 5 m/s sink, 12° bank and 14° pitch. |
| Flight Controller | Jet = Kestrel.asset, Brake Hinge = Air brake hinge. Full brake rotates the hinged panel 55° in 0.45 s. Extra drag follows its actual deployment. |
| Player Input Reader | Bindings = Data/Flight.inputactions. The component clones and enables the **Flight** action map. Keyboard and gamepad use the same actions. |
| Flight Readout and Audio Source | Greyout threshold 7 G for 4 s. Assign GearMotor.wav to Gear Motor. Audio Source uses Stall.wav, Loop on, Play On Awake off, volume 0.25, spatial blend 0. |
| Flight session | Game Manager references the Kestrel Flight Controller. Horizontal limits ±10000 m in X and Z. Return time 10 s. |
| Flight range | 2600 × 60 m marked runway. One Terrain box supports both the strip and surrounding sand, with its top at Y = 0. Paint and orange markers are visual references. |
| Test camera | Child of the player in Desert. Local position (0, 3.6, −15), pitch 8°, FOV 62°, clip planes 0.25 and 16000. MainCamera tag, one Audio Listener. |
| Build Profiles | The shared Scene List includes Desert as the enabled first scene for this phase. A custom profile that overrides the scene list must also include Desert for restart. |

The five named layers occupy slots 8–12. In **Edit → Project Settings → Physics**, Player and Enemy each interact with all five. Terrain also interacts with Projectile. Projectile–Projectile, Projectile–Trigger, Terrain–Terrain, Terrain–Trigger and Trigger–Trigger are disabled. A gear ray checks only Terrain.

The Editor command **Sky Vanguard → Phase 1 → Open or create flight range** opens the saved range. In a fresh Universal 3D project with the complete `Assets/_Game` folder and required packages, the same command creates and wires the original scene, prefab and materials if absent.

## Flight tuning

| Kestrel value | Starting setting |
| --- | --- |
| Engine and speed | 80000 N dry thrust, 125000 N afterburner, 0.35 throttle units per second, 400 m/s speed cap |
| Air and wing | 28 m² area, sea-level density 1.225 kg/m³, scale height 8500 m |
| Lift curve in degrees | (−90, 0), (−10, −0.5), (0, 0.1), (15, 1.2), (20, 1.35), (30, 0.7), (90, 0). The end keys control extreme attitudes. |
| Drag | Base 0.02, induced 0.10 × lift coefficient², fully extended gear +0.025, full air brake +0.10. Side force coefficient 0.9. |
| Controls | Pitch 60°/s, roll 180°/s, yaw 20°/s, response time 0.16 s. Peak authority from 150–220 m/s, low-speed multiplier 0.28, top-speed multiplier 0.42. Wing lift limited to ±9 times aircraft weight. |
| Stall | Enters below 70 m/s or above 24° absolute angle of attack while airborne. Clears at 78 m/s or more and 16° or less. Stalled authority 0.25 and nose-drop rate 18°/s. Rotation reference 85 m/s. |
| Hangar data | Kestrel, five stats at 7/10, unlock mission 0, health capacity 100. Damage is scheduled for Phase 5. |

For a numerical check, a level 9000 kg Kestrel weighs about 88.3 kN. At 85 m/s at sea level, its dynamic pressure times wing area is about 124 kN. The wing therefore needs a lift coefficient around 0.71 to carry the jet. Raising the nose brings the curve through that value. The throttle alone does not command lift-off.

## File list and script explanations

Each link opens a complete C# file.

| File | What it does |
| --- | --- |
| [JetData.cs](../Assets/_Game/Scripts/Flight/JetData.cs) | Stores the Kestrel's editable engine, wing and control values. The prefab and future hangar can reference the same asset. |
| [FlightCommand.cs](../Assets/_Game/Scripts/Flight/FlightCommand.cs) | Holds pitch, roll, yaw, throttle change and brake for one pilot. Holding the latest command allows multiple physics ticks to read the same input. |
| [PlayerInputReader.cs](../Assets/_Game/Scripts/Flight/PlayerInputReader.cs) | Reads named Input Actions once per rendered frame. It passes the values to the controller and handles gear, pause, restart and gamepad disconnection. |
| [FlightController.cs](../Assets/_Game/Scripts/Flight/FlightController.cs) | Computes air density, signed angle of attack, lift and drag in FixedUpdate. It smoothly drives angular rates, updates brake animation and reports stalls and airframe strikes. |
| [LandingGear.cs](../Assets/_Game/Scripts/Flight/LandingGear.cs) | Moves the three wheels through extension and models each loaded strut with a downward ray, spring and damper. It evaluates the incoming sink rate and attitude before counting a landing. |
| [GameManager.cs](../Assets/_Game/Scripts/Core/GameManager.cs) | Tracks the running, paused and failed exercise and the time outside the range. It freezes physics and audio together and reloads Desert for a retry. |
| [FlightReadout.cs](../Assets/_Game/Scripts/UI/FlightReadout.cs) | Listens to flight samples and stall and gear events. It presents telemetry at 10 Hz, sounds warnings and darkens the edges during sustained high G. |
| [PhaseOneSetup.cs](../Assets/_Game/Editor/PhaseOneSetup.cs) | Creates the practice range and connects its assets in the Editor. Its menu command also configures the layer interactions and the scene list. |

The other game assets are `Data/{Kestrel.asset, Flight.inputactions}`, `Prefabs/Kestrel.prefab`, `Scenes/Desert.unity`, `Audio/{Stall.wav, GearMotor.wav}` and the seven materials **Airframe, Canopy, Rubber, Signal, Chalk, Asphalt, Sand**. Project settings, URP settings, the package manifest and asset metadata are included.

## Test checklist

- [ ] Park for five seconds. The jet settles, the stall tone stays silent, and gear remains locked down on a G press.
- [ ] Taxi at low power, steer both ways and brake. Releasing Shift retains the throttle setting and disengages afterburner.
- [ ] Rotate near 85 m/s. Establish a climb, retract the gear, and check for **MOVING → UP** and the motor sound. Extend before landing.
- [ ] Bank and pull at 150–220 m/s. Verify the flight path changes and a sustained turn bleeds speed at reduced power. Hold and release B in flight. Check both the moving panel and the change in deceleration.
- [ ] Enter a stall at altitude, hear the repeating tone, then recover. Verify it clears only after both recovery thresholds are met.
- [ ] Land gently and brake to rest. Retry with gear up, excess sink or a steep wing-low attitude. Compare the landing counter with the explicit failure reason.
- [ ] Leave the range, return before 10 s and confirm the timer clears. In a second run stay outside for 10 s and restart after the failure. To shorten this test, temporarily set **Flight session → Half Map Size** to 1200 in Play Mode.
- [ ] Pause during a warning. Position, warning audio and the timer should freeze. Resume and repeat with a physical gamepad. Unplug it and verify Esc can resume play.
- [ ] Verify the Game view and Console in Unity 6000.6.4f1. Repeat the flight, pause and retry in a Windows Development Build before recording a pass.

**Recorded checks.** The eight C# files compiled against the installed Unity 6000.6.4f1 assemblies. A separate fixed-step harness ran the actual flight and gear methods with modeled forces and a flat contact plane. All 15 checks passed, including lift-off at 90.6 m/s, touchdown at 1.7 m/s sink, stall recovery, banking into a turn, braking to rest and rejection of excessive sink. These numbers describe that scripted input and test ground. Unity 6000.6.4f1 Play Mode and Windows player testing are outstanding.

## Common errors and fixes

| Symptom | Check or fix |
| --- | --- |
| Hub opens a new blank scene | Double-click the saved Desert scene. Confirm one Kestrel, one Flight session and one tagged camera in the Hierarchy. |
| Input System namespace error or no response | Resolve the packages in Window → Package Management → Package Manager. Confirm Active Input Handling, restart the Editor if prompted, and focus the Game view. Check Flight.inputactions on the prefab. |
| Jet sinks through the runway | Confirm the range surface has a Box Collider, its layer is Terrain and Landing Gear includes that layer. Keep paint free of colliders. |
| Jet accelerates along the strip but stays down | Check airspeed in m/s. Tap S to rotate around 85 m/s and watch vertical speed. W lowers the nose. |
| Landing fails on a seemingly fast but level pass | Watch vertical speed and bank at the instant a wheel touches. An extended, locked gear and shallow descent are both needed. A wing can hit before a wheel if the jet is banked. |
| Pink surfaces or silent warnings | Verify Graphics and the active Quality level reference a URP asset. For audio, check Game view Mute, the single Audio Listener and both clip assignments. |
| Retry cannot load the scene | Add Desert to the enabled scene list used by the active build profile. The supplied project includes it in the shared list. |
