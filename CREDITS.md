# SkyVanguard credits

Reviewed 17 December 2026 for Unity 6000.6.4f1. See [LICENSES.md](LICENSES.md) for the original project work, 0BSD text, template attribution and Input System notices. The licenses below apply separately to imported resources.

## Project dependencies and resources

| Resource | Origin and terms |
| --- | --- |
| Terrain Tools 5.3.3 | Unity Technologies ApS, bundled with this editor. [Unity Companion License notice](Licenses/Unity-Terrain-Tools.md). The two noise components and Voronoi distances include [MIT notices](Licenses/Terrain-Tools-ThirdPartyNotices.md). The local package in `Packages/Local` retains the originals. |
| TextMeshPro Essential Resources | Unity UI 2.6.0, bundled Essential Resources package. [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license). Imported to `Assets/TextMesh Pro` for text settings, shaders, materials and fonts. |
| Liberation Sans and derived font atlases | Google Corporation (2010) and Red Hat, Inc. (2012). [SIL Open Font License 1.1 and reserved names](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt). Retain this notice with distributed font copies. |
| URP and Shader Graph 17.6.0, Input System 1.20.0, Cinemachine 6.6.0 | Unity Technologies. See [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) and the license files packaged with each dependency, including the Unity Companion Cinemachine Code License 1.0. |
| Unity Web, terrain, terrain physics, particles, trails and object pools | Built-in Unity modules and engine APIs under the [Unity Editor terms](https://unity.com/legal/editor-terms-of-service/software). |
| [DOTween Free 1.3.045](https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676) | Copyright 2014–2026 Daniele Giardini (Demigiant). Unity 6000.6 Asset Store package in [Assets/Plugins/Demigiant/DOTween](Assets/Plugins/Demigiant/DOTween/readme.txt) for HUD and warning animations. See the [DOTween license](https://dotween.demigiant.com/license.php) and [Asset Store terms](https://unity.com/legal/as-terms). Commercial and noncommercial game use allowed. Do not redistribute modified versions of the package. |

## Candidate sources

No new art, sounds or models from these catalogs were imported in this setup. For each future import, record its title, creator, asset URL, local path, license and any modifications. Keep the included notice. Prefer 1K or 2K textures for WebGL.

| Source | Intended use | Terms checked |
| --- | --- | --- |
| [Poly Haven](https://polyhaven.com/license) | HDRI skies and ground textures | CC0 1.0 for downloadable assets. Website content has separate terms. |
| [ambientCG](https://docs.ambientcg.com/license/) | PBR surfaces | CC0 1.0 for assets. |
| [Kenney](https://kenney.nl/support) | Effects, audio and models | CC0 for game assets on the asset pages. Check each pack's license file. |
| [Unity Asset Store](https://unity.com/legal/as-terms) | Free effects, audio and models | Verify each listing, including any separate publisher terms or restrictions. A free price does not grant permission to redistribute raw files. |

## Local release artwork and sound

SkyVanguard project contributors created [six original airframes](Assets/_Game/Resources/Airframes) and the [underwing tanks, pylons and missile models](Assets/_Game/Resources/FlightStores.fbx) with Blender 5.2.6. The F-16C model uses 18,860, 7,340 and 1,596 triangles at the three detail levels. The other five airframes use 23,012, 8,996 and 2,076. The three underwing meshes contain 6,888, 2,112 and 864 triangles. The [scenery](Assets/_Game/Scripts/Flight/SectorDetails.cs), [sky](Assets/_Game/Scripts/Flight/FlightAtmosphere.cs), [warning tone](Assets/_Game/Scripts/UI/MissileLaunchWarning.cs), [wind](Assets/_Game/Scripts/Audio/JetAudioController.cs) and [flares](Assets/_Game/Scripts/Weapons/FlareVFX.cs) use original geometry, textures and synthesized samples. These additions use the project terms in [LICENSES.md](LICENSES.md). No external models or recordings were imported for this release.

## Campaign music and direction

The six scripts, camera choreography and [BriefingScore.wav](Assets/_Game/Resources/BriefingScore.wav) were created for Sky Vanguard. The 30-second score uses original synthesised strings, keyboard, bass pulses and drums mixed at 24 kHz. The briefings use Cinemachine for camera control, DOTween for the unscaled timeline and the existing engine recording generated for the game. No third-party music, footage or dialogue was sampled.
