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

- `-emberwayVersion` is passed to `ReleaseBuildTool.BuildFromCommandLine` / `BuildDevFromCommandLine`, which set `PlayerSettings.bundleVersion`.
- Logs: `Builds/build-release.log`, `Builds/build-dev.log`.
- Zips leave out the `*_BurstDebugInformation_DoNotShip` folder.
- `-Publish` refuses to run while local commits are unpushed. It then runs `gh release create v<v> --target main` with both zips and generated notes (`Builds/release-notes.md`). GitHub creates the `v<v>` tag on `main`.

## GitHub Releases
A **Release** is a page on GitHub (repo → *Releases*) tied to a git tag, with downloadable files attached. Players download the zip there; the repository itself never contains builds (they are large binaries and `Builds/` is ignored).

By hand instead of `-Publish`: repo → *Releases* → *Draft a new release* → choose tag `v1.1.0` (create on `main`) → title → drag both zips in → *Publish release*. Tick *Set as a pre-release* for test builds.

Versioning: `MAJOR.MINOR.PATCH`. Bump PATCH for fixes, MINOR for new content, MAJOR for save-breaking changes.

## Building on GitHub (GameCI)
`.github/workflows/build.yml` builds both flavours on GitHub's Linux runners with [GameCI](https://game.ci) (`game-ci/unity-builder@v4`, methods `ReleaseBuildTool.CiBuild` / `CiBuildDev`, Windows Mono target). **It never runs on ordinary pushes**, only when asked:

| Trigger | What happens |
|---|---|
| Actions tab → *Build Emberway* → *Run workflow* (or `gh workflow run build.yml -f version=1.0.1`) | Builds both; the zips are attached to the run as *Artifacts* (kept 14 days). Tick **publish** (`-f publish=true`) to also make release `v<version>`. |
| Pushing a tag: `git tag v1.0.1 && git push origin v1.0.1` | Builds both and publishes release `v1.0.1`. |

A new run on the same ref cancels the one in progress. The `Library` folder is cached between runs. A cold build takes roughly 20–40 min; the repo is public, so standard runners cost nothing.

### One-time setup: Unity licence secrets
GameCI needs a Unity Personal licence. Store three repository secrets (Settings → Secrets and variables → Actions, or `gh secret set NAME`). GitHub encrypts them; they are never shown in logs.

| Secret | Value |
|---|---|
| `UNITY_EMAIL` | Unity account email |
| `UNITY_PASSWORD` | Unity account password |
| `UNITY_LICENSE` | Full contents of the `Unity_lic.ulf` licence file |

Getting `Unity_lic.ulf`: in Unity Hub, *Preferences → Licenses → Add → Get a free personal license*. The file appears at `C:\ProgramData\Unity\Unity_lic.ulf`. Then run `gh secret set UNITY_LICENSE < C:\ProgramData\Unity\Unity_lic.ulf`. Newer Hubs may only keep an entitlement licence (`%LOCALAPPDATA%\Unity\licenses`) and write no `.ulf`; in that case follow GameCI's current activation guide (game.ci/docs/github/activation). A Personal licence can expire; if builds start failing at activation, refresh the file and the secret.
