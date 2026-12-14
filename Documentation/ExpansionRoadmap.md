# Roadster World Tour expansion

This roadmap follows the original Web verification and Android preparation milestones. The Bernese Alps region now includes Interlaken, linked to the lakeside loop by two roads.

1. Finish platform verification. The Web player has been tested with keyboard and touch controls, and the native Android APK shares the same driving inputs. Check the build on a physical Android device before treating Android support as complete.
2. Grow the Swiss region. The first Interlaken district includes a station, a green, six city streets and two countryside approaches. Add road and terrain streaming as the region grows, and keep fuel bays and flight recovery working across region boundaries.
3. Add traffic and world conditions. Start with ground traffic on a road graph, then add air traffic after takeoff and landing rules are stable. Add weather and time of day with performance budgets for browsers and phones.
4. Add the world map and a second region. Support route selection and navigation between regions. Build the first Indian routes around Kerala, then use the same region structure for additional cities and countries.
5. Prototype multiplayer after the single-player game is stable. Verify driving and flight synchronization in a small region before considering a larger shared world. Expand native mobile coverage alongside device testing.

The Windows development machine has Unity Android Build Support, the SDK, NDK and OpenJDK. The ARM64 APK installs and runs on the Android emulator. A physical-device installation and performance pass are still pending.

For device testing, use the APK or open `Assets/Scenes/Switzerland/Brienz.unity` in Unity and switch to an Android Build Profile. On the phone, verify two-thumb driving, pause and resume, flight, recovery and refueling in both orientations.
