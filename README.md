# Sky Vanguard

Sky Vanguard is a 3D arcade flight game built in Unity and C#. In **Phase 1**, you fly the Kestrel from a desert runway. The exercise is to take off, bank into a turn, provoke and recover from a stall at altitude, and put the aircraft back on its wheels. The landing counter gives immediate feedback on a successful touchdown.

## Open and fly

1. Extract the entire archive. In Unity Hub, choose **Projects → Add → Add project from disk** and select the **SkyVanguard** folder containing `Assets`, `Packages` and `ProjectSettings`.
2. Open it with **Unity 6.7 LTS, 6000.7.0f1**. Let Package Manager resolve the dependencies. The manifest includes URP, the new Input System, Unity UI with TextMeshPro, and Cinemachine. [Unity release notes](https://unity.com/releases/editor/whats-new/6000.7.0f1)
3. In the Project window, double-click **Assets → _Game → Scenes → Desert**. Press **Play** and click the Game view. The Kestrel starts on the south end of the strip, pointed north.
4. Hold **Left Shift**. At about **85 m/s** tap **S** to lift the nose, then release as the jet climbs. Hold **B** at idle to brake after landing. **R** resets the exercise.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Nose up / down | S / W | Left stick back / forward |
| Roll left / right | A / D | Left stick left / right |
| Yaw or steer left / right | Q / E | Left / right bumper |
| Increase / decrease throttle | Left Shift / Left Ctrl | Right stick up / down |
| Afterburner | Keep Left Shift held at 100% | Hold right stick fully up at 100% |
| Air brake / wheel brake | Hold B | Hold B / east face button |
| Extend or retract landing gear | G | D-pad down |
| Pause / resume | Esc | Start |
| Restart exercise | R | D-pad up |

## Features and project files

The Rigidbody receives thrust, gravity, lift, drag and side force at 50 physics ticks per second. A shared command struct lets a player or a future AI fly the same aircraft. Three spring-supported wheels handle taxi and touchdown. Brake deflection, moving gear, two original sounds and a compact test display let you see and hear the state changes.

- [Phase 1 flight guide](Docs/Phase-1.md) includes exact Inspector setup, the complete script index, flight tests and troubleshooting.
- [Semester requirements and evidence](Docs/Semester-checklist.md) maps all 15 technical minima, CCPC evidence, submission items and the viva to the project.
- [Asset credits and licenses](LICENSES.md) covers all supplied assets and Unity dependencies.
- The working scene is `Assets/_Game/Scenes/Desert.unity`. Aircraft tuning lives in `Assets/_Game/Data/Kestrel.asset`. Build settings already include Desert.

## Verification and screenshots

The C# compiles against the locally available Unity 6000.6.4f1 Editor and Input System assemblies. A separate flat-ground physics harness exercised the actual flight and gear code. Target-Editor Play Mode, gamepad hardware, visual/audio review, frame rate and a standalone Windows run remain to be verified. The supplied simulator measurements are documented in the flight guide.

For the semester README, capture the running game at the runway, during a stall, and after touchdown. Add the images here with captions. The final report also needs the actual menu and both results. The [semester checklist](Docs/Semester-checklist.md) identifies the evidence to retain.
