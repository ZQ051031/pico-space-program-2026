# Spatial Study Room · 空间自习室

A bilingual PICO OS 6 study desk that stays visible alongside the real environment. Drag a task checklist, Pomodoro timer, and study stats into a comfortable layout, then review six 3D cards without leaving the desk.

面向学生的 PICO OS 6 共享空间应用：把今日任务、番茄钟和学习统计摆在手边，同时翻阅立体学习卡片。界面可随时切换简体中文与英文。

## Setup and build · 配置与构建

| Dependency | Pin |
|---|---|
| Unity Editor | **6000.3.25f1** (`e1dba0a9aba4`), matching the [official PICOSpatial template](https://github.com/Pico-Developer/PICO-Unity-Project-Templates/tree/efae9a630179730a8b3bd52aaa3e569f7b19a23d/PICOSpatial) |
| PICO Unity SDK | `com.bytedance.pico.xr` **6.3.2** and `com.bytedance.pico.spatialadapter` **6.3.0**, from [SDK commit `a4010e7`](https://github.com/Pico-Developer/PICO-Unity-SDK/tree/a4010e79840d27b66e1dc564784217f7a1ea6654) |
| Android player | ARM64, IL2CPP, Vulkan; minimum API level 29; PICO Spatial mode on PICO OS 6 |

1. On a workstation with an **activated Unity Editor**, install Android Build Support, Android SDK & NDK Tools, and OpenJDK with the pinned Editor. Clone this repo and open its root in Unity. Unity Package Manager fetches the pinned public SDK and exporter packages; no PICO account is needed to fetch those dependencies.
2. Switch the active build target to **Android**. Confirm that **Project Settings → PICO Spatial** enables Spatial Adapter and address any errors shown by PICO project validation.
3. Run **Study Room → Generate Spatial Scene** on first setup and after pulling changes to the scene generator. The committed `Assets/Scenes/SpatialStudyRoom.unity` is a starter scene with a constrained camera, not the playable room. The generator replaces it with the full scene and registers it in Build Settings. Run the generator before using Unity’s standard Build button.
4. Choose **Study Room → Build Android APK**. This builds from the generated scene at `Builds/Android/SpatialStudyRoom.apk`; this command regenerates first, so it will overwrite manual edits to the generated scene. The command uses the PICO SDK’s build-time exporter. No release keystore is configured in the repo.

The same operations are available in batchmode. Run from the repository root (`Unity` is your installed Editor executable):

```sh
# Generate the playable scene only:
Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod SpatialStudyRoom.Editor.SceneBuilder.Build -logFile -

# Generate and build the APK:
Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod SpatialStudyRoom.Editor.BuildScript.BuildAndroid -logFile -
```

用已激活的 Unity 安装 Android 构建模块，打开仓库根目录并切换 Android 平台。选择 **Study Room → Generate Spatial Scene** 生成完整场景，再用 **Study Room → Build Android APK** 生成安装包。

## Run in PICO Emulator · 模拟器

Use [PICO Emulator 6.3.0](https://developer-cn.picoxr.com/resources/?platform=native#emulator) on a [supported host](https://developer-cn.picoxr.com/document/spatial-toolkit/install-pico-emulator/) (Windows with supported graphics hardware or Apple Silicon macOS). A stock Android emulator does not contain the PICO OS 6 spatial compositor. With [PICO CLI](https://developer-cn.picoxr.com/document/pico-cli/emulator-guide/) configured on that host:

```sh
pico-cli emulator install
pico-cli emulator create --avd StudyRoom -y
pico-cli emulator start --avd StudyRoom --wait-timeout 180 -y
pico-cli device list
pico-cli app install ./Builds/Android/SpatialStudyRoom.apk -r -g
pico-cli app launch com.zq051031.spatialstudyroom
pico-cli app logcat --lines 300 --level E
```

If more than one device is connected, select the emulator serial via `--device`. If launch cannot resolve the launcher, use `--activity com.unity3d.player.SpatialAdapterPlayerActivity`. In the emulator choose controller or eye-hand simulation. Point and trigger, or aim and pinch, to tap; hold while moving the pointer to drag.

## Controls and judging criteria · 操作与评分

| Feature | How to use it | Criterion |
|---|---|---|
| Three floating panels / 三个浮动面板 | Hold a panel heading (≡) and drag. Tap checklist rows to check or uncheck today's study tasks. **Reset layout / 还原布局** restores all panel and card positions without changing progress. | Interaction, functional design |
| Pomodoro / 番茄钟 | Start, pause, resume, or reset a 25-minute focus block. A segmented 3D ring fills with time; completed blocks update Stats and reveal a 5-minute break, which starts when you tap Start. | Innovation, functional design |
| Flashcard wall / 学习卡片墙 | Tap a card to flip it, or use **Next card / 下一张** to select an unreviewed card first, then revisit cards marked Review again. Drag to move a card. Each card shows its status and selection; Stats shows review and mastery totals. | Innovation, interaction, functional design |
| Ambient sound, language, exit / 环境声、语言、退出 | Toggle ambient sound in Stats. Use English/中文 in the header to switch the entire UI. Exit from the header or close the system container. | Visual design, interaction |
| Calm palette and local journal / 宁静配色与本地记录 | Muted teal and clay, large clock, and no mandatory sound; tasks, card status, focus totals and preferences save locally. The checklist resets on the next local date; card and focus totals remain. | Visual design, completeness |

## Scope and limitations · 限制

- **One OS window:** The app uses one real **Constrained Shared Space** `WindowContainer`. The three floating panels move independently **inside** it; they are not three independently managed PICO windows. [PICO's Unity API](https://developer.picoxr.com/document/pico-unity-pico-spatial-guide/spatial-camera/) allows only one active spatial camera.
- **Standard Unity 3D audio:** Two quiet mono ambient loops use positional `AudioSource` emitters with `spatialBlend = 1` and a Unity listener. This is not the PICO spatializer, which [PICO lists as unsupported](https://developer-cn.picoxr.com/document/pico-unity-pico-spatial-guide/supported-unity-features-and-components/) in Unity Spatial mode. Headset audio behavior has not been verified.
- **Local state:** The deck and checklist are built in. A malformed primary journal can fall back to the previous valid snapshot, which is stored in the same PlayerPrefs store and may be one change behind. This cannot recover a lost device or a cleared preferences store. Card/panel positions, current card selection, and the in-progress timer do not persist across app restarts.

## Verification · 验证

```sh
dotnet test Tests/Core/Core.Tests.csproj
python3 tools/compile-check.py --unity-data <Editor/Data> \
  --pico-sdk <pinned-sdk-checkout> --input-package <extracted-input-system-package>
```

The unit tests cover timer phases, timeout accounting, card progress and practice order, save/load and backup recovery, day rollover, corrupt input, and localization. The Roslyn check compiles the engine-independent core, the Android and Editor runtime variants, and the Editor scene/build tools against official Unity and PICO assemblies. [GitHub Actions](.github/workflows/verify.yml) runs the license-free checks on push and pull requests. GameCI is disabled for both; it is available only by authorized manual dispatch with `build_android` selected and all three Unity credentials configured.

Local results: **14/14 logic tests passed** on .NET 8. The Roslyn check compiled all project assemblies against Unity **6000.3.25f1**, Input System **1.20.1**, and the pinned PICO Spatial Adapter SDK. Both WAVs were validated as mono 16-bit PCM, and the bundled font includes all non-ASCII UI glyphs. See the [judging audit and before/after comparison](docs/AUDIT.md).

**Not verified:** Unity scene generation/import, Android APK build, PICO Emulator launch, visual/audio behavior, and the 30-minute stability run. The development VM had no Unity license and no supported PICO Emulator host. Before submission, build and install the APK, complete a full focus/break cycle and flashcard review, drag all panels, verify both languages/audio/exit, run for at least 30 minutes without crash or freeze, then relaunch and verify preserved state. Save the build log, emulator logs, and the tested commit ID.

## Assets and license · 资源与许可

Original project code and synthesized ambient audio are under [MIT](LICENSE). `Rain.wav` and `Breeze.wav` are original periodic waveforms generated offline by [`tools/generate-art.py`](tools/generate-art.py). `StudyRoomSans.ttf` is a renamed, static, UI-glyph subset of [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc); the font retains its [SIL Open Font License 1.1 and attribution](Assets/StudyRoom/Art/OFL-NotoSansSC.txt). PICO SDK dependencies and template-origin files remain subject to their respective upstream terms. No competition platform assets are included.

## AI-tool declaration · AI 工具声明

- **AI IDE / AI 工具:** Devin AI by Cognition, used as the AI coding assistant for this codebase.
- **Primary model / 主要模型:** Not identified in the development session metadata available to the project. Confirm the precise model with the tooling provider if the form requires a model identifier.
- **Explanation / 使用说明:** Devin AI assisted with SDK research, code and scene tooling, procedural asset generation, tests, CI, and documentation. The entrant chose the project scope and implementation tradeoffs. 未使用 AI 工具代为报名、上传或提交作品。
