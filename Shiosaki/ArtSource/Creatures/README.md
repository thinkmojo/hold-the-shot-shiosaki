# Shiosaki creature assets

Bellback and Ribbon Ray share the harbor's metre scale. Their local +X axis points towards the head, +Y points up, and −Z faces the main broadcast camera in a broadside shot. The origin sits on the ground below Bellback's belly and at the center of Ribbon Ray's pectoral fins.

## Unity

```csharp
var adult = HarborCreatureRig.Create(HarborCreatureRig.Species.Bellback, harborRoot, 225f);
var calf = HarborCreatureRig.Create(HarborCreatureRig.Species.Bellback, harborRoot, 70f, juvenile: true);
var ray = HarborCreatureRig.Create(HarborCreatureRig.Species.RibbonRay, harborRoot, 185f);

adult.transform.position = incidentPosition;
adult.Pose(incidentSeconds, activity: .72f, impact: impactEnvelope);
```

The size argument sets Bellback's nose-to-tail length or the ray's wingspan. Position and steer the returned root in world space. Evaluate `Pose` with absolute seconds and two values from 0 to 1. Activity controls stride and flap amplitude. Impact controls the shell recoil, jaw, wing fold and photophore response. A calf has a different head-to-shell ratio, cadence and gill glow. To replay a frame, restore the same root transform, seconds, activity and impact.

One skinned renderer draws each animal. Adults and calves share a mesh and material. Each vertex has at most two bone influences. The URP shader uses original specimen photographs registered to rest-space anatomy, generated hide textures, per-vertex pigment, roughness and emission. The harbor's global `_HarborTime` drives water runoff. `_HarborFog` controls the long-distance haze. The waterline is world Y = 0.

## Rebuild the meshes

From the repository root, run the Python 3.8+ authoring script. It uses the standard library.

```sh
python3 Shiosaki/ArtSource/Creatures/build_creatures.py
```

This writes `Bellback.bytes`, `RibbonRay.bytes` and `HideDetail.png` into `Assets/Resources/Creatures`. The binary stores bind positions, normals, surface colors, two skin weights, specimen UVs and indices. The source places the shell plates, barnacles, kelp, mantle, limbs and gills with fixed seeds. `HarborCreatureRig.cs` owns the Unity animation.

## Open the models in Blender

Blender 5.2 can reconstruct a fully weighted armature directly from the same assets that ship in Unity. Choose an output path for the editable scene. Add `--render path/to/proof.png` for a neutral studio inspection.

```sh
blender -b -P Shiosaki/ArtSource/Creatures/open_in_blender.py -- Bellback /tmp/Bellback.blend
blender -b -P Shiosaki/ArtSource/Creatures/open_in_blender.py -- RibbonRay /tmp/RibbonRay.blend
```

The Blender scenes contain the bind pose, original surface normals, two UV sets, packed textures, editable armatures, material nodes and a studio camera. Select the armature and switch to Pose Mode to inspect the joints. The shipped motion and weather lighting run in Unity.

The specimen plates derive from the original `hold-the-shot/assets/bellback.webp` and `sailfin.webp` project artwork. `texture_prompts.json` records the generation prompts for the two close-range hide materials.
