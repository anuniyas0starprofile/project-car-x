# Roadster: World Tour

A Unity 6 / URP free-drive prototype set in a compact, fictionalized version of the Bernese Alps. The 3.13 km network connects Brienz, Axalp, and Meiringen to an Interlaken district with six city streets.

| Start | Road | What to explore |
| --- | --- | --- |
| **1** or **Enter** | Brienz Lakeside | Lake Brienz, the bridge and the original road tunnel |
| **2** | Axalp Pass | A mountain climb, switchback and viewpoint pullout |
| **3** | Meiringen Valley | A gentler valley route through meadows and past a chalet village |
| **4** | Interlaken | Enter on the north approach, then explore the station, townhouses and the Höhematte green |

The minimap uses cyan for Brienz, lavender for Axalp, green for Meiringen, and gold for Interlaken and its two approaches. Pink markers show flight fuel stops. The amber marker shows your position and its white tip shows your heading. **R** recovers to the nearest road. To choose a different starting point, pause and select **Return to Title**.

## Play in Unity

1. In Unity Hub, add this repository folder as a local project. Open it with **Unity 6000.6.11f1** and install **Web Build Support** for that Editor if the module is missing.
2. Open **Roadster → Open Swiss Prototype**, then press **Play**. The scene is also available at `Assets/Scenes/Switzerland/Brienz.unity`.
3. Select a route on the title screen or press **Enter** to begin at Brienz.

| Action | Control |
| --- | --- |
| Accelerate / steer | W / A / D or arrow keys |
| Brake / reverse | S or Down. Hold through the stop to reverse. |
| Rear-wheel handbrake | Hold H on the road. |
| Thruster jump | Space while the wheels are on the ground. |
| Toggle experimental flight / assisted landing | F. Leave the tunnel before taking off. |
| Ascend / descend in flight | Q / E. Release both keys to hover. |
| Switch chase / bonnet camera | C |
| Recover to the nearest road segment | R |
| Refuel the flight tank | Stop at a marked fuel bay and press G. |
| Pause / resume | Esc or P |
| Toggle sound | M |

Use W/S to fly forward or backward and A/D to turn. Release the drive controls to slow into a hover. During an assisted landing, steer gently with WASD. If the HUD asks you to move over land, fly to dry ground before trying to touch down.

**Experimental flight is fictional.** Sustained flight and assisted landing consume a separate tank of flight fuel in addition to drawing from the drive battery. A full tank provides about 55 seconds of stationary hover. Climbing and moving under thrust use it faster. Start landing when the HUD warns that fuel is low. At zero fuel the thrusters shut off and the car falls under gravity. **R** can recover the car to the road while preserving the tank level. Choose **Restart Route** to refill the tank and restore the battery. Jump charge refills on the ground.

Each route has a signed roadside flight fuel bay. Park with the wheels down and use **G** or the **Refuel** button. Stay parked until the tank is full.

Open **Settings** from the title or pause menu to adjust master, motor and thruster, alpine ambience, and background music. “Velvet Orbit” loops at a default music setting of 60%. The browser starts sound when you start a drive or open Settings. The game saves your volume preferences for the next visit.

## Mobile browser controls

The Web build includes two touch joysticks. Use the left stick to steer and move the right stick up to accelerate or down to brake and reverse. In flight, the right stick moves you forward or backward. Use the buttons between the sticks for jump, flight, handbrake and recovery. In flight, the jump and handbrake buttons become ascend and descend controls. A refuel button appears when you park at a fuel bay.

**Settings → Mobile Joysticks** cycles through **Auto**, **On** and **Off**. Auto enables the layout on mobile or when the game detects touch. Choose On to show it on any screen.

To open a local build on a phone, connect the phone and PC to the same Wi-Fi. Run `ipconfig` on the PC to find the Wi-Fi adapter's IPv4 address. In a new PowerShell window, set `ROADSTER_HOST` to that address and run the server on a separate port. For example, if your PC's address is `192.168.1.25`, run the following and open `http://192.168.1.25:8081/` on the phone.

```powershell
$env:ROADSTER_HOST = '192.168.1.25'
$env:ROADSTER_PORT = '8081'
node Builds/Web/serve.mjs
```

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

The [Phase 9 Android APK](Builds/Android/RoadsterWorldTour.apk) is for testing on ARM64 devices running Android 8.0 (API 26) or later. It uses Unity’s local test signing. The same two joysticks and flight buttons work in portrait and landscape. **Settings → Mobile Joysticks** also works on Android. Rebuild from Unity to include Interlaken in an Android APK.

Install the APK with `adb install -r Builds/Android/RoadsterWorldTour.apk` while an Android device or an ARM64-compatible emulator is connected.

To rebuild it, install **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** for Unity 6000.6.11f1 through Unity Hub. Switch to Android in **File → Build Profiles**, then choose **Roadster → Build Android Prototype**. For a batch build on Windows, use the following from the repository root.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
New-Item -ItemType Directory -Path Logs -Force | Out-Null
Start-Process -FilePath $editor -Wait -WindowStyle Hidden -ArgumentList '-batchmode -nographics -quit -projectPath "." -buildTarget Android -executeMethod RoadsterEditor.PrototypeBuild.BuildAndroid -logFile "Logs/phase9-android.log"'
```


