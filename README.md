# Android XR Starter Kit for XREAL AURA

[日本語](./README.ja.md)

A Unity starter project for XREAL AURA on Android XR, with ten sample scenes covering hand tracking, spatial UI, camera and depth sensing, and Compute Puck input. It uses OpenXR, XR Interaction Toolkit, and the Universal Render Pipeline (URP).

| [Objects, hands, and UI (0–2)](https://youtu.be/52wZrd1oV24) | [Camera, occlusion, and tracking (3–5)](https://youtu.be/FxXNzq-5ClU) |
| --- | --- |
| [![Android XR Starter Sample demo video](https://img.youtube.com/vi/52wZrd1oV24/maxresdefault.jpg)](https://youtu.be/52wZrd1oV24) | [![Android XR Starter Sample ver.2 demo video](https://i.ytimg.com/vi/FxXNzq-5ClU/maxresdefault.jpg)](https://youtu.be/FxXNzq-5ClU) |

| [Depth point clouds (6–7)](https://youtu.be/5Tn0rGXJKUk) | [Compute Puck pointer (8–9)](https://youtu.be/4E2yk_6i3gQ) |
| --- | --- |
| [![Android XR depth point cloud and camera color demo video](https://img.youtube.com/vi/5Tn0rGXJKUk/maxresdefault.jpg)](https://youtu.be/5Tn0rGXJKUk) | [![Android XR Compute Puck pointer demo video](https://img.youtube.com/vi/4E2yk_6i3gQ/maxresdefault.jpg)](https://youtu.be/4E2yk_6i3gQ) |

## Sample scenes

Open a scene from `Assets/Scenes` in the `OpenXR-Sample` Unity project.

| Scene | What to try |
| --- | --- |
| [`0-ShowObject`](./OpenXR-Sample/Assets/Scenes/0-ShowObject.unity) | Check that a virtual cube appears in your surroundings. |
| [`1-ObjectManipulation`](./OpenXR-Sample/Assets/Scenes/1-ObjectManipulation.unity) | Move and rotate the cube with one hand, or resize it in place with both hands. |
| [`2-UI`](./OpenXR-Sample/Assets/Scenes/2-UI.unity) | Use a button to show or hide the cube and the spatial keyboard to update its label. |
| [`3-CameraImage`](./OpenXR-Sample/Assets/Scenes/3-CameraImage.unity) | View the live camera feed, available cameras, and image resolution. |
| [`4-Occlusion`](./OpenXR-Sample/Assets/Scenes/4-Occlusion.unity) | Move the cube into a real wall to see the wall hide the part inside it. |
| [`5-ImageTracking`](./OpenXR-Sample/Assets/Scenes/5-ImageTracking.unity) | Display the marker on a screen and watch the cube follow it. [Marker image](./OpenXR-Sample/Assets/ImageTracking/Markers/logo.png) |
| [`6-DepthPointCloud`](./OpenXR-Sample/Assets/Scenes/6-DepthPointCloud.unity) | View a distance-colored point cloud and freeze it to inspect a single frame. |
| [`7-RgbDepthAlignment`](./OpenXR-Sample/Assets/Scenes/7-RgbDepthAlignment.unity) | Use **Camera color** to switch the point cloud between camera and depth colors. |
| [`8-PuckInputLog`](./OpenXR-Sample/Assets/Scenes/8-PuckInputLog.unity) | Inspect trackpad clicks, scrolling, and puck motion on screen and in logcat. |
| [`9-PuckPointer`](./OpenXR-Sample/Assets/Scenes/9-PuckPointer.unity) | Aim the ray by tilting the puck, then click the trackpad to pick up a cube and click again to drop it. |

Grant the requested permissions in scenes 3–7. For scenes 8–9, check that **Android Mouse Interaction Profile** is enabled in the Android OpenXR settings.

<details>
<summary>Scene controls and settings</summary>

- **5 · Image tracking** — By default, the cube stays at its last pose when tracking is lost. You can set it to hide in the Inspector.
- **6–7 · Depth** — The depth colors run from blue at 0.3 m to red at 2.5 m. The preview panel follows your head. Use **Smoothing** to toggle temporal smoothing and **Measuring / Stopped** to freeze or resume the depth view. In scene 7, freezing also captures the current camera colors.
- **8 · Puck input** — Taps, presses, and long presses arrive as click down/up events. Two-finger scrolls report duration in frames and scroll deltas. Filter logcat by `[PuckInput]`.
- **9 · Puck pointer** — The ray turns yellow over a cube and green while you carry it (click again to drop it). To correct heading drift, aim at empty space and hold the trackpad for one second. Adjust **Puck Forward Axis** in the Inspector if the ray points off-axis.

</details>

## Requirements

- Unity Hub and Unity 6.6 (`6000.6.12f1`). [Unity Editor download](https://unity.com/releases/editor/whats-new/6000.6.12f1)
- **Android Build Support**, including **Android SDK & NDK Tools** and **OpenJDK**, installed through Unity Hub. [Android XR project setup](https://developer.android.com/develop/xr/unity/setup)
- XREAL AURA glasses, the Compute Puck, and a data-capable USB-C cable for on-device testing.

## Open the project

```sh
git clone https://github.com/TakashiYoshinaga/AndroidXR-StarterKit.git
```

Add `AndroidXR-StarterKit/OpenXR-Sample` from disk in Unity Hub and open it. Let Unity finish resolving packages and importing assets on the first launch.

A fresh clone opens on the regular **Android** platform, because the active build profile is saved in the `Library` folder, which isn’t part of the repository. While the project is on that platform, the Unity OpenXR Android XR package turns off some of the Android XR features. After the first launch, switch to the included **Android XR** profile once:

1. Go to **File → Build Profiles** and select **Android XR** under **Build Profiles**.
2. If the profile shows **Android XR is currently disabled**, click **Enable Platform**. Then click **Switch Profile**.

   <img src="./docs/images/enable-android-xr-platform.png" alt="Build Profiles window with the Android XR profile selected, showing Android XR is currently disabled and the Enable Platform button" width="600">

3. Go to **Edit → Project Settings → XR Plug-in Management → OpenXR**, open the **Android** tab, and check that **Android XR Support**, **Hand Interaction Profile**, and **Foveated Rendering** are turned on. Turn on any that are off.

You only need to do this again if you delete the `Library` folder.

## Build and run on XREAL AURA

1. In Unity’s **Project** window, open the scene you want to try from `Assets/Scenes`. For your first build, open `0-ShowObject`.
2. Go to **File → Build Profiles** and check that the included **Android XR** profile is active. If it isn’t, follow the steps in [Open the project](#open-the-project).
3. The build scene list starts empty. In the profile, use **Add Settings → Scene List**, then click **Add Open Scenes**. Keep only the scene you want to launch enabled in the list. [Unity scene list guide](https://docs.unity3d.com/6000.6/Documentation/Manual/build-profile-scene-list.html)
4. Enable **USB debugging** in the AURA developer options. Keep the glasses plugged into the Compute Puck and connect your computer to the puck’s charging port with a data-capable USB-C cable. Accept the USB debugging prompt on the device if it appears. [XREAL device setup guide](https://tutorials.xreal.com/docs/aura/developers/getting-started/)
5. Select the device under **Run Device** and click **Build and Run** to build, install, and launch the APK. To try another sample, add its scene to the list, enable only that scene, and build again. [Unity Android build guide](https://docs.unity3d.com/6000.6/Documentation/Manual/android-BuildProcess.html)

## Sample scripts

The scripts in `Assets/Scripts` were written for this starter kit. Reuse them as needed in your own app.

<details>
<summary>Browse the scripts</summary>

| Script | What it does |
| --- | --- |
| [`TwoHandsScaleController.cs`](./OpenXR-Sample/Assets/Scripts/TwoHandsScaleController.cs) | Keeps rotation fixed during two-handed scaling, with an option to lock position. |
| [`ToggleCubeVisibility.cs`](./OpenXR-Sample/Assets/Scripts/ToggleCubeVisibility.cs) | Toggles an object’s visibility from a UI button. |
| [`ShowInputText.cs`](./OpenXR-Sample/Assets/Scripts/ShowInputText.cs) | Copies text from the input field to the cube’s label as you type. |
| [`CameraAccess.cs`](./OpenXR-Sample/Assets/Scripts/CameraAccess.cs) | Requests camera access, displays the selected feed, and reports camera details. |
| [`OcclusionEnabler.cs`](./OpenXR-Sample/Assets/Scripts/OcclusionEnabler.cs) | Enables AR Occlusion Manager after permission is granted. |
| [`ImageTrackingEnabler.cs`](./OpenXR-Sample/Assets/Scripts/ImageTrackingEnabler.cs) | Enables AR Tracked Image Manager after permission is granted. |
| [`TrackedImageFollower.cs`](./OpenXR-Sample/Assets/Scripts/TrackedImageFollower.cs) | Makes an object follow a named marker from the reference image library. |
| [`DepthPointCloud.cs`](./OpenXR-Sample/Assets/Scripts/DepthPointCloud.cs) | Renders environment depth as a world-space point cloud. [Point cloud shader](./OpenXR-Sample/Assets/Shaders/DepthPointCloud.shader) |
| [`DepthImagePanel.cs`](./OpenXR-Sample/Assets/Scripts/DepthImagePanel.cs) | Shows a distance-colored depth preview that follows your head. [Depth preview shader](./OpenXR-Sample/Assets/Shaders/DepthImage.shader) |
| [`DepthControls.cs`](./OpenXR-Sample/Assets/Scripts/DepthControls.cs) | Toggles temporal smoothing and freezes or resumes the depth view. |
| [`RgbDepthAlignment.cs`](./OpenXR-Sample/Assets/Scripts/RgbDepthAlignment.cs) | Projects camera colors onto the depth point cloud. |
| [`PuckInputLogger.cs`](./OpenXR-Sample/Assets/Scripts/PuckInputLogger.cs) | Reports Compute Puck input and sensor data on screen and in logcat. |
| [`PuckPointer.cs`](./OpenXR-Sample/Assets/Scripts/PuckPointer.cs) | Drives a ray from `AndroidGameRotationVector` and moves cubes with trackpad clicks. |

Scene 7 uses provisional XREAL AURA camera calibration values. Adjust the camera delay in the Inspector to match the camera frame to an earlier head pose. [xrblocks calibration source](https://github.com/google/xrblocks/blob/main/src/camera/AuraCameraParams.ts)

</details>

## License

The original project code is released under the [MIT License](./LICENSE).

Unity sample assets are included under `OpenXR-Sample/Assets/Samples`. See the respective package terms for [XR Interaction Toolkit](https://unity.com/legal/licenses/unity-companion-license) and [XR Hands](https://unity.com/legal/licenses/unity-package-distribution-license).

The occlusion shaders in `OpenXR-Sample/Assets/Shaders/Occlusion` are copied unmodified from [AR Foundation Samples](https://github.com/Unity-Technologies/arfoundation-samples) (branch `6.6`) by Unity Technologies, and are licensed under the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license). See [`LICENSE.md`](./OpenXR-Sample/Assets/Shaders/Occlusion/LICENSE.md) in that folder.
