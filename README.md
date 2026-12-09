# MedievalDefense

A portrait, offline medieval fantasy tower defense project for Android / Google Play. This repository currently contains the **M0 project foundation**; gameplay is planned for later milestones.

## Stack

- Unity **6000.3.8f1 LTS**, C#
- Universal Render Pipeline with the **2D Renderer**
- Unity Input System, uGUI, Unity Test Framework
- Portrait reference resolution: **1080 × 1920**

## Project layout

`Assets/_Project` contains Scenes, Prefabs, Data, Art, Audio, Materials, UI, Editor, Tests, and Scripts. The script assemblies are `Domain` (pure rules), `Application` (use cases), `Infrastructure` (adapters), and `Presentation` (Unity scene and UI). Dependency direction is Domain → Application → Infrastructure / Presentation. Empty assemblies reserve these boundaries without adding speculative services. EditMode and PlayMode tests have separate assemblies.

The initial scene is `Assets/_Project/Scenes/M0_Foundation.unity`. It contains a geometric battlefield, 2D global light, safe area HUD, and an Input System EventSystem. The generated square texture is a placeholder. No towers, enemies, route behavior, combat, waves, economy, or persistence are implemented.

## Development and tests

Open the project in Unity 6000.3.8f1 and select the **1080 × 1920 portrait** Game View size. Open `M0_Foundation` and press Play. Use **Window → General → Test Runner** to run both EditMode and PlayMode suites. For command line validation, run the Editor with `-batchmode -projectPath <project> -runTests -testPlatform editmode` or `playmode`, and a `-testResults` XML path. Artwork, animation, and audio polish are deferred until after mechanics are established.
