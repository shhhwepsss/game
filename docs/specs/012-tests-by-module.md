# Local tests by module

Label Unity tests by module. A test may have several labels when it verifies an interaction between modules. Map changed repository paths to the relevant labels and run their union using Unity's category filter. Start EditMode or PlayMode only when the selected modules have tests in that mode.

The local command automatically uses staged, unstaged and untracked changes against HEAD. It can compare against another Git revision. A preview prints the selected modules without launching Unity.

Changes to documentation alone select no tests. An unmapped project file produces an error that names the file. If the selection covers every module, the preview marks it for CI and the local command exits before launching Unity. Full-suite execution belongs in CI.

The [portable PR checks update](013-dotnet-pr-tests.md) defines how GitHub Actions uses this selection. The local Unity command remains available.
