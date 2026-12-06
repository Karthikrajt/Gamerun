# WILD RUN – Animal Kingdom Adventure

An original 3D endless runner for Android (landscape), built with **Unity 6 LTS**, **C#** and the
**Universal Render Pipeline**. You play a Bengal tiger racing through the Jungle Kingdom: switch lanes, jump,
slide, avoid obstacles and collect coins and gems.

> **Status: Milestone 1 – playable tiger runner.** Visuals and audio are procedural placeholders (built from
> primitives and synthesised at runtime) so the game is playable with no imported art. Realistic models and
> animations are Milestone 5.

## Run the game in Unity

1. Install **Unity 6 LTS (6000.0.x)** with **Android Build Support** (OpenJDK + Android SDK/NDK) via Unity Hub.
   The project was authored for `6000.0.47f1`; any 6000.0.x patch is fine. Accept the Hub's prompt if your patch differs.
2. Unity Hub → **Add project from disk** → select this folder. The first import downloads the packages in
   `Packages/manifest.json` (URP, Input System, uGUI, Test Framework).
   * If the Input System asks to enable the new input backends and restart, either answer works: the game supports
     the new Input System, the legacy Input Manager, or both.
3. On first load, **Wild Run → Configure Project (URP + Android)** runs automatically (check the Console for
   `[WildRun] Project configured`). It:
   * creates `Assets/WildRun/Settings/WildRun_URP.asset` (+ renderer) and assigns it in Graphics/Quality settings,
   * creates shader template materials in `Assets/WildRun/Resources/WildRun/`,
   * sets landscape orientation, Linear colour, Android IL2CPP/ARM64, min API 26 and the build scene list.
   You can re-run it from the **Wild Run** menu at any time.
4. Open **`Assets/WildRun/Scenes/JungleRunner.unity`** (or **Wild Run → Open Jungle Runner Scene**) and press **Play**.
   For a phone-like view, set the Game view to a landscape resolution such as 1920×1080 or 2400×1080.
   * If the scene fails to open, run **Wild Run → Rebuild Jungle Runner Scene**. It regenerates the scene, which only contains
     the `WildRun Bootstrap` object with `RunnerConfig` assigned.

### Controls

| Action | Touch (Android) | Keyboard (Editor) |
|---|---|---|
| Change lane | Swipe left / right | ← → or A / D |
| Jump | Swipe up | ↑, W or Space |
| Slide (in the air: dive, then slide) | Swipe down | ↓ or S |
| Pause / resume | II button / Back | Esc or P |
| Start / restart | RUN! / RUN AGAIN buttons | Enter or Space (R on game over) |

Mouse drags also act as swipes in the Editor.

### Build an APK

**In Unity:** **Wild Run → Build Android APK** writes `Builds/Android/WildRun.apk` (signed with Unity's debug key:
fine for installing on your own phone, not for the Play Store).

**Without installing Unity (GitHub Actions):** `.github/workflows/android-apk.yml` builds the APK on GitHub's servers.
1. Add three repository secrets (Settings → Secrets and variables → Actions): `UNITY_EMAIL`, `UNITY_PASSWORD` and
   `UNITY_LICENSE` (the contents of `Unity_lic.ulf` from a machine where Unity Hub is signed in; paths are listed at
   the top of the workflow). A free Unity Personal licence works.
2. Actions → **Android APK** → **Run workflow** (it also runs on every push that touches the project).
3. Download the **WildRun-apk** artifact from the finished run, unzip it, copy `WildRun.apk` to the phone and
   install it (allow "Install unknown apps" for your file manager or browser).

The same workflow runs the logic tests and the Unity EditMode + PlayMode tests.

Change the package name (`com.wildrungames.wildrun`) and create a release keystore before publishing.

## Gameplay (Milestone 1)

* **Three-lane runner**: constant forward run, smooth lane changes (also mid-air), jump with input buffering,
  slide, dive-to-slide from the air.
* **Obstacles**: fallen tree (full width, jump), large rock (change lane), wooden barrier (jump), campfire (jump),
  deep pit (jump), hanging vines (slide), broken bridge (full width, jump).
* **Fair generation**: every row always has a lane that can be run, jumped or slid through. That lane is reachable
  from the previous row's safe lanes given the time available at the current speed. Rows are never closer
  than a full jump plus recovery time. This is verified by an autopilot simulation (see Tests).
* **Collisions**: head-on hits end the run (knock-over or fall animation). A side bump while changing lanes
  bounces you back with a "Careful!" warning. A second bump within 6 s ends the run.
* **Coins and gems**: coin trails, arcs over jumpable obstacles, low lines under vines. Pickups pop and fly to the tiger,
  and the coin sound rises in pitch during a streak.
* **Score**: 1 point per metre + 10 per coin + 50 per gem. Best score and distance are saved locally.
* **Difficulty**: speed eases from 13 to 30 m/s over 5 km. Obstacle spacing shrinks and multi-lane, full-row and
  jump/slide combinations become more frequent over 3 km.
* **Game states**: Initializing → MainMenu → Ready (3-2-1 countdown) → Running ⇄ Paused → GameOver → Restarting.
  Auto-pause when the app loses focus or goes to the background.
* **Track**: pooled 40 m segments in 4 configurations (Jungle Trail, Dense Canopy, River Bank, Ancient Ruins),
  recycled behind the player. Fog hides spawning.
* **Camera**: smooth third-person chase camera with configurable distance/height, speed-based FOV, shake on
  impacts and a front "showcase" framing in the menu.

All tuning values live in **`Assets/WildRun/ScriptableObjects/Config/RunnerConfig.asset`** (motor, difficulty,
collectibles, score, track, camera, collision). Set `randomSeed` to a non-zero value for a repeatable layout.

## Project layout

```
Assets/WildRun/
  Scenes/JungleRunner.unity            Single bootstrap object; everything else is built at runtime
  ScriptableObjects/Config/            RunnerConfig asset
  Scripts/
    Gameplay/Logic/   (WildRun.Logic)  Engine-independent rules: motor, obstacle generator + validator,
                                       difficulty, track planner, coin planner, score, state machine,
                                       swipe detection, collision geometry
    Core/                              GameBootstrap, GameManager, RunnerConfig, pooling, mesh/material helpers
    Player/                            TigerController, input reader, RunnerVisual + procedural tiger
    Camera/                            FollowCamera
    Environment/                       TrackManager, segment builder, lighting/fog
    Gameplay/                          Obstacle factory/spawner/view, collectibles
    UI/                                Runtime-built uGUI screens, safe-area fitter
    Audio/                             AudioService (synthesised SFX + ambience)
    SaveSystem/                        BestScoreStore (Milestone 1 only; versioned save comes in Phase 7)
    Editor/           (WildRun.Editor) Project setup / scene tools
  Tests/EditMode/                      NUnit tests of the logic assembly (also run with dotnet)
  Tests/PlayMode/                      Full-game tests driven frame by frame
Tools/
  LogicTests/                          .NET test project for running the logic tests without Unity
  unity_meta.py                        Generates missing .meta files when editing outside Unity
docs/IMPLEMENTATION_PLAN.md            Milestone plan
```

**Architecture notes**

* Gameplay rules are in `WildRun.Logic` (`noEngineReferences`), so they are unit-testable and deterministic.
  The Unity layer only renders, pools, reads input and queries physics.
* `GameManager` drives every system in a fixed order each frame. `ManualStepping` + `Step(dt)` let tests run the
  real game deterministically.
* Collisions use a swept `Physics.OverlapBoxNonAlloc` per frame against trigger colliders (no rigidbodies), which
  is frame-accurate and cannot tunnel at high speed. Hitbox sizes come from `ObstacleGeometry`, which the
  fairness simulation also uses.
* Pools are used for segments, obstacles and coins. Each track segment, obstacle and coin is merged into one mesh per
  material. No per-frame allocations happen in the run loop (HUD strings update only when values change).
* `RunnerVisual` is the seam for Milestone 5: a rigged, Animator-driven tiger can replace
  `ProceduralTigerVisual` without touching gameplay code.

## Tests

**In Unity:** Window → General → **Test Runner** → run **EditMode** (logic) and **PlayMode** (full game).

**Without Unity** (logic + EditMode tests only):

```bash
dotnet test Tools/LogicTests
```

| Area | Tests |
|---|---|
| Lane movement, jump, slide, buffering, dive | `RunnerMotorTests`, PlayMode `SwitchesLanes`, `JumpsAndLands`, `SlideLowersHitboxThenRecovers` |
| Obstacle collision | PlayMode: rock / vines / every jump obstacle with and without the right action, side bump + second bump |
| Coin collection & score | `CollectibleAndScoreTests`, PlayMode `CollectsCoinsAndGems` |
| Track generation | `TrackGenerationTests` (25 000 rows, never impossible), PlayMode track continuity + recycling |
| Fairness | `FairnessSimulationTests`: autopilot survives 9 km on 12 seeds at full speed; a passive runner crashes |
| Difficulty | `FlowAndDifficultyTests`, PlayMode `SpeedIncreasesOverTime` |
| States, pause, restart | State-machine tests, PlayMode pause/resume, restart, main menu |

## Licence / originality

All code, procedural art and synthesised audio are original to this project. Inspired by the endless runner
genre only. No third-party branding, characters, environments, UI or assets are used.
