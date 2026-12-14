# Roadster: World Tour

A Unity 6 / URP free-drive prototype set in a compact, fictionalized version of the Bernese Alps. Three roads share one map, and four signed junctions let you change routes while driving.

| Start | Road | What to explore |
| --- | --- | --- |
| **1** or **Enter** | Brienz Lakeside | Lake Brienz, the bridge and the original road tunnel |
| **2** | Axalp Pass | A mountain climb, switchback and viewpoint pullout |
| **3** | Meiringen Valley | A gentler valley route through meadows and past a chalet village |

The minimap uses cyan for Brienz, lavender for Axalp and green for Meiringen. The amber marker shows your position and its white tip shows your heading. **R** recovers to the nearest road. To choose a different starting point, pause and select **Return to Title**.

## Play in Unity

1. In Unity Hub, add this repository folder as a local project. Open it with **Unity 6000.6.11f1** and install **Web Build Support** for that Editor if the module is missing.
2. Open **Roadster → Open Swiss Prototype**, then press **Play**. The scene is also available at `Assets/Scenes/Switzerland/Brienz.unity`.
3. Select a route on the title screen or press **Enter** to begin at Brienz.

| Action | Control |
| --- | --- |
| Accelerate / steer | W / A / D or arrow keys |
| Brake / reverse | S or Down. Hold through the stop to reverse. |
| Thruster jump | Space while the wheels are on the ground. |
| Toggle experimental flight / assisted landing | F. Leave the tunnel before taking off. |
| Ascend / descend in flight | Q / E. Release both keys to hover. |
| Switch chase / bonnet camera | C |
| Recover to the nearest road segment | R |
| Pause / resume | Esc or P |
| Toggle sound | M |

Use W/S to fly forward or backward and A/D to turn. Release the drive controls to slow into a hover. During an assisted landing, steer gently with WASD. If the HUD asks you to move over land, fly to dry ground before trying to touch down.

**Experimental flight is fictional.** Sustained flight and assisted landing consume a separate tank of flight fuel in addition to drawing from the drive battery. A full tank provides about 55 seconds of stationary hover. Climbing and moving under thrust use it faster. Start landing when the HUD warns that fuel is low. At zero fuel the thrusters shut off and the car falls under gravity. **R** can recover the car to the road while preserving the tank level. Choose **Restart Route** to refill the tank and restore the battery. Jump charge refills on the ground.

Open **Audio Settings** from the title or pause menu to adjust master, motor and thruster, and alpine ambience levels. The browser starts sound after you interact with the game and saves audio preferences for the next visit.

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

The Web player can lower the 3D render resolution during sustained slowdowns. The menus and HUD stay at the canvas resolution. Build and test details are in the [development log](Documentation/DevelopmentLog.md).


