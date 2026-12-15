# Roadster World Tour expansion

This roadmap follows the original Web verification and Android preparation milestones. The Bernese Alps region now includes Interlaken, linked to the lakeside loop by two roads.

1. Finish platform verification. The Web player has been tested with keyboard and touch controls, and the native Android APK shares the same driving inputs. Check the build on a physical Android device before treating Android support as complete.
2. Grow the Swiss region. Interlaken, Zürich Quarter, Lucerne Old Town, and Sandstone Dunes share one road network. Extend navigable world streaming as the region grows.
3. Grow traffic and world conditions. The current build has local street traffic, cyclists, animated pedestrians, pedestrian signals, and a day and weather cycle. Expand ground traffic routing and junction behaviour, then build AI flying traffic.
4. Expand the Swiss map into a global destination selector. Build the first Indian routes around Kerala, then use the same region structure for additional cities and countries.
5. Grow multiplayer. The Web prototype supports named rooms, synchronized car poses, and private head-to-head races. Upcoming work includes configurable races, reconnecting to a session, dedicated hosting and a shared traffic simulation.

[Development Prompt 3's Phase A audit](DevelopmentPrompt3Audit.md) records the current Swiss road, collision, multiplayer and visual findings, with the corresponding phase for each fix.

The Windows development machine has Unity Android Build Support, the SDK, NDK and OpenJDK. The ARM64 APK installs and runs on the Android emulator. A physical-device installation and performance pass are still pending.

For device testing, use the APK or open `Assets/Scenes/Switzerland/Brienz.unity` in Unity and switch to an Android Build Profile. On the phone, verify two-thumb driving, pause and resume, flight, recovery and refueling in both orientations.
