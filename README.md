# Roadster: World Tour

A Unity 6 / URP driving prototype set in a fictionalized Switzerland. The 6.01 km network connects the Alps, Interlaken, Zürich Quarter, Lucerne Old Town, and Sandstone Dunes. The Web build supports shared free drive and private head-to-head races.

| Start | Road | What to explore |
| --- | --- | --- |
| **1** or **Enter** | Brienz Lakeside | Lake Brienz, the bridge and the original road tunnel |
| **2** | Axalp Pass | A mountain climb, switchback and viewpoint pullout |
| **3** | Meiringen Valley | A gentler valley route through meadows and past a chalet village |
| **4** | Interlaken | Enter on the north approach, then explore the station, townhouses and the Höhematte green |
| **5** | Zürich Quarter | City avenues, taller buildings, and the fountain square |
| **6** | Sandstone Dunes | Drive the Sandstone Trail or leave the pavement for the dunes |

The minimap uses cyan for Brienz, lavender for Axalp, green for Meiringen, and gold for the city and dunes network. Pink markers show flight fuel stops. The amber marker shows your position and its white tip shows your heading. **R** recovers to the nearest road. To choose a different starting point, pause and select **Return to Title**.

In Zürich Quarter, follow Tramway Street north to reach the Lucerne Link and Old Town.

## Play in Unity

1. In Unity Hub, add this repository folder as a local project. Open it with **Unity 6000.6.11f1** and install **Web Build Support** for that Editor if the module is missing.
2. Open **Roadster → Open Swiss Prototype**, then press **Play**. The scene is also available at `Assets/Scenes/Switzerland/Brienz.unity`.
3. Select a route on the title screen or press **Enter** to begin at Brienz.

| Action | Control |
| --- | --- |
| Accelerate / steer | W / A / D or arrow keys |
| Brake / reverse | S or Down. Hold through the stop to reverse. |
| Rear-wheel handbrake | Hold H on the road. |
| Power drift | While moving, hold H and W and steer with A or D. |
| Burnout | From a stop, hold H and W. |
| Thruster jump | Space while the wheels are on the ground. |
| Toggle experimental flight / assisted landing | F. Leave the tunnel before taking off. |
| Ascend / descend in flight | Q / E. Release both keys to hover. |
| Cycle chase, bonnet, and cockpit cameras | C |
| Recover to the nearest road segment | R |
| Refuel the flight tank | Stop at a marked fuel bay and press G. |
| Pause / resume | Esc or P |
| Toggle sound | M |
| Advance time of day / weather in solo play | T / Y. Rooms use a shared clock. |

Use W/S to fly forward or backward and A/D to turn. Release the drive controls to slow into a hover. During an assisted landing, steer gently with WASD. If the HUD asks you to move over land, fly to dry ground before trying to touch down.

**Experimental flight is fictional.** Sustained flight and assisted landing consume a separate tank of flight fuel in addition to drawing from the drive battery. A full tank provides about 55 seconds of stationary hover. Climbing and moving under thrust use it faster. Start landing when the HUD warns that fuel is low. At zero fuel the thrusters shut off and the car falls under gravity. **R** can recover the car to the road while preserving the tank level. Choose **Restart Route** to refill the tank and restore the battery. Jump charge refills on the ground.

Park at a signed flight fuel bay with the wheels down and use **G** or the **Refuel** button. Stay parked until the tank is full.

Open **Settings** from the title or pause menu to adjust master, motor and thruster, alpine ambience, and background music. “Velvet Orbit” loops at a default music setting of 60%. The browser starts sound when you start a drive or open Settings. The game saves your volume preferences for the next visit.

## Play with friends

1. Open **Multiplayer** to enter a public room. On a phone, choose your driver name and car colour on the first join. The server opens another public room when the current rooms fill.
2. Open the **Players online** button near the bottom of the screen to see who is in your room, edit your profile or copy a room invite. A room invite opens that particular room. Use **Private rooms** inside this panel to create a private room or join one by code.
3. In a public room, drive within 26 metres of another driver. Open **Players online** and choose **Challenge nearby driver**. When they accept, the room gets a 16-second signup window. The first six drivers, including the original pair, race on the separate Ridge Circuit. Spectators can follow the race on the screen beside the flight-fuel bay at Brienz Lakeside.
4. In a private room, the host can set a course, grid, lap count and countdown. The **Invite to race** action also starts a direct Ridge Circuit duel when the other driver accepts.

Public rooms default to 100 drivers. A host can set `ROADSTER_ROOM_CAPACITY` to a value from 2 to 100. In larger rooms, each browser receives poses for up to the 20 nearest drivers within 200 metres. Private rooms and their starting grids hold up to 12. Automated joins verified that a 101st driver opens the second room and a 201st opens the third. Live play with 100 browsers still needs a load test.

Names and paint colours appear on the live roster and on cars nearby. The server checks checkpoint order and altitude from the synchronized car poses. Traffic is simulated locally, and rooms last for the current server session.

For same-Wi-Fi play, start one Node server with both local and Wi-Fi listeners. Replace the example address with your PC’s Wi-Fi IPv4 address from `ipconfig`. The PC can open **localhost:8080**, and friends can open the Wi-Fi address or use the generated invite.

```powershell
$env:ROADSTER_LAN_HOST = '192.168.1.25'
node Builds/Web/serve.mjs
```

### Play from different networks

Give every player the same HTTPS address. The host creates a room in **Friends & races** and shares the invite URL. The room code is filled in when someone opens the invite.

For a temporary session, use a [Cloudflare Quick Tunnel](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/) to forward `http://127.0.0.1:8080`. Use the HTTPS address printed by the tunnel. The game server and tunnel must stay running during play. To copy public invites while playing from the local desktop address, set `ROADSTER_INVITE_URL` to the tunnel’s HTTPS address when starting Node.

For a persistent address, deploy the included `render.yaml` from this repository as a [Render Blueprint](https://render.com/docs/your-first-deploy). The same Node service serves the Web build and room API, with `/healthz` available for health checks. The host can also be any Node.js service configured to forward game assets and `/api/room` through the same HTTPS origin. Room state lives in the server process and resets when that process restarts.

## Mobile browser controls

Turn the phone sideways before starting. The fullscreen button on the rotate screen can request a landscape lock on browsers that support it. Steer with the right joystick. The left **GO** and **BRAKE** buttons control acceleration and service braking. Hold **BRAKE** at a stop to reverse. The right-side **H BRAKE** works independently for drifting and burnouts. In flight, **JUMP** and **H BRAKE** become **UP** and **DOWN**. **RESET** sits at the top right. Driving mode and the refuel action appear near the bottom edge.

The mobile Web player uses a sharper canvas on high-density displays. It reduces the 3D render scale during sustained slowdowns while keeping the HUD at the canvas resolution. **Settings → Pedestrian Density** sets the local crowd size.

**Settings → Mobile Joysticks** cycles through **Auto**, **On** and **Off**. Auto enables the layout on mobile or when the game detects touch. Choose On to show it on any screen.

## Build and play in a browser

In Unity, choose **File → Build Profiles → Web → Switch Platform**, then choose **Roadster → Build Web Prototype** to export to `Builds/Web`. Unity's **Build and Run** also works using the Brienz scene. Serve the export over HTTP so Unity can load its WebAssembly files. [Unity Web build guide](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-building.html)

From a checkout with the Web export, run the following with Node.js and open [localhost:8080](http://localhost:8080). If the export is missing, generate it in Unity using the steps above.

```powershell
node Builds/Web/serve.mjs
```

For CI or a local batch build on Windows:

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
Start-Process -FilePath $editor -Wait -WindowStyle Hidden -ArgumentList '-batchmode -nographics -quit -projectPath "." -buildTarget WebGL -executeMethod RoadsterEditor.PrototypeBuild.BuildWeb -logFile "web-build.log"'
```

The Web export ships with gzip-compressed data, JavaScript and WebAssembly. The bundled server supplies the native compression headers and revalidates unchanged files. If you host the export elsewhere, serve the `.gz` files with `Content-Encoding: gzip` and the WebAssembly file with `Content-Type: application/wasm`. [Unity server configuration](https://docs.unity3d.com/es/current/Manual/Webgl-Server-configuration-for-WebAssembly-streaming.html)

The Web player can lower the 3D render resolution during sustained slowdowns. The menus and HUD stay at the canvas resolution. See the [development log](Documentation/DevelopmentLog.md) and [expansion roadmap](Documentation/ExpansionRoadmap.md).

## Android prototype

The [Phase 9 Android APK](Builds/Android/RoadsterWorldTour.apk) is for testing on ARM64 devices running Android 8.0 (API 26) or later. It uses Unity’s local test signing and contains the original two-stick controls. Rebuild from the current Unity project to include the newer Swiss districts and the revised touch layout.

Install the APK with `adb install -r Builds/Android/RoadsterWorldTour.apk` while an Android device or an ARM64-compatible emulator is connected.

To rebuild it, install **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** for Unity 6000.6.11f1 through Unity Hub. Switch to Android in **File → Build Profiles**, then choose **Roadster → Build Android Prototype**. For a batch build on Windows, use the following from the repository root.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
New-Item -ItemType Directory -Path Logs -Force | Out-Null
Start-Process -FilePath $editor -Wait -WindowStyle Hidden -ArgumentList '-batchmode -nographics -quit -projectPath "." -buildTarget Android -executeMethod RoadsterEditor.PrototypeBuild.BuildAndroid -logFile "Logs/phase9-android.log"'
```


