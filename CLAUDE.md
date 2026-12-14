# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project state

MyMergeDrop is a Unity merge-puzzle game at its very start: the repo is the stock **Unity 6 (6000.7.0f1) URP 2D template** with no game code yet. `Assets/Scenes/SampleScene.unity` (Main Camera + Global Light 2D) is the only scene in the build. `Assets/TutorialInfo/` and `Assets/Readme.asset` are template leftovers and can be deleted.

The owner communicates in Korean. Work is planned as GitHub milestones on `baek08102/MyMergeDrop`:
- **M0 출발선**: set up the work environment
- **M1 원샷 코어**: merge-puzzle core built from a single prompt
- **M2 내 게임으로**: plan a theme and variant, restructure the code, then implement the variant
- **M3 완성도**: make it look finished (art, sound, screen flow)
- **M4 손맛·튜닝 + 빌드**: game feel and tuning, then build and ship

## Tooling and commands

No Unity Editor is installed in the cloud container, so code cannot be compiled, run or tested here. Write the C# carefully and say plainly that it has not been compiled. The owner runs it in the Editor.

On a machine that has the Editor, tests can be run headless through the Unity Test Framework (`com.unity.test-framework`):

```bash
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults results.xml
```

Use `-testPlatform PlayMode` for play-mode tests and `-testFilter <FullTestName>` to run a single test. There is no linter or CI.

## Conventions that matter in this project

- **Input**: `activeInputHandler: 1`, so only the new Input System is enabled. `UnityEngine.Input` (the legacy API) throws at runtime. Use `UnityEngine.InputSystem` (for example `Mouse.current`, `Touchscreen.current`) or the actions in `Assets/Settings/InputSystem_Actions.inputactions`, which has `Player` and `UI` maps with `Point`, `Click` and `Touch` actions.
- **Rendering and physics**: URP with the 2D Renderer (`Assets/Settings/Renderer2D.asset`), so lights must be `Light2D`. The 2D physics package (`com.unity.2d.physics`) is installed for drop-and-merge style physics.
- **.meta files**: Unity tracks assets by the GUIDs in `.meta` files. Commit every new asset together with its `.meta` file, and move or rename the two together. If you write a `.meta` file by hand, give it a fresh unique 32-hex-character GUID.
- **Scenes and prefabs** are YAML (`unity-yaml`, merged with `unityyamlmerge`). Avoid hand-editing them. Prefer building objects from code or editor scripts, or describe the Editor steps for the owner.
- **Git LFS**: `.gitattributes` routes binary art and audio (png, psd, wav, ogg, mp3, ttf and so on) through LFS. Keep it that way when adding assets.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj` and `*.sln` are generated and gitignored.
