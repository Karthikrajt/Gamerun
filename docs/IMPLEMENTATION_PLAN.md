# Implementation plan

## Starting point (inspected 2026-12-03)

* `karthikrajt/gamerun`: empty repository. The Unity project was created here.
* `karthikrajt/animal-race-`: a separate, finished **Godot 4.3** 2D children's game ("Elephant Jungle Run").
  Different engine and design; nothing reusable for a Unity 3D runner, so it was left untouched.
* No existing Unity project, packages, URP configuration or 3D assets. All Milestone 1 art and audio is
  therefore procedural placeholder content, swappable through `RunnerVisual` and the factories.
* Tooling in the development container: no Unity Editor or licence. C# was validated with .NET 8 against
  UnityEngine/UnityEditor reference assemblies, and the logic tests were run with `dotnet test`.

## Target configuration

Unity 6 LTS (6000.0.x) · URP 17 · Input System 1.11 (legacy input also supported) · uGUI 2.0 · Test Framework
· Android IL2CPP ARM64, min API 26, landscape · 60 FPS target.

## Milestones

| # | Milestone | Status |
|---|---|---|
| 1 | Playable tiger runner: lanes, jump, slide, follow camera, jungle track, obstacles, coins, score, distance, game over, restart | **Done – awaiting validation in the Unity Editor** |
| 2 | Jungle track generation and obstacle spawning: more segment configurations, curves/turns, art pass on obstacles | Partly in place: generator, validator, 7 obstacle types, 4 segment configurations |
| 3 | Coin collection and scoring: multipliers, coin value upgrades, VFX | Basic collection, animation, sound and score in place |
| 4 | Game states, HUD, game over, restart: polish, transitions, settings hook | Core flow in place |
| 5 | Realistic tiger model and animations (Animator implementation of `RunnerVisual`), modelled obstacle prefabs | Not started |
| 6 | Animal abilities (ScriptableObject `AnimalDefinition`) and power-ups (magnet, shield, speed, double coins, flight, slow motion) | Not started |
| 7 | Missions (data-driven, daily reset) and progression; versioned save with migration (migrates `BestScoreStore` keys) | Not started |
| 8 | Other animals (lion, cheetah, elephant, wolf, deer) and worlds (Safari, Frozen, Cave, Island) | Not started |
| 9 | Commercial features (rewarded ads, IAP with server validation, leaderboards, analytics, cloud save, events, daily rewards), all optional and offline-safe | Not started |
| 10 | Optimisation and Android release: Low/Medium/High URP profiles, LOD, texture budgets, profiling on devices, floating origin for very long runs | Not started |

## Known limitations of Milestone 1

* Placeholder visuals (primitives) and synthesised audio.
* One URP asset; quality tiers come in Milestone 10.
* Straight track only (no turns yet).
* World positions grow with distance. Precision is fine for well over 50 km, but a floating-origin shift is planned
  for Milestone 10.
* The Bootstrap, MainMenu and AnimalSelection scenes from the target folder layout will be added when those
  flows exist (Milestones 6–8). Milestone 1 runs entirely in JungleRunner.
