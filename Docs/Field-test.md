# Field test

**Try the difference in one minute.** Open the station and choose the camera locker. Run the six-second excerpt, then switch from 1946 to 1976 while it plays. The shutter and colour change. The camera also moves down to the launch and drifts past the ferry. Then open the full assignment, frame the dark shell at the west mole and mark it as it clears the water. Your marked frames arrive on the contact sheet when the roll finishes.

**Try the reporting decision.** For the harbor desk commission, look for the flag from 14 to 29 seconds. Mark it while the ferry is legible. Find the ferry again in the second half. In the deterministic branch comparison, the two vessel positions at 47 seconds differed by 48.4 metres. Rewinding the branch restored the original position.

**Try a recovered negative.** Entering a print opens fourteen seconds of the 1946 incident. Matching a print puts the later camera on the same shoreline. The renderer transforms view rays using both lenses and orientations. All three test compositions registered above 99.9 percent. Drag and zoom also passed an independent browser-input test. The 1976 launch moved 65.5 metres between the two positions checked in the native test.

**Inspect what you saw.** The in-game study can orbit the samples from one mark or combine the whole assignment. The sample 1986 export contained 3,060 measured vertices. Blender imported the colour, source-frame number and exposure-time attributes. The evidence download includes a ready-to-orbit Blender version. The animated PNG exporter produced 40 true-colour frames in four seconds from the 1986 tape. The two film cameras export 36 frames in the same four seconds.

## Reproduce the checks

Open a built Apple Silicon player with `-shiosaki-capture /absolute/output/path` to record a station take, its contact sheet, a depth study and a moving print. Add `-shiosaki-silver` or `-shiosaki-super8` to change cameras. Add `-shiosaki-cases` to exercise the historical alignments, ferry branches, turret blackout, moving launch and all three editor commissions. Each commission has a tested three-picture route.

The web-input harness in `Shiosaki/Tools/playtest-web.mjs` drives Chrome through ordinary keys, mouse or touch. The archive check aligns an exposure, files it, orbits the 3D study and downloads the JPEG, animated PNG and PLY. The touch check runs an entire assignment, pinches, drags, pauses, replays and reloads its local saved tape. Set `CHROME_PATH` on hosts with a different browser location.

The iOS test harness uses XcodeGen to create an XCTest project from `Shiosaki/Tools/iOSPlaytest/project.yml`. Install the game on an ARM64 iPhone simulator first. The native device export compiles in Xcode with signing disabled. Physical touch response, sustained GPU performance, thermal behavior and distribution signing still require a run on hardware.

## Growing this into a larger iOS game

1. Profile a full shift on the oldest phone you intend to support. Measure frame delivery during the crane collapse, memory while developing a loop, temperature and battery drain. Tune render scale, reflection rate and the survey point budget against those measurements.
2. Build the next incident around a different reporting decision. A night assignment where a light in an apartment window matters more than the animal would exercise exposure, weather and civilian behavior without repeating the harbor sequence.
3. Add a compact scene-authoring layer for editors to place witnesses, record time windows and connect observations to alternate outcomes. Keep camera tracks, incident seeds and asset versions together so old stories replay correctly as the game expands.
4. Stage an on-location visual experiment with permission at a harbor. Capture a moving camera path and a static pier with photogrammetry or phone LiDAR. Bake mobile meshes and materials, then compare their silhouette and cost with the current miniature from the actual gameplay distances.
5. Use TestFlight to observe first-time players. Watch whether they understand why a well-composed shot scored and whether they choose the flag over the larger creature on a second run. The assignment book and the contact sheet provide both entry points.
