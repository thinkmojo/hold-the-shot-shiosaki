# Hold the Shot

**The Third Call** is a playable long-lens reporting game set in the fictional Japanese port of Shiosaki. Two marine giants enter the harbor. A ferry crew notices something before the newsroom does. Seventy-six seconds later, the evening edition leads with whatever you managed to film.

Choose a 1946 black-and-white press camera, a 1976 Super 8 camera aboard a drifting launch, or a 1986 servo-zoom tape camera. Hold a subject in frame for coverage points and mark the instant a story changes. A shot of the deckhand's signal reaches the bridge and changes the ferry's course. The original simulation also drives your replay.

[Play the station](https://hold-the-shot-shiosaki.seblhomme.chatgpt.site/) · [Play on GitHub Pages](https://thinkmojo.github.io/hold-the-shot-shiosaki/) · [Station and darkroom source](https://github.com/thinkmojo/hold-the-shot-shiosaki/tree/gh-pages) · [Download builds, editable Blender models and recordings](https://github.com/thinkmojo/hold-the-shot-shiosaki/releases/latest)

## Ways into the incident

1. **Go on air.** Drag to pan, pinch or scroll to zoom, and press **Mark shot** when you see something worth filing. On a keyboard, the arrows or WASD aim the lens, Q and E zoom, Space marks, B braces the camera and P pauses. Linking related observations earns an editing bonus.
2. **Open the negative file.** Choose a photograph. **Enter print** opens a short 1946 passage at the exact lens position that produced the still. **Match the frame** hands you the later camera. Find the viewpoint again, use the registered half-print as a guide, and mark the returning subject.
3. **Inspect a shot in 3D.** At the contact sheet, choose **Inspect in 3D**. Drag to orbit the coloured surfaces sampled through that frame. Combine frames to see how your coverage spreads across the harbor. A missing surface stays empty. **Export PLY** saves the displayed colour points in metres, with an exposure time and a source-frame number for every sample. **Export still** saves the recorded gate as a JPEG. **Export loop** develops the four seconds around a marked shot as a silent animated PNG, using the actual operator track and the ferry course from that take.

4. **Take an editor’s assignment.** Open the assignment book and choose the picture editor, harbor desk or science desk. Each wants three specific observations, issues different equipment and sends you out in different weather. Tap **Brief** in the finder to review the requests. Your best filed count and score stay on the device.

**Watch a take** plays a station demonstration. Completed full assignments save locally in one slot per era. The demonstration and the short photographic exercises leave those three slots available for the operator.

## Run a native copy

The macOS release runs on Apple Silicon. The downloadable app has an ad-hoc signature. The iOS Simulator release runs on an Apple Silicon Mac with Xcode. Extract the simulator ZIP and install the app on a booted iPhone simulator:

```sh
xcrun simctl install booted HoldtheShot.app
xcrun simctl launch booted studio.shiosaki.holdtheshot
```

The iOS device ZIP contains a separate Xcode project with an iOS 16 minimum. Open `Unity-iPhone.xcodeproj`, select your Apple development team and choose a connected device to run. The public distribution currently consists of the web and downloadable editions.

## Build the game

Open the `Shiosaki` directory in **Unity 6000.7.0f1**. Open `Assets/Scenes/Harbor.unity` and press Play. Unity Package Manager resolves the pinned URP dependencies. The generated art and sounds ship with the project.

The **Shiosaki → Build** menu exports macOS, Web, an iOS device Xcode project, or an ARM64 iOS Simulator Xcode project. Install the matching Unity platform module. Set the environment variable `SHIOSAKI_BUILD_PATH` to choose a custom output location. Building the device export in Xcode produces an ARM64 app. Device distribution requires signing for the intended Apple team.

The same entry points work in batch mode. For example, on a machine with the editor on the executable search path:

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD/Shiosaki" -buildTarget StandaloneOSX -executeMethod HarborBuild.Mac -logFile mac-build.log
Unity -batchmode -nographics -quit -projectPath "$PWD/Shiosaki" -buildTarget WebGL -executeMethod HarborBuild.Web -logFile web-build.log
Unity -batchmode -nographics -quit -projectPath "$PWD/Shiosaki" -buildTarget iOS -executeMethod HarborBuild.IOS -logFile ios-build.log
```

## Edit an instant in Unity

Open **Shiosaki → Harbor preview**. Choose **Open harbor in Play Mode**, jump to **Crane**, select the 1976 launch and switch the ferry signal or weather. You can scrub the incident, inspect the real film gate, change the creature scale, and export a JPEG. **Export 27 calibrated views** photographs one frozen moment from a measured grid for stereo or neural-rendering experiments. The editor tool is included on this branch and as a downloadable add-on for the original release tag. [Work through the camera experiment](Docs/Camera-array.md) · [Compare the two hidden views](https://hold-the-shot-shiosaki.seblhomme.chatgpt.site/darkroom/)

![Three 1976 editor exposures at 47 seconds showing the original ferry course, a relayed signal and a crosswind.](Docs/Images/Harbor-preview.jpg)

## Work on the harbor

| Area | Entry point |
| --- | --- |
| Cast size, fog, wind, crew response, lens range and incident seed | `Shiosaki/Assets/Resources/FieldTuning.asset` |
| Observation windows, story categories and point opportunities | `Shiosaki/Assets/Scripts/Incident.cs` |
| Pier construction, vessel choreography, weather and witnesses | `HarborWorld.cs`, `HarborActors.cs`, `HarborWeather.cs` |
| Film, analog tape and registered photographic overlays | `Shiosaki/Assets/Resources/Optics/ArchiveLens.shader` |
| Sampling the filmed surfaces and orbiting them at the archive desk | `RangeSurvey.cs`, `SurveyViewer.cs` |
| Three editor commissions and the local personal-best ledger | `Shiosaki/Assets/Scripts/DispatchBook.cs` |
| Four-second RGB animation export | `Shiosaki/Assets/Scripts/PressLoop.cs` |
| Editable creature generation and skinning | [Creature authoring](Shiosaki/ArtSource/Creatures/README.md) |
| Audio synthesis, Japanese dialogue and subtitles | [Audio credits](Shiosaki/ArtSource/Audio/CREDITS.txt) and [cue sheet](Shiosaki/ArtSource/Audio/cues.tsv) |
| AI-generated field plates, icon and industrial materials | [Generation prompts](Shiosaki/ArtSource/Field/image-prompts.json) |
| Original 30-second, self-contained browser experiment | [Prototype and playtest guide](hold-the-shot/README.md) |

The long lens looks across a true 3D miniature. The distant mountain coast is an AI-generated photographic matte, and generated skin plates stay attached to the animated creatures' rest coordinates. The 1976 launch changes position by over 60 metres. The 1946 lens turret can briefly cost you the shot. Water uses a lower-resolution reflection camera. The archive derives its surface positions from the simulated geometry and colours them with the recorded frame. Each recorded point occupies eight bytes before file encoding. All gameplay runs locally after download.

[Field test and production notes](Docs/Field-test.md) · [Notes on period cameras in other games](Docs/Period-cameras.md) · [Attributions](Docs/Credits.md)
