# Bipolar Scene Management — Agent Instructions

## When to Use

- Loading or switching groups of additive scenes using `SceneContext` assets.
- Waiting for scene initialization (`SceneInitializer`) and tracking combined loading progress.
- Customizing scene transition order via a `LoadingStrategy` asset.
- Driving loading screens or progress bars through `SceneLoading` events.

## When NOT to Use

- Low-level editor-only scene manipulation outside Play Mode — use `EditorSceneManager`.
- Loading individual temporary scenes outside the context lifecycle without Boot/context tracking — use `SceneManager` directly only when intentionally bypassing contexts.
- Adding a runtime runner component to scenes manually — `SceneLoading` creates its hidden `Runner` automatically in `BeforeSceneLoad`.

## What to Avoid

- Do not call `SceneManager.LoadScene` / `UnloadSceneAsync` directly to switch game contexts; go through `SceneLoading.Load(...)` or `context.Load(...)`.
- Do not hardcode scene build indices or paths in gameplay scripts; reference `SceneContext` assets instead.
- Do not add the Boot scene (build index `0`) to any `SceneContext`.
- Do not create circular references in `SceneContext.Includes`.
- Do not create multiple `LoadingSettings` assets; edit the single asset via **Project Settings → Bipolar → Scene Management**.
- Do not assume `LoadingOperation.IsDone == true` means the context loaded successfully — check `LoadingOperation.Result` (`Loaded` vs `AlreadyLoaded`, `Busy`, `InvalidContext`).
- Do not cache or reuse a `LoadingRequest` outside `LoadingStrategy.Execute`.
- Do not attempt to unload persistent scenes from a custom `LoadingStrategy`; persistence is controlled by `LoadingSettings` (`KeepBootLoaded` and `GlobalScenesContext`), not strategies.
