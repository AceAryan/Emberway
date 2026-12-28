# Releasing Emberway

Two Windows builds ship together:

| Build | Folder / zip | What's different |
|---|---|---|
| **Release** | `Builds/Emberway-<v>/`, `Emberway-<v>-windows.zip` | The game. Dev mode is hidden (F10 on the pause menu turns it on). |
| **Dev** | `Builds/Emberway-<v>-dev/`, `Emberway-<v>-dev-windows.zip` | `BuildOptions.Development` + `ConnectWithProfiler`. `DevMode.Enabled` is on (Dev: Cutscenes, Dev: Teleport), the development console shows errors, the profiler can attach. |

Both builds rebuild every room from its layout first, put Title first in the scene list and leave out `SampleScene` (`Editor/ReleaseBuildTool.cs`). `Builds/` is git-ignored.

## From the Editor
**Emberway → Build Release (Windows)** or **Emberway → Build Release (Dev)**. The version is `Project Settings → Player → Version`.

## Script (both builds, zips, GitHub release)
Close the Unity Editor (batch mode can't open a project that's already open). Unity Hub must be running and signed in. Then, from the repo root in PowerShell:

```powershell
./Tools/Release/release.ps1 -Version 1.1.0                    # build both + zip into Builds/
./Tools/Release/release.ps1 -Version 1.1.0 -SkipBuild -Publish # after testing the zips: create GitHub release v1.1.0
./Tools/Release/release.ps1 -Version 1.1.0 -Publish -Prerelease  # build + publish as a pre-release
```

- `-version` is passed to `ReleaseBuildTool.BuildFromCommandLine` / `BuildDevFromCommandLine`, which set `PlayerSettings.bundleVersion`.
- Logs: `Builds/build-release.log`, `Builds/build-dev.log`.
- Zips leave out the `*_BurstDebugInformation_DoNotShip` folder.
- `-Publish` refuses to run while local commits are unpushed. It then runs `gh release create v<v> --target main` with both zips and generated notes (`Builds/release-notes.md`). GitHub creates the `v<v>` tag on `main`.

## GitHub Releases
A **Release** is a page on GitHub (repo → *Releases*) tied to a git tag, with downloadable files attached. Players download the zip there; the repository itself never contains builds (they are large binaries and `Builds/` is ignored).

By hand instead of `-Publish`: repo → *Releases* → *Draft a new release* → choose tag `v1.1.0` (create on `main`) → title → drag both zips in → *Publish release*. Tick *Set as a pre-release* for test builds.

Versioning: `MAJOR.MINOR.PATCH`. Bump PATCH for fixes, MINOR for new content, MAJOR for save-breaking changes.

## Building on GitHub instead (optional, not set up)
GitHub Actions can build Unity projects with [GameCI](https://game.ci) (`game-ci/unity-builder`). It needs your Unity licence stored as repository secrets (`UNITY_LICENSE` or `UNITY_EMAIL`/`UNITY_PASSWORD`/`UNITY_SERIAL`). It runs on GitHub's Linux runners in Docker, and a full build takes 20–40 min of Actions minutes. For a solo project, building locally with the script is simpler; CI is worth it once several people push.
