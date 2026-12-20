# Storm Ring Windows releases

One itch.io project, two upload channels. Build on a Windows PC; itch.io
distributes approved builds. Unity and GitHub access are not required to play.

| GitHub | itch.io | Purpose |
| --- | --- | --- |
| feature/* | None | Test changes locally before merging. |
| dev | windows-dev | Share playtests and collect feedback. |
| stable | windows-stable | Publish the exact build approved in dev. |

## One-time setup

1. On the build PC install [Unity Personal](https://unity.com/products/unity-personal)
   if eligible, the Editor version in ProjectSettings/ProjectVersion.txt
   (currently 6000.0.82f1) with Windows Build Support, Git LFS, [PowerShell
   7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows),
   and [Butler](https://itch.io/docs/butler/installing.html). If the Unity project's
   Windows backend is changed to IL2CPP, install its Windows build prerequisites too.
2. In your itch.io dashboard create **one** downloadable project called
   **Storm Ring**. Set it to free and **Restricted**. Use
   [individual download keys](https://itch.io/docs/creators/download-keys)
   for friends rather than a public link. A key grants access to the project,
   not to a particular Windows channel.
3. In PowerShell, check that **butler -V** works. Run **butler login** and
   authorize it in your browser. The upload target is the itch account and
   project slug from the game's URL, written as **account/project**. No keys
   or tokens go in Git or chat.

## Build and send a dev playtest

Close this project in Unity before running the build command. Run from the
root of a normal Git checkout:

~~~powershell
git fetch origin
git switch dev
git pull --ff-only
git lfs pull
./scripts/release-windows.ps1 -Action Build -Version 0.1.0-dev.1
~~~

Extract **Builds/windows/0.1.0-dev.1/StormRing-0.1.0-dev.1-windows.zip** to a
separate test folder, run **StormRing.exe**, and start a round. Don't ship a
failed build. Keep the ZIP, build.json, and the dev upload receipt together on
your PC. The script keeps release output out of source control.

When your test passes, substitute your itch project slug and upload:

~~~powershell
./scripts/release-windows.ps1 -Action PublishDev -Version 0.1.0-dev.1 -ItchProject YOUR-ACCOUNT/storm-ring -Approved
~~~

Use **-WhatIf** to preview a publish command without uploading. Check that the
dashboard lists **windows-dev** after the upload processes. If automatic
publishing is enabled below, don't manually publish over the same dev channel
while a CI upload is in progress.

## Automatically publish dev builds after a PR merge

The [Publish Windows dev workflow](../.github/workflows/publish-windows-dev.yml)
uses your Windows PC as a GitHub Actions runner. It doesn't use paid build
minutes or GitHub artifact storage. The PC must be on and its runner online.
The Windows build runs again after merge; the merge is the approval to send
that build to the **dev** playtest channel, not to **stable**.

1. Make the GitHub repository **private before registering the runner**.
   Only give repository access to people you trust to run code on the build
   PC. Friends who only play the game need itch.io access, not GitHub access.
   Do not register this runner against a public repository.
2. In [Settings → Actions → Runners](https://github.com/shhhwepsss/game/settings/actions/runners),
   add a single Windows x64 self-hosted runner and give it the custom label
   **storm-ring-unity**. Run it as a non-admin Windows user that has activated
   the pinned Unity editor through Unity Hub. Make sure that user can run
   PowerShell 7, Git LFS, and Butler from PATH; restart the runner if PATH changes.
3. In [Actions secrets and variables](https://github.com/shhhwepsss/game/settings/secrets/actions),
   add the [itch.io API key](https://itch.io/docs/butler/login.html) as the
   repository secret **BUTLER_API_KEY**. Add the repository **variable**
   **ITCH_DEV_AUTO_PUBLISH** with the value **true** to turn publishing on.
   Remove the variable or set it to **false** to stop new publishing jobs.
4. Test feature changes locally and merge the PR into **dev**. Check
   **Actions → Publish Windows dev to itch.io**. The workflow verifies the pushed
   commit matches a merged PR targeting dev. Direct pushes and a build whose
   commit is no longer the tip of dev before upload are skipped. A failed
   build is not uploaded; rerun the job while that commit is still at the tip,
   or merge a fix. Until the first successful upload, the launcher has no
   compatible files to show.

Each upload has a version such as **0.1.0-dev.42.1** (workflow run and attempt).
The Windows runner keeps the exact ZIP, manifest, and dev upload receipt in
**%LOCALAPPDATA%/StormRing/DevReleases/<version>** for its Windows user. To
promote one of those builds, copy that version folder into **Builds/windows/**
in your stable checkout and follow the stable steps below. Keep the approved
ZIP; periodically remove local builds you no longer need. CI never uploads to
**windows-stable**.

## Install from the itch desktop app

1. Open the private download-key link in a browser while signed into your
   itch.io account, and claim it to that account.
2. Install the [itch desktop app](https://itch.io/app) and sign into that same
   account. From **Library**, open **Storm Ring**, then **Install**.
3. Pick the **Windows dev** upload if you're playtesting, or **Windows stable**
   if you want the approved release. Then select **Launch**. When both uploads
   exist, the [app can ask you which one to use again](https://itch.io/docs/itch/integrating/updates.html)
   on update. A ZIP downloaded in the browser isn't tracked by the app.
4. Send feedback in your usual game chat, including the version, what you
   expected, and what happened. Testers don't need a GitHub account or Unity.

## Promote the tested archive to stable

After local and friend playtests, advance **stable** to the approved dev
commit. For the first stable release, create **stable** at that exact commit.
Later, use a fast-forward or merge that preserves the approved commit and
results in the same source tree. Tag the release. Do not rebuild it.

On a clean **stable** checkout in the same working folder, reuse the version
of the exact archive already uploaded to dev:

~~~powershell
./scripts/release-windows.ps1 -Action PublishStable -Version 0.1.0-dev.1 -ItchProject YOUR-ACCOUNT/storm-ring -Approved
~~~

The script verifies the archive checksum, dev upload record, project, commit
ancestry, and source tree before allowing stable promotion. Retain the last
working archive on your PC. Use a new version for each new build.

Keep project pricing, updates, and invites on the same itch.io page. Don't put
store credentials or friend download keys in the repository.
