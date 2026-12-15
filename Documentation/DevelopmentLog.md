# Development log

## 2026-12-14

- Found an empty Git repository and verified Unity 6000.6.11f1, the WebGL, Windows and Android modules, and Blender 5.2.3 LTS. The Unity project uses the installed URP 17.6.0 and targets the desktop browser first.
- Set the first milestone around one closed Swiss-inspired route and one road-capable EV. The collage informed the silver body, blue-green palette, snowline and alpine road features. The 3D assets and interface use original geometry and artwork.
- Modelled the coachwork and canopy with Blender and exported them to FBX at meter scale. Unity assembles the wheels, light strips and collision volumes around that model. The source scene is `BlenderSource/Vehicles/Roadster.blend`. To regenerate the Blender source and FBX, run Blender with `--background --factory-startup --python BlenderSource/Vehicles/create_roadster.py` from the project root.
- Built the Brienz route from a shared centerline used by the road, barriers, bridge, tunnel, spawn and resets, and the HUD map. The mesh generator builds terrain and props at runtime. The surface is stylized and the route layout is fictional.
- Added a 1,275 kg Rigidbody with four WheelColliders, independent suspension, speed-dependent steering, rear brake lights and an energy estimate. The Inspector exposes tuning on the runtime `Roadster prototype` GameObject. To persist a change, edit the respective default in `RoadVehicle.cs` or `RoadsterAssembler.cs`.
- Added a title screen, speed and battery HUD, route map, chase and bonnet cameras, and pause controls. Unity's existing axis bindings allow controller steering and pedal input where the OS and browser expose them as those axes.
- Added a repeatable Web export command and a dependency-free local HTTP server. The first milestone leaves production interiors, audio, thrusters, flight, other regions, the garage and mobile UI for later work.


## Build setup issues resolved

- Unity's first launch could not access its licensing and package caches within the workspace sandbox. The approved batch run resolved the installed Editor license.
- The first manifest named a legacy-input package that this Editor does not provide. Removing that entry let Unity resolve the remaining packages. The project uses Unity's built-in legacy input bindings.

## Verification

- Unity exported the WebAssembly player and its data successfully, and Chrome ran it over the bundled local HTTP server with WebGL 2.
- In Unity Editor Play Mode, all four wheels settled on the road, the car reached 15.3 km/h during the 1.1-second acceleration check, and braking reduced its speed. The check also covered the bonnet camera, pause and restart.
- The initial Play Mode harness treated an internal Unity Search indexing exception as a gameplay failure. A rerun scoped the exception check to game code and passed. It used the Editor's managed fallback for Burst compilation to avoid an unrelated background compiler timeout.
- The first Chrome pass caught a minimap transform error that drew route segments outside the HUD panel. The map now uses a generated texture for the static route and a separately rendered position marker.
- The corrected 39.4 MB Web export passed the Chrome desktop smoke test. Clicking Start Drive entered the loop. The test reached 25 km/h and verified camera switching, recovery, pause and resume. The route rendered within the minimap panel, and the browser reported no network or runtime errors during the test.
- Browser verification used Chrome on Windows. Edge, Firefox and Safari remain outside the verified browser coverage for this milestone.

## Phase 4 — jump and experimental flight

- Added a ground-launched thruster jump with airborne steering, pitch and roll stabilization, visible exhaust, a rechargeable jump reserve and battery use.
- Added fictional experimental flight with takeoff, hover, forward and reverse inputs, steering, ascent, descent and assisted landing. Flight rejects covered takeoffs, and the landing assist asks the driver to move over dry, sufficiently level terrain before descending.
- Added a flight mode and altitude readout, jump charge and context-sensitive controls to the HUD. Restarting or returning to the title restores both energy supplies.
- In the first Chrome run, the HUD showed a jump at 2.8 m above the surface with 42% jump charge remaining. In experimental flight the car hovered at 5.1 m, climbed to 13.5 m, descended to 8.0 m, turned away from the road, landed on dry ground and drove again. Chrome reported no request or runtime errors. The first screenshots identified a flight-control hint wider than its HUD background, so the background was widened before the final export.
- The final 39.4 MB Web export passed the Chrome flight sequence again. The widened hint stayed inside the panel. A separate takeoff verified pausing in mid-air and recovering to Road Mode after resuming. No request or runtime errors were reported.

## Phase 5 — expanded Bernese Alps

- Expanded the 0.65 km lakeside loop to 1.88 km of connected roads. The fictionalized region includes Brienz Lakeside (654 m), Axalp Pass (589 m) and Meiringen Valley (641 m), joined at four signposted junctions.
- Added an Axalp viewpoint pullout, a valley chalet settlement, broader terrain and a title-screen starting point for each route. The minimap shows the connected roads, current location and heading. Recovery targets the closest point on the road network.
- In Unity, 1,612 ray probes across both lanes of all three routes hit continuous asphalt. All four branch endpoints meet the lakeside road. The largest measured difference between a lane probe and its expected pavement elevation was 0.147 m.
- The final Web export ran in Chrome on Windows. The drive check exercised both new starting points, drove sections of Axalp Pass and Meiringen Valley, recovered to Axalp pavement and crossed from Axalp back into Brienz Lakeside. It also confirmed that the original lakeside start still drives. The browser reported no request or runtime errors.

## Phase 6 — menus, audio and flight fuel

- Refined the route picker, pause menu and HUD. Added persistent controls for master, motor and thruster, and ambience volume, plus a mute toggle.
- Added four original sound assets. The electric motor responds to speed and load, the thrusters have an ignition sound and a sustained exhaust loop, and alpine wind and birds provide the ambient bed.
- Added a separate tank for sustained flight and assisted landing. A full tank lasts roughly 55 seconds at stationary hover. At zero, the Rigidbody falls under gravity without flight forces. Recovery keeps the empty tank. Restart Route refills it.
- Chrome played the staged Web build and produced measurable output for the ambient bed, accelerating motor, jump ignition and sustained thrusters. Mute reduced the measured output to zero. The HUD showed progressive fuel loss, then 0% and Free Fall. Recovery preserved the empty tank and Restart Route restored 100%. The browser reported no request or runtime errors.

## Phase 7 — Web performance

- Switched the Web payload to gzip with native browser decompression. The local server serves the MIME type needed for WebAssembly streaming and revalidates unchanged assets with ETags. A direct gzip Wasm request returned HTTP 200 and a matching ETag returned HTTP 304.
- Set the initial WebAssembly memory to 128 MB based on the previous startup profile. Replaced the terrain's three collider meshes per tile with one indexed collider covering the same triangles. Forest chunks use simpler meshes at distance, and the Web player can step down 3D resolution during sustained slowdowns.
- In one matched cold Chrome run on Windows, using software WebGL at a 1280 × 720 canvas with a simulated 20 Mb/s connection, player transfers fell from 39.92 MB to 11.68 MB. Player initialization fell from 87.4 s to 45.3 s and startup WebAssembly memory growths fell from five to zero.
- The settled Brienz camera rendered about 147,000 triangles per frame before the changes and about 78,000 after. The same constrained software-rendered benchmark rose from 1.65 to 2.55 rendered frames per second. These figures characterize the comparison on this host, and frame rates on hardware-accelerated browsers will vary.
- The optimized Chrome run verified flight, assisted landing on the indexed terrain and roadside recovery. The HUD continued to render at canvas resolution when the 3D view stepped down.
- After deployment to localhost, a second Chrome run selected Meiringen Valley and reached 64 km/h on the road. The network and runtime checks reported no errors.

## Phase 8 — browser controls and verification

- Added a rear-wheel handbrake, one marked flight fuel bay on each route, and a separate park-and-refuel action. Recovery carries the current fuel level back to the road.
- Added a mobile HUD with two simultaneous touch joysticks and buttons for jump, flight, altitude, handbrake and recovery. Settings saves the Auto, On or Off joystick preference. The default Web template uses a CSS-pixel-sized canvas on phones to keep control sizes consistent on high-density screens.
- Desktop Chrome and Edge on Windows passed the Web interaction checks. In Chrome, the handbrake brought the car from 11 km/h to a stop. Both browsers showed falling fuel in flight, rejected refueling in the air, then restored the gauge to full when parked at Brienz.
- Chrome's mobile emulation tested a 390 × 844 portrait viewport and an 844 × 390 landscape viewport at three times pixel density. A two-finger input steered and accelerated to 39 km/h. After rotation, the flight button took the car to a 5.1 m hover, and the reset button returned it to the road. A second run verified the on-screen handbrake and refueling through the PC's Wi-Fi address.
- The 11.7 MB Web export is available on localhost. The desktop minimap legend is crowded where the Valley and Fuel labels meet. The expansion prompt is recorded in the [expansion roadmap](ExpansionRoadmap.md). Physical-device and native Android verification remain open.

## Phase 9 — Android prototype and background music

- Added a repeatable Unity build for a locally signed ARM64 APK with application ID `com.roadsterworldtour.game`, minimum Android API 26 and target API 36. Android uses the shared two-joystick controls and sizes their touch targets for high-density screens.
- Verified the APK signature, installed it on an Android 17 emulator with ARM64 translation, and launched the native game. The touch checks covered two-thumb steering and acceleration, the handbrake, takeoff, recovery, and refueling from 70% back to 100%. The HUD reflowed after rotating from portrait to landscape. Physical Android hardware remains untested.
- Added “Velvet Orbit” as looping background music. A fresh Android install showed the 60% default in Settings. The music setting is saved independently from the vehicle and ambience volumes and follows the master volume and mute controls. Chrome detected a 170.2-second looping audio source, confirmed silence when muted, and verified that the track continued when starting a drive. The updated Web export is 15.1 MB.

## Swiss expansion — Interlaken district

- Extended the connected Swiss road network from 1.88 km to 3.13 km. The Interlaken district adds six city streets and two approaches from the Brienz loop, with a station forecourt, townhouse blocks, crosswalks and the Höhematte green.
- Added Interlaken as the fourth title-screen start, signed both Brienz connections, and added a flight fuel bay on the north approach. The minimap shows the new streets and connectors in gold.
- Checked the endpoint joins for all eight new roads and ran 2,798 pavement probes across both lanes of the entire network. Every probe hit asphalt with no obstructions. The largest measured difference from the expected road elevation was 0.148 m.
- Drove from the Interlaken approach through the Höheweg junctions in Chrome on Windows. After driving past the west end, road recovery returned the car to pavement inside the junction. Returning to the title and starting Brienz still worked. Chrome phone emulation verified the Interlaken route card, touch driving, landscape flight and recovery. The Web export is 15.1 MB.

## Shared driving, Ridge Circuit, and Swiss expansion

- Added Web rooms for up to 12 drivers with shareable invites, visible driver names, paint choices, and smoothed car poses. Drivers can invite one another to a private Ridge Circuit duel. The server controls the countdown, checkpoint order, and finish times. Other drivers stay in free drive.
- Expanded the region to 6.01 km across 27 roads, including Zürich Quarter, Lucerne Old Town, and Sandstone Dunes. Added cars, lorries, buses, cyclists, walking pedestrians, and scripted conversations. Each browser simulates its own street activity.
- Added morning, afternoon, evening, and night lighting with clear, rainy, and foggy periods. Wet roads change appearance, and headlights switch on at night or in fog. Powered handbraking now reduces rear grip while turning and produces a smoky burnout at a stop.
- The phone Web player waits for landscape before starting and has round action buttons beside the joysticks. Nearby traffic and rain are capped, and the existing adaptive render resolution remains active. The emulator checks used desktop software rendering. Physical phone performance is unverified.
- Unity's 5,522 lane probes found no pavement gaps or obstructions, and all ten private-circuit recovery positions hit asphalt. Two Chrome players in the final Web build verified names, colors, synchronized poses, race invitations, the private track and a checkpoint, and return to free drive. The room API tests also exercised a spectator, ordered gates, race results, and a return to free drive. Chrome's phone emulation confirmed landscape loading and touch flight.

## Public Web multiplayer

- Added a hosted Node service configuration, a health endpoint, and canonical public invite support. The server serves the Web player and room API under the same origin. Precompressed WebAssembly retains its gzip encoding through the tested HTTPS tunnel.
- Verified a public Cloudflare HTTPS tunnel in two Chrome clients. One player created a room, shared its public invite, and the other joined. Both clients saw the other driver's car and entered an invitation-only race, then returned to free drive. The temporary public link depends on the local server and tunnel running. The Render configuration is ready for a persistent deployment.

## Pedestrian realism

- Replaced the primitive walkers with six rigged, textured characters. The shared animator has idle, walk, run, phone, conversation, sitting and startled run motions. The project credits the CC0 source in the [pedestrian asset notes](PedestrianAssets.md).
- Added footpaths in Interlaken, Zürich Quarter and Lucerne Old Town, with eight signal-controlled crossings per city, activity stops, benches and a small Axalp lookout population. Pedestrians wait for walk signals and check for approaching traffic. Road traffic yields to an occupied crossing. The crowd setting controls a bounded pool, and the characters use three LODs and nearby spatial footsteps.
- The Unity validation checked all six imported rigs and 972 destination pairs. Desktop Chrome showed pedestrians moving near the Interlaken station and exercised the new density control. Physical-phone performance, every conversation and seating pose, and close vehicle avoidance still require targeted playtesting.

## Development Prompt 3

- Completed the [Phase A inspection](DevelopmentPrompt3Audit.md) and reproduced seven overlapping road-surface samples and missing alpine tree collisions in Unity. The report records the findings in the order of the remaining phases.

## Revised mobile touch layout and clarity

- Added a right steering stick, separate left accelerator and service brake, top-right Reset and a compact bottom mode display. The jump, flight and independent handbrake stay beside the steering control.
- The phone Web canvas can render at up to 1.6 times its CSS resolution with a 1.5-million-pixel cap. Adaptive rendering still lowers the 3D resolution when needed.
- Chrome phone emulation waited for landscape and rendered a 1350 × 624 canvas at 844 × 390 CSS pixels. The input test confirmed acceleration, simultaneous right steering and acceleration, brake-to-reverse behavior, flight and reset. Physical-device performance remains unmeasured.

## Development Prompt 3 · Phase B

- Added an animated lakeside title camera, a destination picker, a Swiss route map, a garage with six shared paint choices, and menu access to multiplayer, settings and exit. Existing keyboard route shortcuts remain available.
- The Settings panel offers Auto, Sharp and Smooth graphics, camera selection, and the existing audio and touch preferences. On the phone HUD, the mini-map and weather panel sit below Reset.
- Chrome verified the title navigation, selection of cyan paint, graphics and bonnet camera controls, multiplayer room creation and exit, and the Interlaken spawn from Play.

## Development Prompt 3 · Phase C

- Added Quick Join, a public session browser, named private and public rooms, profile editing, live paint colours, host and ready indicators, and copyable invites.
- Hosts can configure Ridge Circuit, Lakeside Sprint, Axalp Climb, Thruster Jump Trial and Alpine Flight Trial, with a choice of starting grid, applicable lap count and countdown. Players can join and ready up or continue free drive. Direct two-player Ridge Circuit challenges remain available.
- The room server tracks ordered gates, altitude checks, standings and finish times from synced car poses. Unity checked 120 starting slots across the five courses. Room API checks covered all presets, a two-lap race, finish results, race isolation and free-drive return. Two Chrome players used Quick Join, entered a configured flight race, took off and returned to the Swiss world.

## Development Prompt 3 · Phase D

- Rebuilt the Axalp pullout along the road's curve, eased the Zürich curbs where Sandstone Trail joins, and moved road signs clear of the driving lanes. Added speed-limit signs and collision geometry for timber, rock and street furniture.
- Nearby traffic and remote player cars use simple kinematic collision boxes. Recovery checks nearby space before choosing a point on the road.
- Unity passed all 13,805 pavement probes, all 36 junction checks, and collider checks across 70 pine groves. A continuous-collision test stopped a 90 km/h test car against a traffic collider. Chrome drove Interlaken, Axalp and the dunes and exercised recovery.

## Development Prompt 3 · Phase E

- Updated the original Blender Roadster with mirror housings, window seams, side intakes and diffuser trim. Garage paint applies to the body while the glass, metal and carbon materials retain their own finishes, including on remote cars.
- Added an in-car view with a dashboard and a steering wheel driven by the front-wheel steering angle. The camera control cycles through chase, bonnet and cockpit views.
- Added tire marks during slides and heavy braking, dust on loose ground and spray on wet pavement. Rain gradually reduces forward and lateral tire stiffness and increases the pavement's gloss.
- Built Unity Web and verified all three cameras, wet driving, burnout, recovery, a 5.1 m hover and assisted landing in Chrome. A separate two-player Chrome run verified paint selection, Quick Join, and the configured flight race through takeoff and return to free drive.

## Road edges, traffic, summit and public races

- Graded the road verges and cleared the middle of the Brienz fuel bay by moving its pump and sign. The fuel bay passed 29 height probes and the full network passed 14,700 pavement probes. The bonnet and cockpit cameras now follow the car directly, including when switching views while driving.
- Replaced the box-shaped sedan, bus and lorry with original Blender models. Added junction routing for NPC traffic. In Unity, one simulated driver reached all 28 roads, including the new Summit Hairpins route.
- Corrected the walking arm swing after sampling the source animation. Cyclists use a human rig, rounded tires, moving pedals and a seated riding pose. Added a hilltop sunrise and sunset lookout, cloud buildup, and rain intensity that ramps in and out.
- Multiplayer now assigns drivers to shared public rooms of up to 100 drivers and opens another room when needed. A local API test admitted 201 drivers across rooms of 100, 100 and 1. Nearby challenges open a six-place public signup. Live positions and standings are available on the board at Brienz Lakeside while the race runs on Ridge Circuit.
