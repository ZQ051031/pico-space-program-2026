# 评审审计 / Judging audit

## 改前 / Before

基线 / Baseline: [`7444a1c`](https://github.com/ZQ051031/pico-space-program-2026/tree/7444a1c7b6477408d7f88f128ead7bfb0cf4c330). 下列行号均指该版本。 / All line references below are to that revision.

验证：.NET **10/10**；Roslyn 编译 Core、Android runtime、Editor runtime 和 Editor 工具成功；[GitHub Actions #1](https://github.com/ZQ051031/pico-space-program-2026/actions/runs/47463494896) 成功（Android 构建凭据未配置，已跳过）。不以静态检查代替设备验证。 / .NET **10/10**; Roslyn compiled Core, both runtime variants, and editor tools; Actions #1 succeeded (Android build skipped because credentials were absent). These checks do not validate device behavior.

| 维度 / Criterion | 具体短板及证据 / Concrete gaps and evidence |
|---|---|
| 创新 / Innovation (25) | 卡片复习只能手动选卡，标记待复习后没有再练路径；空间内容有形态但没有引导学习循环。 / Marking a card for review provides no way back into practice other than manually picking a card (`Assets/StudyRoom/Runtime/StudyRoomView.cs:107–117`). |
| 界面视觉 / Visual design (15) | 所有正面共用一套视觉样式，选中与已掌握/待复习只显示在远离卡片的底部；进度灯在场景生成时为满环，首次运行才修正。 / Cards look alike; selection and mastery are only indicated at the footer, and the authored ring starts visually full until the first update (`Assets/StudyRoom/Editor/SceneBuilder.cs:130–162`, `Assets/StudyRoom/Runtime/StudyRoomView.cs:153–170,178–193`). |
| 交互体验 / Interaction (15) | 结束事件不检查最终位移、取消不撤销拖动、自由摆放没有还原按钮；系统层只有一个窗口且没有 PICO 空间化器。 / Release ignores final movement, cancellation leaves the dragged object in place, and there is no layout reset; the app has one OS window and no PICO spatializer (`Assets/StudyRoom/Runtime/StudyPointer.cs:45–53,70–89`, `README.md:62–63`). |
| 功能设计 / Functional design (25) | 清单固定四项；六张卡片内置、学习流程依赖用户自己寻找待复习项；未选中时标记按钮看起来可用，却无反馈。 / The checklist has four fixed items, the six-card deck is built in, and enabled-looking mark controls do nothing without a selection (`Assets/StudyRoom/Core/StudyText.cs:9–14`, `Assets/StudyRoom/Editor/SceneBuilder.cs:114–116`, `Assets/StudyRoom/Runtime/StudyRoomView.cs:112–117`). |
| 完成度 / Completeness (10) | 唯一存档损坏时全盘回到默认值，无备用恢复；提交的场景是占位，完整导入、音视频、30 分钟仍未验证。 / A malformed sole journal resets everything; the committed scene is a placeholder and full import, audiovisual behavior and 30-minute stability remain unverified (`Assets/StudyRoom/Runtime/StudyRoomView.cs:47–51,205–210`, `Assets/StudyRoom/Core/StudyJournal.cs:60–82`, `Assets/Scenes/SpatialStudyRoom.unity:14`, `README.md:78`). |
| 路演表现 / Roadshow (10) | 表单有验收列表，但没有演示顺序、台词或现场失败时的诚实替代方案。 / The submission draft lists validation requirements but has no timed walkthrough, narration, or fallback plan (`SUBMISSION.md:13–18`). |

## 改后 / After

| 维度 / Criterion | 已修 / Addressed | 仍待处理 / Remaining |
|---|---|---|
| 创新 / Innovation | 「下一张」优先未复习，再回到待复习；选中的卡片以题面开始。 / Next card starts with the prompt and prioritizes unreviewed cards, then those marked for review. | 仍是固定卡组，没有按日期调度的间隔复习。 / Fixed deck; no date-based spaced-repetition schedule. |
| 界面视觉 / Visual design | 每张卡显示状态和选中提示，面板标题有拖动标识，环形填充不再以满环生成。 / Per-card status and selection cues, visible drag handles, and a ring authored without a full fill. | 仍需在受支持设备上检查可读性、遮挡、翻面动画及效果。 / Readability, overlap, and flip animation still need device validation. |
| 交互体验 / Interaction | 释放取样、取消回滚、布局复位；依旧只有一个系统容器。 / Release sampling, rollback on cancellation, and a layout reset, still in one OS container. | 需实测手势和控制器；仍无独立 OS 窗口或 PICO 空间化器。 / Hand and controller interactions need validation; no independent OS windows or PICO spatializer. |
| 功能设计 / Functional design | 复习队列、掌握完成提示、未选卡时弱化标记按钮；卡片计数不再分配临时数组。 / Practice queue, all-known state, muted mark controls with no selection, and allocation-free status counting. | 清单和卡组仍为内置内容，没有自定义编辑；未完成的计时不跨重启。 / Tasks and deck remain built in with no custom editing; an in-progress timer does not survive relaunch. |
| 完成度 / Completeness | 主存档损坏时尝试上一个有效快照，校验日期；更新场景生成说明，push/PR 无 APK 路径。 / Fall back to a prior journal snapshot, validate the saved date, update scene-generation instructions, and disable APK builds on push/PR. | 两份存档使用同一存储，清除 PlayerPrefs 无法恢复。未验证 Unity 导入、APK、PICO 模拟器、声音或连续 30 分钟运行。 / Both snapshots share PlayerPrefs and cannot survive its deletion. Unity import, APK, emulator, audio and 30-minute device stability remain unverified. |
| 路演表现 / Roadshow | [中英双语 90 秒脚本和备用方案](../SUBMISSION.md)。 / Bilingual 90-second script and fallback plan. | 仍需排练和真实录屏；无现场评分。 / Rehearsal and real capture remain; no live score was assessed. |

本地：单元测试 **10/10 → 14/14**；Roslyn **通过 → 通过**（Unity 6000.3.25f1 和固定版本 PICO 程序集）；字体 **137** 个非 ASCII 界面字符全部覆盖。 / Local: unit tests **10/10 → 14/14**; Roslyn **pass → pass** with Unity 6000.3.25f1 and the pinned PICO assemblies; bundled font covers all **137** non-ASCII source UI characters. GitHub Actions: [runs for main](https://github.com/ZQ051031/pico-space-program-2026/actions?query=branch%3Amain).

## 第二轮 / Second iteration

基线 / Baseline: [`af34745`](https://github.com/ZQ051031/pico-space-program-2026/tree/af34745e1a92109439c0bb3662066d3f9458b583).

| 评审项 / Criterion | 改前 → 改后 / Before → after | 回归覆盖 / Regression coverage |
|---|---|---|
| 功能设计 / Functional design (25) | 固定清单和卡组 → 可添加、完成、删除个人任务；可新建、改名、删除卡组，添加、编辑、删除正反面卡片；本地 v2 存档。 / Fixed content → local custom tasks and deck/card editing in the v2 journal. | 自定义内容重载、v1 迁移、空卡组、删除后不再可评分。 / Round-trip, v1 migration, empty decks, and deleted selection. |
| 完成度 / Completeness (10) | 重启清空计时 → UTC 检查点恢复运行或暂停状态；关机期间结束的专注只入账一次，结束的休息不累计。 / Timer reset on restart → resume from a UTC checkpoint, credit expired focus once, never credit breaks. | 运行、暂停、离开期间到期、时钟回拨。 / Running, paused, expired, and backward-clock cases. |
| 创新 / Innovation (25) | 纯状态队列 → 按本地日期排期，已掌握的间隔逐级递增，待复习重置到次日；展示到期数和下一日期。 / Status-only selection → local calendar intervals, due-first selection, due count and next date. | 跨年日期、间隔递增和重置、到期前不重复评分。 / Year rollover, interval progression and reset, and no early re-grading. |

.NET **14/14 → 22/22**；Roslyn **通过 → 通过**；静态字体 **30,890** 个码点，覆盖全部 **183** 个非 ASCII 界面源码字符及抽样的自定义中文。仍需验证 PICO 的平台键盘、中文输入法、导入与实际布局、重启恢复和 30 分钟运行。 / .NET **14/14 → 22/22**; Roslyn **pass → pass**; font covers **30,890** code points, including all **183** non-ASCII source UI characters and the custom Chinese sample. Platform keyboard, Chinese IME, scene import, rendered layout, restart on PICO and 30-minute operation still need device validation.

## 第三轮 / Third iteration

基线 / Baseline: [`cff57d5`](https://github.com/ZQ051031/pico-space-program-2026/tree/cff57d5d1e4eda49d8ea1ce3e4fc566bd6d38f24)。行号指向基线。 / Line references are to the baseline.

| 优先项 / Priority | 改前 → 改后及评分理由 / Before → after and rationale | 改动文件与新增测试 / Files and new tests |
|---|---|---|
| 1 · 创新 (25) / Innovation (25) | 「下一张」和统计仅查询当前组，用户须逐组找漏掉的到期卡（`Assets/StudyRoom/Runtime/StudyRoomView.cs:157–165,453–464`）。跨组以后，一次操作打开全局最早到期卡及其所在页，统计也显示全局到期数和最早未来日期。直接改善间隔复习主流程。 / Previously, due review and stats only queried the active deck. One action now finds the oldest due card across all decks, jumps to its page, and reports the room-wide count and earliest future date. | `Core/StudyContent.cs`, `Core/StudyJournal.cs`, `Runtime/StudyRoomView.cs`; 2 cases in `Tests/Core/StudyRoomTests.cs`: priority across decks, ties, and the caught-up state. |
| 2 · 交互体验 (15) / Interaction (15) | 选中即能提交评分，不要求看到背面答案（`Assets/StudyRoom/Runtime/StudyRoomView.cs:174–177,229–232,473–480`）。现在会提示翻面，背面完全展开才解锁评分，Core 拒绝未揭示时更改排期。避免误触污染学习记录。 / Selection alone used to allow grading without seeing the answer. The UI now guides recall and reveal, and Core rejects grading while the answer is hidden. | `Core/StudyContent.cs`, `Core/StudyJournal.cs`, `Runtime/StudyRoomView.cs`; 2 theory cases in `Tests/Core/StudyRoomTests.cs`: both grades leave a hidden card unchanged and succeed only after reveal when due. |
| 3 · 功能设计 (25) / Functional design (25) | 任务没有改名入口，点击行尾小按钮即删除；纠正文字只能重建并丢失完成状态（`Assets/StudyRoom/Core/StudyJournal.cs:62–77`, `Assets/StudyRoom/Runtime/StudyRoomView.cs:137–140`, `Assets/StudyRoom/Editor/SceneBuilder.cs:88–95`）。允许保留完成状态改名，并在显示任务名的弹窗中确认删除。 / Tasks had no rename path and were deleted in one tap. Rename preserves completion; delete asks for confirmation and identifies the task. | `Core/StudyContent.cs`, `Core/StudyJournal.cs`, `Runtime/StudyHit.cs`, `Runtime/StudyRoomView.cs`, `Editor/SceneBuilder.cs`; 2 cases in `Tests/Core/StudyRoomTests.cs`: rename/reload with completion, cancel/confirm with duplicate names, and rejection of stale edits. |

六项取舍：界面视觉（15）随第 2 项获得明确的操作提示，随第 3 项区分行操作；优先解决错误输入和主流程问题，而非再调配色。完成度（10）沿用 v2 存档，改名保存后可重载，不增加迁移。路演（10）更新跨组复习脚本，不把文案当作新增功能。本轮不改变容器数量、评分间隔公式或任务数量上限。 / All six criteria considered: visual design benefits from visible review state and contextual row controls, but cosmetic changes would not fix those flows. Completeness retains the existing v2 schema and verifies rename persistence. The roadshow script now demonstrates the cross-deck flow. Container count, intervals and content limits are unchanged.

本地 / Local: **22/22 → 28/28** unit tests, Roslyn **pass → pass**, and all **187** non-ASCII UI characters plus sampled custom Chinese covered by the bundled font. / 字体覆盖全部 **187** 个非 ASCII 界面字符及抽样自定义中文。

## Fourth iteration / 第四轮

Baseline: [`5862695`](https://github.com/ZQ051031/pico-space-program-2026/tree/5862695e020d42c67534822fa37c5912d9355ffe). The [official rules PDF](https://spaceprogram-cn.picoxr.com/docs/pico-space-program-rules.pdf) puts real, completable core flows and a 30-minute stability run at the admission gate, separate from the weighted judging table. Below are repository-visible gaps, ranked by category weight and then by how directly they affect the core flow. Weights are not estimates of points gained or lost.

| Rank and criterion | Baseline evidence and impact | Fourth-round result |
|---|---|---|
| 1 · Functional design (25) | `Assets/StudyRoom/Core/FocusTimer.cs:24–35`, `Assets/StudyRoom/Editor/SceneBuilder.cs:103–109`: the runtime only offers 25/5, so no shorter or longer session fits different study slots. | Added saved 15/3, 25/5 and 45/10 presets, selectable before focus; in-progress work is protected, and restart still credits the actual chosen duration. Three tests cover cycling/locking, restart and exact duration, and legacy checkpoints. |
| 2 · Innovation (25) | `Assets/StudyRoom/Core/StudyJournal.cs:134–135`, `Assets/StudyRoom/Runtime/StudyRoomView.cs:485–496`: across-deck scheduling shows what remains, but a deck's current mastery is not evidence of work done today. | Stats now reflects accepted Known and Review again grades across decks on the current local date. Test covers rejected grades, successful grades across decks, persistence, deck deletion and date rollover. No old activity is inferred. |
| 3 · Interaction (15) | `Assets/StudyRoom/Runtime/StudyPointer.cs:82–94`, `Assets/StudyRoom/Editor/SceneBuilder.cs:122–147,159–165`: both panels and cards can be dragged into the fixed review toolbar, and panels can enter the card area. A foreground object can cover a control needed to continue. | Clamped drag height using panel/card dimensions and fixed toolbar positions; panels and cards keep separate vertical lanes while retaining sideways and depth movement. Three geometry cases cover both card rows and all panel homes (shared height). This does not make panels into multiple system windows. |
| 4 · Visual design (15) | `Assets/StudyRoom/Editor/SceneBuilder.cs:90–100,230–236`, `Assets/StudyRoom/Runtime/StudyRoomView.cs:457–466`: unavailable task buttons clear their labels but keep their colored backgrounds. | Left unchanged; prioritized avoiding physical occlusion of controls over this visual polish. |
| 5 · Completeness (10) | `Assets/StudyRoom/Runtime/StudyRoomView.cs:558–567`, `README.md:68`: primary and backup both live in PlayerPrefs, so clearing app data removes both; there is no portable backup. | Left unchanged; presets and review counters reuse the v2 journal without a schema migration. |
| 6 · Roadshow (10) | `SUBMISSION.md:20–28`: the script depends on a prepared review queue and cannot show a completed focus phase in 90 seconds. | Updated the script to show real progress feedback and preset recovery, not a fabricated completion. |

Local baseline → after: **28/28 → 35/35** unit tests. Roslyn compiled Core, both runtime variants and the Editor tools. Font coverage: **188** non-ASCII source characters plus sample custom text, zero missing. No visual, emulator/device, keyboard/IME or 30-minute validation is implied.
