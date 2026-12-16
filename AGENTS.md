# Repository Guidelines

## Project Structure & Module Organization

IdleRobots is an idle game built with Unity `7000.0.0a20` and URP. Keep **game code and assets under `Assets/Project/`**. Game paths below are relative to it.

- Keep characters and [damage calculations](Assets/Project/Docs/Gameplay/Damage.md) in `Scripts/Gameplay/` (`Idle.Gameplay`). See [abilities](Assets/Project/Docs/Gameplay/Abilities.md) and [attributes](Assets/Project/Docs/Gameplay/Attributes.md).
- Store ScriptableObjects in `Data/`. Use `Data/BodyParts/Klepa/` for part settings. Under `Data/Gameplay/`, use `Abilities/GA_*`, `Effects/GE_*` and `Executions/EC_*`.
- Organize art by type in `Models/`, `Materials/`, `Textures/`, `Animations/`, and `Prefabs/`. Use a subfolder per robot.
- Start the game in `Scenes/GameplayScene.unity`. Open `Scenes/TechDemo/KlepaDemo.unity` separately to test Klepa. Keep demo code in `Scripts/TechDemo/Klepa/` and its commands out of Tools.

Store reusable plugins, tests and settings in `Assets/Plugins/<PluginName>/`. Keep the [Gameplay Ability System](Assets/Plugins/GameplayAbilitySystem/README.md) plugin's `Runtime/` and `Editor/` assemblies independent of `Idle.Gameplay`.

Preserve the GUID of `Assets/Plugins/FolderColors/Data/FolderColors.asset`. Select folders and choose **Assets → Set Color**.

Keep Unity profiles in `Assets/Settings/`, embedded packages in `Packages/`, and tag definitions in `ProjectSettings/GameplayTags/`.

## Build, Test, and Development Commands

Run Unity CLI commands from the repository root.

- `unity open .` opens the project. Press Play in `KlepaDemo.unity` to run the demo.
- `unity test . --mode EditMode --output Logs/edit.xml` runs the Folder Colors editor tests.
- `unity build . --profile Windows --output Builds/Windows/IdleRobots.exe` builds the Windows player.

Close the Editor before batch tests or builds. For interactive tests, use **Window → General → Test Runner**.

## Coding Style & Naming Conventions

Use four spaces and braces on separate lines in C#. Use PascalCase for types and methods, camelCase for private fields, and `[SerializeField]` for Inspector references. Match MonoBehaviour filenames to class names. Keep editor scripts in `Editor/`. No repository-wide formatter is configured.

Move assets through Unity to preserve GUIDs.

## Testing Guidelines

Folder Colors uses NUnit with Unity Test Framework. No coverage threshold is configured.

- Open **Tools → Gameplay Tags** and check the Inspector picker. Keep test tags out of the shared registry.
- Verify the mixed damage example in [Damage.md](Assets/Project/Docs/Gameplay/Damage.md). The four listed effects should leave 268 of 500 life.
- For robot changes, switch all six slots during animation and check the Console.

## Commit & Pull Request Guidelines

Use short imperative subjects such as `Fix cold damage stacking`. Include matching `.meta` files and exclude generated directories such as `Library/`, `Temp/`, and `Logs/`.

Describe the change, link relevant issues, and report test results. Include a screenshot or clip for visible changes.
