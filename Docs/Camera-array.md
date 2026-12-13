# The missing exposure

At 47 seconds, the ferry passes under the collapsing crane. The editor camera array freezes that instant and records 27 ungraded colour images across an 80 by 20 metre grid. Two images stay hidden while their neighbours supply the missing views. Try the comparison and slide along the physical camera line in the public darkroom. [Open the darkroom](https://hold-the-shot-shiosaki.seblhomme.chatgpt.site/darkroom/)

## Make a new capture

1. Open the Unity project and choose **Shiosaki → Harbor preview → Open harbor in Play Mode**. With the release tag, import the optional Unity package first. The latest source already includes it.
2. Pick a camera and subject. Set the incident time, weather and vertical field of view. Toggle **Relay the flag at 20 s** to see how the ferry’s route changes. The camera image at the top is the actual graded game gate.
3. Choose **Export 27 calibrated views** and select a parent folder. The editor creates a timestamped subfolder containing exposures at nine horizontal stations on each of three rows. Each station is ten metres from the next. The array writes the ungraded RGB buffer so lens scratches, grain and tape interference do not confuse stereo matching.
4. For one finished film still, choose **Save gate JPEG**. **Harbor tuning** also exposes creature size, crew response, wind, fog, lens range and the incident seed.

The sample ships with 768 × 576 PNGs, the calibration file, both predictions, stereo depth estimates and the two estimated PLY clouds. The 23 training, two validation and two test paths are specified explicitly. Each camera-to-world matrix uses a right-handed, Z-up world, metres and OpenGL camera axes. The ungraded RGB contains the rendered scene, including reflections and the distant photographic matte. The camera line covers a narrow long-lens arc. [Download the camera array](https://github.com/thinkmojo/hold-the-shot-shiosaki/releases/download/v0.1.0/Shiosaki-Camera-Array.zip) · [Nerfstudio data conventions](https://docs.nerf.studio/quickstart/data_conventions.html)

## Open the reconstructed photograph in Blender

Open **Shiosaki darkroom.blend** from the download. The file contains all 27 calibrated cameras, a packed reference photograph for each one and 26,627 editable stereo points. Frame 25 opens the port-side held-out camera. Scrub through frames 1–65 to visit the nine middle-row cameras. Press F12 to render the points alone. Orbit away from the recorded view to see the holes around the ferry and the false returns on the water. [Watch the seven-second camera move](https://github.com/thinkmojo/hold-the-shot-shiosaki/releases/download/v0.1.0/Shiosaki-Recovered-Angle.mp4)

![Blender render of the harbor giants, ferry and falling crane reconstructed from two neighbouring photographs.](Images/Stereo-harbor.jpg)

## Test the reconstruction

The sample folder includes a copy of the reconstruction program. Install NumPy and OpenCV in a Python environment, then run from the extracted directory.

```sh
python -m pip install numpy opencv-python-headless
python reconstruct_array.py . ./my-reconstruction
```

For each missing image, a plane sweep compares its two neighbours at 80 candidate distances. Their agreement supplies a depth estimate and a coloured point cloud. A separate dense optical-flow pass interpolates the visible RGB details. The program writes the predictions before opening the held-out photograph for evaluation. Both algorithms run on the CPU. The darkroom serves small WebP copies of the lossless results in the ZIP.

| Held-out view | Simple blend | Fixed-depth reprojection | Plane-sweep colour | Optical-flow colour | Median feature reprojection error |
| --- | ---: | ---: | ---: | ---: | ---: |
| Port side | 27.35 dB | 27.62 dB | 25.91 dB | 32.52 dB | 0.148 px |
| Starboard side | 27.37 dB | 27.60 dB | 26.01 dB | 32.50 dB | 0.129 px |

Colour scores are PSNR, evaluated after trimming a 12-pixel border. Higher values mean a closer match. The plane sweep recovered 26,627 and 26,691 candidate coloured points, respectively. Reflective water and repeated textures produce spurious depths. Its colour estimate scored below the simple blend on both views. Optical flow gave the closer image. These findings apply to these two held-out positions in a single synthetic incident.

Camera calibration got a second check. Features tracked between the two training cameras were triangulated and projected into the held-out camera. Of 641 and 623 tracks with positive depth, 619 and 608 landed within one pixel of their independently matched positions. The downloadable Unity survey from a player's shot uses direct simulated surface measurements. The darkroom PLY files estimate the geometry from the images themselves. The calibrated exposures can also be used to experiment with a neural reconstruction.
