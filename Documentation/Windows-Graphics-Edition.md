# Roadster World Tour PC graphics edition

This Windows edition uses Unity 6.6 and URP 17.6. Open the project in Unity 6000.6.11f1 with Windows Standalone support, switch the active platform to Windows, then select **Roadster → Build Windows Edition**. The baked scene is included. The build creates `Builds/StreetLifeWindows/RoadsterWorldTour.exe`.

Use **Pause → Settings → Driving → Graphics Quality** to cycle Low, Medium, and High. Press **F3** to toggle the FPS and frame-time display. **T** advances the time of day and **Y** advances the weather when playing offline. Normal weather transitions take place gradually.

## Project architecture

- `Brienz.unity` bootstraps the game through `SwissPrototype`. The road network, landscapes, traffic, pedestrians, lake, camera, player car, and hidden race tracks are assembled at runtime.
- `AlpineNetwork` and `InvitationTrack` define the route layouts. `RoadsterAssembler` installs the player model, four WheelColliders, and the existing vehicle and flight controllers.
- `WorldConditions` manages the sky, sunlight, weather, and night lighting. It continues to drive the existing road-wetness input. Snowfall adds a visual weather phase.
- The original project has separate Mobile and PC quality levels. The Windows edition clones the current forward renderer into its own PC asset. It keeps the Mobile quality asset and the Web build workflow. Native Windows also keeps the original game’s offline flow. Online matchmaking uses a browser bridge in the existing project.

## Rendering choices

- Low uses reduced render scale, short hard shadows, and a low particle budget. Medium adds HDR, neutral tonemapping and white balance, FXAA, soft cascaded shadows, and a time-sliced reflection probe with greater vegetation density.
- High uses native render scale, longer soft cascades, half-resolution ambient occlusion, depth-colored lake water, a higher-resolution reflection probe, subtle bloom and camera blur, and depth-filtered sun shafts.
- The generated map retains its geometry for collisions and racing. Mountain relief and tree branches add rendering detail. Existing grove LODs and batched meshes remain active. Nearby grass is rendered with GPU instancing in spatial groups.
- The road gains aggregate normals, tread wear and cracks, and varying smoothness in the rain. Vehicle paint uses URP clear coat. Tinted reflective windows pick up rain beads, and the tires gain tread. The lake uses animated normals, Fresnel reflection, and a shoreline depth approximation on Low and Medium.
- Vegetation, terrain, weather particles, tire contact darkening, and spray or dust are visual additions. The four WheelCollider settings, controller scripts, route definitions, and race rules retain their existing values.
- `BrienzPcBaked.unity` contains the editor-generated static scenery used by Windows. Unity baked indirect light and ambient occlusion into three lightmaps and stored 638 light probes along roads and in the cities. Four camera view volumes cover Brienz Lakeside, Interlaken, Zürich, and Lucerne for baked visibility.
- The Windows scene substitutes baked renderers after the original world generates. The original colliders, asphalt, terrain collision, traffic, and race logic stay under the original runtime generator. The mixed sun continues to move. Indirect bounce is from the baked daylight state, so the bounce itself does not follow weather or time-of-day changes.

## Mountain, tree, and car detail

- The Windows renderer draws eroded ridgelines with smooth normals, layered rock colours, and snow that accumulates according to elevation and slope. The original mountain mesh stays in use for collisions.
- Spruce crowns use layered needle sprays, rounded trunks, and crossed cards in the far distance. The original trunk colliders stay under the same trees.
- The local Roadster uses the PC Blender body with smoother panels, curved LED lenses, and rounded radial tires. Windows traffic uses the smoother sedan, lorry, and bus meshes. The collision envelopes, wheel positions, and WheelCollider settings are unchanged.
- To regenerate the PC vehicle art from the included scripts, set `ROADSTER_PC_BODY=1` and run `create_roadster.py` and `create_traffic_fleet.py` in Blender background mode. The results go under `Assets/Resources/PcVehicles`.

## Lakeside surface detail

- Baked meadow meshes use a more varied grass and soil texture. Instanced grass blades and taller shoreline clumps follow the original terrain triangles. The camera uses simpler clumps farther away, and placement clears asphalt and fuel turnouts.
- Road wetness continues to drive the original surface properties. The PC asphalt layers in crushed-stone normal maps, softer tire wear, sealed cracks, wet patches, and weathered paint without changing road or lane meshes.
- Lake Brienz uses crossing animated ripple patterns, its own reflection probe, depth-based water colour, and narrow shoreline highlights. On High, the camera uses a half-resolution opaque texture for refraction near the lake.

## Building, bridge, and street detail

- Zürich, Interlaken, and Lucerne retain their building footprints. The Windows version adds framed glazing, shop entrances and canopies, stone surrounds, and exterior metalwork. The existing baked façades receive brick, limestone, plaster, and roof finishes.
- City sidewalks add granite curb edging and storm drains. Existing bridge decks add fascia, steel stringers, pier caps, and expansion joints. These are rendering meshes. The original road, sidewalk, bridge, and building colliders still define gameplay.

## Pedestrians and cycling

- Nearby walkers retain the sharper textured character meshes for longer. Their stride phases vary, their heads can glance toward people or passing cars, and foot corrections help plant their soles on the existing paving. The original pedestrian paths, signals, and yielding rules still control movement.
- Cyclists interpolate their visual poses between traffic route samples. The bicycle banks and steers in turns, the pedals freewheel while coasting, and the rider’s hands and feet follow the grips and pedals. The new round frame tubes, wheels, hubs, and helmet are visual geometry.

## Web edition compatibility

The hosted Web edition uses the Mobile URP asset and a separate frame-rate budget. This branch’s Windows rendering and animation paths are selected at compile time. A Web port can reuse the buildings, trees, car and bicycle models, textures, lightweight water ripples, and simplified animation. Keep Web lightmaps, reflection resolution, grass density, and active animation detail within separate desktop and mobile browser budgets. The Windows version’s High settings, near-lake refraction, and full scene bake need separate Web performance testing before they can be part of a web release.
- Windows builds use Direct3D 11. The Unity editor reports that Intel UHD does not support conservative rasterization for its hardware lightmap chart rasterizer. The Windows player’s runtime renderer uses the supported Direct3D 11 paths.

## Benchmark method

The benchmark starts the original free-drive scene, checks the four WheelColliders, cycles chase, bonnet, and cockpit cameras, enters Ridge Circuit, then returns to Brienz. For each preset, it moves the real chase camera along the same section at a fixed pace and records uncapped frame times after warm-up. The recorded results cover Brienz Lakeside and Bahnhofstrasse in Zürich under fixed daylight. The harness checks rain, fog, and snowfall transitions separately. It is a repeatable graphics workload and is separate from manual driving. The original scene, road layout, race rules, input settings, vehicle controls, physics controller, and camera rig were checked against the source copy.

Run the Windows executable with `-roadster-benchmark "C:/path/to/fps.txt"` to repeat the benchmark. Use `-screen-fullscreen 0 -screen-width 1280 -screen-height 720` to select the 720p windowed workload. The benchmark uncaps the frame rate for measurement. Ordinary play targets 60 FPS.

Use `-roadster-high-only` to measure High at the current resolution. Add `-roadster-screenshot "C:/path/to/Zurich.png"` to capture an in-game High frame after measuring. The player also checks that lightmapped scenery and interpolated probe data are loaded.

At 1920×1080 on the i3-1215U and Intel UHD Graphics, the baked High build measured 82.4 FPS median at Brienz Lakeside and 82.6 FPS median on Bahnhofstrasse. Their 95th-percentile frame times were 13.4 ms and 13.5 ms, respectively. The player loaded all three lightmaps, 93 lightmapped renderers, and 638 light probes with camera occlusion enabled.

With the detailed mountains, trees, and cars enabled on High, the same 1080p tests measured 75.6 FPS median at Brienz Lakeside and 78.1 FPS median on Bahnhofstrasse. The 95th-percentile frame times were 14.5 ms and 14.2 ms, respectively. The player verified the detailed models, four WheelColliders, and the baked lighting and visibility setup.

The lakeside surface update measured 67.6 FPS median at Brienz Lakeside and 72.6 FPS median on Bahnhofstrasse at 1080p High. Their 95th-percentile frame times were 17.1 ms and 16.8 ms. The Windows player verified 467 grass clusters, the detailed asphalt and ripple textures, and the existing baked data.

The city and bridge update measured 71.5 FPS median at Brienz Lakeside and 75.3 FPS median on Bahnhofstrasse at 1080p High. Their 95th-percentile frame times were 16.8 ms and 16.4 ms. The Windows player verified the façade, curb, drainage, and bridge renderers carried no additional colliders. The separate PC benchmark also passed the Ridge Circuit and weather checks.

The street-life update measured 67.9 FPS median at Brienz Lakeside and 73.8 FPS median on Bahnhofstrasse at 1080p High. Their 95th-percentile frame times were 16.4 ms and 15.4 ms. The benchmark counted 538 pedestrian foot corrections and 709 cyclist pose updates. The screenshot stages an existing cyclist on Bahnhofstrasse and uses the live street population and an in-game camera.
