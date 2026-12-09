# sprite-cranberry-original-ios

iPhone port of *Thirstiest Time of the Year* (the original "Wanna sprite cranberry?" game, 2018, Unity) by ElThundercloud. All rights in the game belong to its creator, who agreed to this port.

Route (apk-to-ipa skill, steps P8, C3 and U7): download the free Windows build from itch.io on a runner, recover the Unity project with AssetRipper, add touch controls, build with Unity and Xcode on GitHub Actions.

- `recover`: itch.io download -> recovered project on branch `project-orig`, reports and scripts on `r-recover`.
- `unity-build`: project branch -> compile check, or an unsigned IPA plus an iPhone Simulator run (mode `both`).
- `sim-only`: re-run the Simulator play test on an earlier build.
