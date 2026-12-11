# XREAL AURA 向け Android XR スターターキット

[English](./README.md)

XREAL AURA 向けの Android XR アプリ開発を始めるための Unity プロジェクトです。10 のサンプルシーンで、ハンドトラッキング、空間 UI、カメラ映像と深度、Compute Puck の入力を試せます。OpenXR、XR Interaction Toolkit、Universal Render Pipeline（URP）を使用しています。

| [3D 表示・手の操作・UI（0〜2）](https://youtu.be/52wZrd1oV24) | [カメラ・遮蔽・画像追跡（3〜5）](https://youtu.be/FxXNzq-5ClU) |
| --- | --- |
| [![Android XR スターターサンプルのデモ動画（YouTube）](https://img.youtube.com/vi/52wZrd1oV24/maxresdefault.jpg)](https://youtu.be/52wZrd1oV24) | [![Android XR スターターサンプル ver.2 のデモ動画（YouTube）](https://i.ytimg.com/vi/FxXNzq-5ClU/maxresdefault.jpg)](https://youtu.be/FxXNzq-5ClU) |

| [深度点群（6〜7）](https://youtu.be/5Tn0rGXJKUk) | [Compute Puck のポインター（8〜9）](https://youtu.be/4E2yk_6i3gQ) |
| --- | --- |
| [![Android XR デプス点群とカラー化のデモ動画（YouTube）](https://img.youtube.com/vi/5Tn0rGXJKUk/maxresdefault.jpg)](https://youtu.be/5Tn0rGXJKUk) | [![Android XR Compute Puck ポインターのデモ動画（YouTube）](https://img.youtube.com/vi/4E2yk_6i3gQ/maxresdefault.jpg)](https://youtu.be/4E2yk_6i3gQ) |

## サンプルシーン

`OpenXR-Sample` を Unity で開き、`Assets/Scenes` から試したいシーンを選びます。

| シーン | 試せること |
| --- | --- |
| [`0-ShowObject`](./OpenXR-Sample/Assets/Scenes/0-ShowObject.unity) | 周囲の空間に仮想のキューブが表示されることを確認します。 |
| [`1-ObjectManipulation`](./OpenXR-Sample/Assets/Scenes/1-ObjectManipulation.unity) | 片手でキューブを移動・回転し、両手では位置と向きを保ったまま拡大・縮小します。 |
| [`2-UI`](./OpenXR-Sample/Assets/Scenes/2-UI.unity) | ボタンでキューブの表示を切り替え、空間キーボードでラベルを更新します。 |
| [`3-CameraImage`](./OpenXR-Sample/Assets/Scenes/3-CameraImage.unity) | カメラ映像、利用できるカメラの一覧、画像の解像度を確認します。 |
| [`4-Occlusion`](./OpenXR-Sample/Assets/Scenes/4-Occlusion.unity) | キューブを実際の壁にめり込ませ、壁に入った部分が隠れることを確認します。 |
| [`5-ImageTracking`](./OpenXR-Sample/Assets/Scenes/5-ImageTracking.unity) | マーカーを画面に表示すると、キューブがマーカーに追従します。[マーカー画像](./OpenXR-Sample/Assets/ImageTracking/Markers/logo.png) |
| [`6-DepthPointCloud`](./OpenXR-Sample/Assets/Scenes/6-DepthPointCloud.unity) | 距離を色で表した点群を表示し、更新を止めて計測結果を観察します。 |
| [`7-RgbDepthAlignment`](./OpenXR-Sample/Assets/Scenes/7-RgbDepthAlignment.unity) | **Camera color** で、点群の色をカメラ画像の色と距離に応じた色に切り替えます。 |
| [`8-PuckInputLog`](./OpenXR-Sample/Assets/Scenes/8-PuckInputLog.unity) | トラックパッドのクリック・スクロールと Puck の動きを、画面と logcat で確認します。 |
| [`9-PuckPointer`](./OpenXR-Sample/Assets/Scenes/9-PuckPointer.unity) | Puck の向きでレイを操作し、トラックパッドをクリックしてキューブを持ち上げ、もう一度クリックして置きます。 |

シーン 3〜7 では、実機に表示される権限リクエストを許可してください。シーン 8〜9 では、Android の OpenXR 設定で **Android Mouse Interaction Profile** が有効になっているか確認してください。

<details>
<summary>シーンごとの操作と設定</summary>

- **5 · 画像追跡**　初期設定では、マーカーを見失うとキューブが最後の位置と向きにとどまります。見失ったときに非表示にする設定も Inspector で選べます。
- **6〜7 · 深度**　深度の色は 0.3 m の青から 2.5 m の赤まで変化し、プレビューは頭の動きに追従します。**Smoothing** で平滑化を切り替え、**Measuring / Stopped** で深度表示の更新を停止・再開します。シーン 7 では停止時にカメラ画像の色も固定されます。
- **8 · Puck 入力**　タップ、押し込み、長押しは、いずれもクリックの押下・解放として届きます。2 本指スクロールでは継続フレーム数と移動量を確認できます。logcat では `[PuckInput]` で絞り込めます。
- **9 · Puck ポインター**　レイはキューブに当たると黄色、つかんでいる間は緑になります（もう一度クリックすると置きます）。向きが徐々にずれたときは、キューブのない場所にレイを向けてトラックパッドを 1 秒長押しすると、視線の方向に合わせ直せます。レイの動く軸が合わない場合は、Inspector の **Puck Forward Axis** を調整します。

</details>

## 必要な環境

- Unity Hub と Unity 6.6（`6000.6.12f1`）。[Unity エディターのダウンロード](https://unity.com/releases/editor/whats-new/6000.6.12f1)
- Unity Hub で **Android Build Support** と、その配下の **Android SDK & NDK Tools**、**OpenJDK** をインストールしてください。[Android XR 向け Unity プロジェクトの設定](https://developer.android.com/develop/xr/unity/setup?hl=ja)
- 実機で試すには、XREAL AURA グラス、Compute Puck、データ転送対応の USB-C ケーブルが必要です。

## プロジェクトを開く

```sh
git clone https://github.com/TakashiYoshinaga/AndroidXR-StarterKit.git
```

Unity Hub で `AndroidXR-StarterKit/OpenXR-Sample` フォルダーをディスクから追加して開きます。初回はパッケージの取得とアセットのインポートが完了するまで待ちます。

clone した直後のプロジェクトは、通常の **Android** プラットフォームで開きます。使用中のビルドプロファイルは、リポジトリに含まれない `Library` フォルダーに保存されるためです。このプラットフォームのままだと、Unity OpenXR Android XR パッケージが Android XR の機能の一部を無効にします。初回の起動後に一度だけ、同梱の **Android XR** プロファイルに切り替えます。

1. **File → Build Profiles** を開き、**Build Profiles** の **Android XR** を選択します。
2. プロファイルに **Android XR is currently disabled** と表示されたら、**Enable Platform** をクリックします。続けて **Switch Profile** をクリックします。

   <img src="./docs/images/enable-android-xr-platform.png" alt="Android XR プロファイルを選択した Build Profiles ウィンドウ。Android XR is currently disabled と Enable Platform ボタンが表示されている" width="600">

3. **Edit → Project Settings → XR Plug-in Management → OpenXR** を開き、**Android** タブで **Android XR Support**、**Hand Interaction Profile**、**Foveated Rendering** が有効になっているか確認します。無効のものがあれば有効にします。

`Library` フォルダーを削除しないかぎり、この手順を繰り返す必要はありません。

## XREAL AURA でビルドして実行する

1. Unity の **Project** ウィンドウで、`Assets/Scenes` から試したいシーンを開きます。最初は `0-ShowObject` を開きます。
2. **File → Build Profiles** を開き、同梱の **Android XR** プロファイルが使用中になっているか確認します。なっていなければ、[プロジェクトを開く](#プロジェクトを開く)の手順を行います。
3. 初期状態ではビルド対象のシーン一覧は空です。プロファイルで **Add Settings → Scene List** を選び、**Add Open Scenes** をクリックします。一覧では起動したいシーンだけを有効にします。[Unity のシーン一覧ガイド](https://docs.unity3d.com/6000.6/Documentation/Manual/build-profile-scene-list.html)
4. AURA の開発者向けオプションで **USB デバッグ**を有効にします。グラスを Compute Puck につないだ状態で、パソコンと Puck の充電ポートをデータ転送対応の USB-C ケーブルで接続します。実機に USB デバッグの確認が表示されたら許可します。[XREAL の実機セットアップガイド](https://tutorials.xreal.com/docs/aura/developers/getting-started/)
5. **Run Device** で実機を選び、**Build and Run** をクリックして APK のビルド、インストール、起動を行います。別のサンプルを試すときは、そのシーンを一覧に追加し、そのシーンだけを有効にして再ビルドします。[Unity の Android ビルドガイド](https://docs.unity3d.com/6000.6/Documentation/Manual/android-BuildProcess.html)

## サンプルスクリプト

`Assets/Scripts` にあるスターターキット独自の補助スクリプトは、用途に応じて自分のアプリで再利用できます。

<details>
<summary>スクリプト一覧を開く</summary>

| スクリプト | 役割 |
| --- | --- |
| [`TwoHandsScaleController.cs`](./OpenXR-Sample/Assets/Scripts/TwoHandsScaleController.cs) | 両手で拡大・縮小するときに向きを固定し、設定に応じて位置も固定します。 |
| [`ToggleCubeVisibility.cs`](./OpenXR-Sample/Assets/Scripts/ToggleCubeVisibility.cs) | UI のボタンからオブジェクトの表示・非表示を切り替えます。 |
| [`ShowInputText.cs`](./OpenXR-Sample/Assets/Scripts/ShowInputText.cs) | 入力欄の文字をキューブのラベルに逐次反映します。 |
| [`CameraAccess.cs`](./OpenXR-Sample/Assets/Scripts/CameraAccess.cs) | カメラ権限を要求し、選んだカメラの映像とカメラ情報を表示します。 |
| [`OcclusionEnabler.cs`](./OpenXR-Sample/Assets/Scripts/OcclusionEnabler.cs) | 権限の許可後に AR Occlusion Manager を有効にします。 |
| [`ImageTrackingEnabler.cs`](./OpenXR-Sample/Assets/Scripts/ImageTrackingEnabler.cs) | 権限の許可後に AR Tracked Image Manager を有効にします。 |
| [`TrackedImageFollower.cs`](./OpenXR-Sample/Assets/Scripts/TrackedImageFollower.cs) | 参照画像ライブラリ内で名前を指定したマーカーにオブジェクトを追従させます。 |
| [`DepthPointCloud.cs`](./OpenXR-Sample/Assets/Scripts/DepthPointCloud.cs) | 環境深度をワールド空間の点群として描画します。[点群シェーダー](./OpenXR-Sample/Assets/Shaders/DepthPointCloud.shader) |
| [`DepthImagePanel.cs`](./OpenXR-Sample/Assets/Scripts/DepthImagePanel.cs) | 距離で色分けした深度画像を、頭に追従するパネルに表示します。[深度表示シェーダー](./OpenXR-Sample/Assets/Shaders/DepthImage.shader) |
| [`DepthControls.cs`](./OpenXR-Sample/Assets/Scripts/DepthControls.cs) | 時間方向の平滑化を切り替え、深度表示の更新を停止・再開します。 |
| [`RgbDepthAlignment.cs`](./OpenXR-Sample/Assets/Scripts/RgbDepthAlignment.cs) | カメラ画像の色を深度点群に投影します。 |
| [`PuckInputLogger.cs`](./OpenXR-Sample/Assets/Scripts/PuckInputLogger.cs) | Compute Puck の入力とセンサー情報を画面と logcat に出力します。 |
| [`PuckPointer.cs`](./OpenXR-Sample/Assets/Scripts/PuckPointer.cs) | `AndroidGameRotationVector` でレイを制御し、トラックパッドのクリックでキューブを動かします。 |

シーン 7 は XREAL AURA 向けの暫定的なカメラ較正値を使います。カメラ画像の撮影時点と頭の姿勢を合わせるための遅延は Inspector で調整できます。[xrblocks の較正値](https://github.com/google/xrblocks/blob/main/src/camera/AuraCameraParams.ts)

</details>

## ライセンス

本プロジェクトのオリジナルコードは [MIT License](./LICENSE) で公開しています。

`OpenXR-Sample/Assets/Samples` に含まれる Unity のサンプルアセットについては、[XR Interaction Toolkit](https://unity.com/legal/licenses/unity-companion-license) と [XR Hands](https://unity.com/legal/licenses/unity-package-distribution-license) の各パッケージのライセンス条件を参照してください。

`OpenXR-Sample/Assets/Shaders/Occlusion` のオクルージョン用シェーダーは、Unity Technologies の [AR Foundation Samples](https://github.com/Unity-Technologies/arfoundation-samples)（`6.6` ブランチ）から改変せずにコピーしたもので、[Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) のもとで提供されています。詳細は同フォルダーの [`LICENSE.md`](./OpenXR-Sample/Assets/Shaders/Occlusion/LICENSE.md) を参照してください。
