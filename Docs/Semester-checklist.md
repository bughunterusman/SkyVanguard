# Semester submission checklist

The course asks for a complete, demonstrable Unity game within the remaining two weeks. The current milestone is the Phase 1 flight range. The final submission target is a standalone Windows game with the playable sequence **MainMenu → Desert → Results → Retry or Menu**. A passing flight through four rings followed by a safe landing provides a clear win in *First Wings*. A crash or range timeout provides a reproducible loss.

## Mandatory technical minima

“In source” means the implementation or asset is included. Record a pass only after observing its behaviour in the target Editor or Windows build. Future milestones below are acceptance criteria.

| Course requirement | Phase 1 evidence | Final demonstration or remaining work |
| --- | --- | --- |
| 1 functional 2D or 3D game | 3D flight exercise in Desert with a camera and original block-built jet | Run a complete mission from the opening menu through results in Windows. |
| 3 functional scenes | Desert is saved and registered. | Add distinct MainMenu and Results scene assets during the mission/menu phases. Set MainMenu first in the Windows scene list. Results must handle wins and losses, show run data, and support retry and menu. |
| 1 controllable player | Kestrel Rigidbody, input map and player reader | Take off, turn and land on keyboard, then demonstrate the same controls on gamepad. |
| 5 interactive GameObjects | Player Kestrel and collidable range surface; the runway stripes are decoration. | Show five identifiable interactions across the game, e.g. player aircraft responds to controls, terrain supports or crashes it, checkpoint validates passage, scout reacts to player, and radar installation takes damage. Capture each outcome. |
| 5 functional C# scripts | Five runtime behaviours: PlayerInputReader, FlightController, LandingGear, FlightReadout and GameManager. Additional data, command and Editor scripts are included. | Explain one input-to-output example for each runtime behaviour. |
| 3 reusable prefabs | Kestrel.prefab is instantiated in Desert. | Reuse a CheckpointRing along routes and a pooled effect or projectile across repeated spawns. Show the three assets and their instances. |
| 2 input actions | Eight named actions: Pitch, Roll, Yaw, Throttle, Brake, Gear, Pause, Restart. | Show the bindings and perform at least two different actions in the build. |
| 2 functional collision interactions | Airframe–ground contact ends the run. Gear rays also implement physical support and validate touchdown. | Show a solid ground impact producing a loss and a distinct checkpoint trigger advancing progress. Keep before/after screenshots. |
| Rigidbody and Colliders | Rigidbody and two solid airframe Box Colliders, a Terrain Box Collider and three suspension rays | Inspect the collision layers. Demonstrate controlled touchdown followed by a separate hard-impact test. |
| 2 functional animations | Procedural wheel extension/retraction and hinged air-brake deflection. Support unlocks only when the gear reaches full extension. Brake drag uses the panel's deployment fraction. | Record G in flight and B press/release. Show intermediate movement and its gameplay effect. |
| 4 functional UI elements | Live telemetry, configuration and contextual notices in the temporary flight readout | Demonstrate four distinct final UI elements, e.g. a working Fly button, objective counter, live throttle bar and Retry button. |
| 5 gameplay mechanics | Examples in source include throttle/afterburner, banked flight, stall/recovery, wheel/air braking, landing evaluation and timed range return. | Perform five and explain the success or failure response of each. |
| Progress tracking | Successful landing count and out-of-range timer | Show one count increasing and the countdown resetting on return. Show ordered ring progress and terminal result in the final mission. |
| 2 sound effects | Stall.wav repeats during a stall. GearMotor.wav plays when gear begins moving. | Hear both through the game, test pause/resume and retain a short gameplay recording. |
| Working, tested Windows build | Project targets Unity 6000.6.4f1 and has a shared desktop scene list. A Windows executable is outstanding. | Build Windows x86-64; run the extracted build with Unity closed. Test menu → win → retry → loss → menu and archive the entire folder. |

## CCPC mapping

These three mappings use problems already represented in Phase 1 code. The supporting observations from the modeled test are documented in the flight guide. Attach footage or measurements from the real Windows player when completing the report.

| Selected CCPC | Problem or challenge identified | Implemented solution | Supporting evidence |
| --- | --- | --- | --- |
| CCPC2 · Depth of analysis required | Forward speed by itself cannot distinguish a damaging vertical arrival from a safe, fast landing. Suspension forces also change the velocity after contact. | LandingGear records the first contact after sustained time airborne, projects incoming velocity onto the sampled ground normal, checks bank and pitch, then counts or rejects the touchdown. | [LandingGear.Step](../Assets/_Game/Scripts/Flight/LandingGear.cs). The modeled run accepted a touchdown at 1.7 m/s sink and rejected an 11 m/s sink. Repeat with the vertical-speed and landing-counter displays visible. |
| CCPC3 · Depth of knowledge required | The same model must vary lift, drag and stall response with airspeed, angle of attack and altitude while staying controllable at game speed. | FlightController computes signed pitch-plane angle of attack, density, dynamic pressure, a lift-curve lookup and induced drag. Separate stall entry and recovery thresholds prevent warning chatter. | [FlightController](../Assets/_Game/Scripts/Flight/FlightController.cs) and [Kestrel tuning](../Assets/_Game/Data/Kestrel.asset). Modeled flight entered a stall at 68 m/s and recovered after exceeding 78 m/s with a smaller angle of attack. |
| CCPC8 · Interdependence | Render-frame inputs, fixed-step physics, moving surfaces, warning audio and session pause must agree about the aircraft state. | The reader supplies a held command. The controller applies physics and emits samples and stall events. Gear motion gates wheel support. The readout consumes events, and GameManager freezes simulation time and audio together. | [PlayerInputReader](../Assets/_Game/Scripts/Flight/PlayerInputReader.cs), [FlightReadout](../Assets/_Game/Scripts/UI/FlightReadout.cs), [GameManager](../Assets/_Game/Scripts/Core/GameManager.cs). Show gear transit, lock, then touchdown. Pause during a warning and demonstrate its behaviour on resume. |

## Two-week delivery order

- **First week.** Validate and commit the Phase 1 exercise, then progress through the approved phases. Collect screenshots of working controls, two animations and the two sounds in use. Make an early Windows smoke build once the Editor run passes.
- **Second week.** Reserve time for an end-to-end *First Wings* run, three-scene flow, mandatory interactions, clean-machine Windows testing, documentation and viva rehearsal. Keep the five-mission design in the development backlog as its phases arrive. Protect the working submission from optional WebGL and multiplayer work.

The instructor announces the actual deadline. Record that date in the final report or project tracker. The handout gives a two-week window.

## Final submission and evidence

- [ ] **Complete Unity project.** Include Assets, Packages, ProjectSettings, scenes, scripts, prefabs, materials, audio and their metadata. Commit the resolved packages-lock.json after opening in the target Editor. Make a separate restorable backup.
- [ ] **Windows player.** Choose File → Build Profiles → Windows, x86-64. Enable MainMenu, Desert and Results. Build to `Builds/Windows`. Distribute the executable, its Data directory, UnityPlayer.dll and all other generated files together. Launch it from a clean extracted folder with Unity closed. Record version, build date, machine, test outcomes and observed frame rate.
- [ ] **Report.** Include title and introduction, concept and objectives, gameplay and controls, screenshots of the running game, major scripts, mechanics, GameObjects/prefabs/physics/collisions, the CCPC table with evidence, test outcomes, and credits. The README, flight guide and credits supply the Phase 1 portions. Include real menu, gameplay, win and loss captures with captions.
- [ ] **GitHub.** The archive includes a local Git baseline, source README and Unity .gitignore. Continue with genuine commits as each feature or fix lands. Publish the complete source repository, add gameplay screenshots to its README, verify instructor access and supply the repository URL.
- [ ] **LinkedIn.** Publish a professional showcase of the completed project. Include the title, concept, implemented features, Unity/C# tools, a screenshot or gameplay video, a genuine learning outcome, the GitHub link and relevant tags such as #Unity and #GameDevelopment. Supply the published post URL.
- [ ] **Viva.** Launch the Windows build. Introduce the objective, demonstrate control, interactions, physics, animations, sound and UI. Show a win, retry, and failure. Open the scripts that produced those outcomes. Show the Git history and explain your own contribution, tuning decisions, test results and external resources.

## Final QA record

Run each row on the Windows build intended for submission. Enter the tested version, result and screenshot or video reference in the last column.

| Test | Expected observation | Windows result / evidence |
| --- | --- | --- |
| Scene flow | Main menu launches Desert. Win and loss both load Results. Retry loads a fresh run. Menu returns to MainMenu. | Pending |
| Controls and objects | Both control schemes work. Five named interactive objects give observable responses. | Pending |
| Physics and mechanics | Ground impact fails, rings advance, safe landings succeed. Demonstrate five mechanics. | Pending |
| Progress and state | Only the current objective advances. Pause freezes timers and audio. Retry clears the previous run. | Pending |
| Animation, audio and UI | Two animations, two effects and four UI elements respond to the intended actions. Display values match game state. | Pending |
| Standalone and performance | Extracted player launches without Unity Editor. All major features run, and the frame-rate measurement identifies the test hardware and scene. | Pending |
| Submission links | A fresh clone opens, README screenshots display, Git history is readable, and the repository and LinkedIn links are accessible to the instructor. | Pending |
