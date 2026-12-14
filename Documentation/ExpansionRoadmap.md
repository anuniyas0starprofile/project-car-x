# Roadster World Tour expansion

This roadmap follows the original Web verification and Android preparation milestones. The three connected Bernese Alps routes remain the starting region for the expanded single-player game.

1. Finish platform verification. The Web player has been tested with keyboard and touch controls, and the native Android APK shares the same driving inputs. Check the build on a physical Android device before treating Android support as complete.
2. Grow the Swiss region. Stream road and terrain sections as the player travels. Add a recognizable city district, highway approaches and rural connections. Keep save points, fuel bays and flight recovery working across region boundaries.
3. Add traffic and world conditions. Start with ground traffic on a road graph, then add air traffic after takeoff and landing rules are stable. Add weather and time of day with performance budgets for browsers and phones.
4. Add the world map and a second region. Support route selection and navigation between regions. Build the first Indian routes around Kerala, then use the same region structure for additional cities and countries.
5. Prototype multiplayer after the single-player game is stable. Verify driving and flight synchronization in a small region before considering a larger shared world. Expand native mobile coverage alongside device testing.

The Windows development machine has Unity Android Build Support, the SDK, NDK and OpenJDK. The ARM64 APK installs and runs on the Android emulator. A physical-device installation and performance pass are still pending.

For device testing, use the APK or open `Assets/Scenes/Switzerland/Brienz.unity` in Unity and switch to an Android Build Profile. On the phone, verify two-thumb driving, pause and resume, flight, recovery and refueling in both orientations.
