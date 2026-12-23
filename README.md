# Bipolar Scene Management

[![Unity 2020.3+](https://img.shields.io/badge/unity-2020.3%2B-blue.svg)](https://unity3d.com/get-unity/download)
[![License: MIT](https://img.shields.io/badge/License-MIT-brightgreen.svg)](https://opensource.org/license/mit)

Scene management system for Unity based on `SceneContext` assets, a persistent Boot scene, customizable loading strategies, async `LoadingOperation` handles, and scene initializers.

## Requirements

- Unity `2020.3+`
- Optional: `com.dbrizov.naughtyattributes` (automatically detected via `NAUGHTY_ATTRIBUTES` version define)

## Installation

Add the package to your project (for example under `Assets/Bipolar/Scenes-Loading` or via UPM using `package.json`).

1. Make sure your **Boot** scene is placed at **Build Index 0** in Build Settings.
2. Open **Project Settings → Bipolar → Scene Management** to create/configure the single `LoadingSettings` asset (saved to `Assets/Resources/LoadingSettings.asset`).
3. Create `SceneContext` assets via **Create → Bipolar → Scene Management → Scene Context** and assign scenes from Build Settings (index `> 0`).
4. Select your initial context and toggle **Is Starting Context** (or assign it in `LoadingSettings`).

## Quick Start

```csharp
using Bipolar.SceneManagement;
using UnityEngine;

public class LevelTrigger : MonoBehaviour
{
    [SerializeField]
    private SceneContext targetContext;

    public async void LoadLevel()
    {
        var result = await SceneLoading.Load(targetContext);
        if (result == LoadingResult.Loaded)
            Debug.Log("Context loaded.");
    }
}
```

The same call also works as a coroutine (`yield return targetContext.Load();`) or with `operation.OnCompleted += ...`.

### Playing from a scene in the editor

When you press Play in a scene other than Boot (build index `0`), the module loads Boot and then the context containing the active scene. No helper component is needed on the scene.

- The scene-to-context mapping is derived from `SceneContext` assets.
- If no context contains the scene, the scene is played alongside Boot as-is.
- If several contexts contain the scene, your personal choice is used; otherwise the first one by asset path. The console logs which context was loaded.
- To change your personal choice, open the `SceneContext` Inspector menu (`⋮` or right-click header) and select **Use when playing from its scenes**. Choices are stored in `UserSettings/` (per user, not committed).

## Main Components / API

| Type / Member | Description |
|---------------|-------------|
| `SceneLoading` | Static facade for loading contexts, querying state (`IsLoading`, `Progress`, `CurrentContext`, `IsBootSceneLoaded()`), and subscribing to `OnLoadingStarted`, `OnLoadingEnded`, `OnLoadingProgressChanged`. |
| `LoadingOperation` | Handle returned by `SceneLoading.Load(...)`. Supports `yield return` (`CustomYieldInstruction`), `await` (`GetAwaiter()`), `IsDone`, `Progress`, `Result` (`LoadingResult`), and `OnCompleted`. |
| `LoadingResult` | Outcome enum: `Pending`, `Loaded`, `AlreadyLoaded`, `Busy`, `InvalidContext`. |
| `SceneContext` | `ScriptableObject` listing scenes loaded together, plus optional `Includes` (other `SceneContext` assets flattened at runtime with deduplication and cycle detection). The first own scene (or first included if none) becomes the active scene. Includes `context.Load(...)` extension method. |
| `LoadingSettings` | Singleton settings asset edited via **Project Settings → Bipolar → Scene Management** (`KeepBootLoaded`, `GlobalScenesContext`, `StartingScenesContext`, `LoadingStrategy`). |
| `LoadingStrategy` | Abstract `ScriptableObject` defining transition order via `Execute(LoadingRequest)`. |
| `DefaultLoadingStrategy` | Default strategy: load new scenes → set active scene → unload old scenes → `UnloadUnusedAssets` → wait for initializers. Uses configurable phase weights. |
| `UnloadFirstLoadingStrategy` | Unloads old scenes and unused assets before loading new ones (falls back to loading the first new scene first if unloading would remove the last loaded scene). |
| `SequentialLoadingStrategy` | Loads new scenes one by one, sets active scene, then unloads old scenes one by one before `UnloadUnusedAssets` and initializers. |
| `LoadingRequest` | Passed to `LoadingStrategy.Execute`. Exposes read-only scene lists, `IsPersistent(Scene)`, and coroutine helpers (`LoadScene`, `LoadScenes`, `UnloadScene`, `UnloadScenes`, `LoadAndUnloadScenes`, `UnloadUnusedAssets`, `WaitForInitializers`, `SetActiveScene`, `ReportProgress`). |
| `SceneInitializer` | Abstract `MonoBehaviour` that automatically registers itself with `SceneLoading` in `Awake` to report initialization progress. |
| `DelaySceneInitializer` | Example `SceneInitializer` that waits for a configurable duration. |
| `LoadingScreen` | UI component that activates/deactivates its `GameObject` based on `SceneLoading.IsLoading` and loading events. |
| `LoadingProgressBar` / `Image` / `Slider` | UI progress bar base and implementations driven by `SceneLoading.Progress` and `OnLoadingProgressChanged` using unscaled time. |

## Notes

- Keep the Boot scene (build index `0`) lightweight. Never add it to a `SceneContext`.
- `LoadingSettings` enforces a single asset per project; duplicating it logs an error in the Console.
- `SceneLoading.Load(...)` never returns `null` — inspect `LoadingOperation.Result` to distinguish `Loaded`, `AlreadyLoaded`, `Busy`, and `InvalidContext`.
- `LoadingStrategy` cannot unload persistent scenes (`IsPersistent(scene)` is controlled by `LoadingSettings.KeepBootLoaded` and `LoadingSettings.GlobalScenesContext`).
- Folder structure uses flat `Scripts/Runtime/` (single runtime assembly) and `Scripts/Editor/` (editor assembly).

## Problems solved by the system

Bipolar Scene Management addresses a few problems with Unity scenes loading.

### Game lag while loading first scene after splash screen

This problem is quite common and has been seen in many games. By default the first scene starts loading asynchronously while the splash screen is visible. However, often the scene is so big that the loading duration exceeds splash screen duration. This can happen when objects in the scene reference many big assets such as textures or meshes. Loading them from disk to RAM might take a while.

That's where this module becomes handy. In Bipolar Scene Management the first scene (with build index `0`) is the **Boot** scene. By default (`KeepBootLoaded`), it stays loaded while switching contexts. This discourages putting big assets in it and keeps initial loading fast.

### Error-prone managing of scene paths and build indices

While writing scene changing scripts, developers often encounter problems with scene build indices and paths. If loading scenes by path, paths need to be cached somewhere as readonly strings and updated whenever a scene is moved. If scenes are loaded by index, these indices change when scenes are reordered in Build Settings.

To solve these problems, `SceneContext` assets were introduced. A `SceneContext` removes the responsibility of tracking scene paths and build indices from developers and ensures these values stay valid. Instead of loading scenes by path or build index, developers load a `SceneContext` and all referenced scenes are handled properly even if paths or build indices change.

## Additional helpful features

1. Optional always-loaded **Boot** scene (`KeepBootLoaded`) which can hold persistent player data.
2. Tracking of scene loading progress (both reading from disk and scene initialization).
3. Optional loading screen and progress bar components driven by `SceneLoading` events.
