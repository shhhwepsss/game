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
dashboard lists **windows-dev** after the upload processes. A build command or
Git merge alone does not publish to itch.io.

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
