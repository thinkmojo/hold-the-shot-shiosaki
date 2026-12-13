# Hold the Shot

A 30-second playable camera test set in the fictional Japanese port of Shiosaki. Open **Hold the Shot.html** in a desktop browser. The HTML contains its images, sound, game code, and period effects, so it also works if you copy that one file elsewhere.

## A two-minute playtest

1. Choose **1986**, select **Go live**, and listen to the producer. Drag the harbor to pan, or aim with the arrow keys. Scroll, press + or −, or use the lens slider to zoom.
2. When the crane falls, keep rolling long enough to hear the impact. The camera is three kilometers away. A clear shot earns coverage points. The three moments on the shot list are worth 100 extra points each.
3. Select **Replay your last take** to watch your framing with the viewfinder markings removed. The latest completed player take is saved in the same browser when local storage is available.
4. Switch to **1946** and film the same event with the stepped lens turret. The finder blacks out briefly when changing lenses. **Watch sample** plays an example camera move for either year.

Two independent MP4s, **Shiosaki Harbor - 1946.mp4** and **Shiosaki Harbor - 1986.mp4**, show the incident with sound and example camera movement. Both work without opening the game. The [original camera test ZIP](https://github.com/thinkmojo/hold-the-shot-shiosaki/releases/download/v0.1.0/Shiosaki-Original-Camera-Test.zip) includes both films and the standalone HTML player.

## What this tests

The footage is a real-time 2.5D composite. Built-in ImageGen supplied the harbor, creatures, crane, and ferry. Their final game assets are in `assets/`. The exact generation prompts are in `src/art-prompts.json`. The camera can pan, tilt, and zoom from a fixed rooftop. Creature motion, the crane collapse, water reflections, debris, and the timing of the delayed impact are animated locally. Both eras use the same harbor and choreography for comparison.

The film treatment uses a monochrome tonal curve, frame-by-frame grain, slight gate movement, and stepped lenses. The broadcast treatment uses a powered zoom, reduced color detail, horizontal color displacement, alternating scan lines blended with the preceding frame, and tape-edge instability. The 1986 mix includes synthesized Japanese producer cues. Both audio mixes are original sound designs.

The score samples the projected creature silhouettes twenty times a second. It accounts for image size, frame edges, the waterline, the crane, and one creature crossing in front of the other. Other partly transparent effects, including dust, are visual approximations. Replays use the saved lens and pan trajectory. The event is repeatable.

## Source

`src/simulation.js` defines the incident, camera, and score. `src/renderer.js` composites the scene and grades the footage. `src/game.js` handles controls, monitoring, and replay. To rebuild the single offline file after edits, run `python3 src/build.py` from this folder. The finished demo uses no live generation service or API keys.
