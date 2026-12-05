# Submission draft · 参赛表单草稿

| Field / 字段 | 中文 | English |
|---|---|---|
| Title / 作品名称 | 空间自习室 | Spatial Study Room |
| Track / 赛道 | Unity 空间应用创作 | Unity Spatial App Creation |
| One-sentence intro / 一句话简介 | 把任务、番茄钟和双面学习卡片放到眼前，在真实环境中完成一次有节奏的自习。 | Arrange tasks, a Pomodoro timer, and double-sided 3D flashcards around you without leaving your real surroundings. |
| App intro / 应用简介 | 空间自习室是一个中英双语的学生自习工作台。把任务、番茄钟和统计面板拖到舒适的位置；用立体进度环查看专注时间，翻转卡片并记录掌握情况。两处轻柔环境声可关闭，学习记录保存在本机。 | Spatial Study Room is a bilingual study desk for students. Arrange the tasks, Pomodoro, and stats panels, follow a 3D focus ring, flip study cards, and track mastery. Two optional ambient emitters add sound without making it mandatory, and study records stay on the device. |
| Feature tags / 特性标签 | 共享空间、可拖动面板、3D 内容、空间点按与拖动、Unity 3D 环境声、本地存储、中英双语 | Shared Space, draggable panels, 3D content, spatial tap and drag, Unity 3D ambient audio, local persistence, Chinese and English |
| Content tags / 内容标签 | 学习、教育、效率工具、时间管理、记忆卡片 | Study, education, productivity, time management, flashcards |
| Tech / 技术栈 | Unity 6000.3.25f1，PICO Unity SDK 6.3.2，Spatial Adapter 6.3.0 | Unity 6000.3.25f1, PICO Unity SDK 6.3.2, Spatial Adapter 6.3.0 |

- **Repository / 代码仓库:** https://github.com/ZQ051031/pico-space-program-2026
- **Commit ID / 提交版本:** Fill with the exact commit used for the final APK / 填写生成最终安装包的提交 ID。
- **Version / 版本:** 1.0 submission candidate / 1.0 参赛候选版。
- **Capabilities / 能力说明:** Three in-app panels in one OS Shared Space container. Standard Unity positional audio, not the PICO spatializer. 三个应用内悬浮面板位于一个系统共享空间容器中；环境声使用 Unity 标准三维音频，不使用 PICO 空间化插件。
- **Controls / 操作说明:** Tap or pinch to activate; hold panel headers or cards to drag. Add or rename personal tasks and create custom decks. Review all decks opens the oldest due card before new cards; flip to reveal the answer before grading. A running or paused Pomodoro restores on relaunch. 指向后点按或捏合；按住面板标题或卡片拖动。可创建或改名个人任务并自建卡组；「跨组复习」优先打开最早到期的卡，翻面看到答案后才可评分。重启后恢复已开始或暂停的番茄钟。
- **APK and evidence / 安装包及验证:** Build on a licensed Unity workstation and record actual PICO Emulator install, launch, exit, main flow, and 30-minute stability before submission. Add icon/poster/detail images separately. 请先生成 APK 并在 PICO 模拟器验证安装、启动、退出、核心流程与连续 30 分钟稳定性；平台图片由参赛者另行准备。

## 90-second roadshow draft · 90 秒路演草稿

| 时间 / Time | 演示和台词 / Action and narration |
|---|---|
| 0–20 s | 拖动任务面板，勾选「确定本次目标」。「这是一间留在真实环境里的自习室；三个面板在同一个系统容器里。」 / Drag Tasks and check “Set a study goal.” “The study room stays in your surroundings: three panels in one system container.” |
| 20–55 s | 从一个卡组点「跨组复习」，展示跳转到另一组的更早到期卡。先回忆，再翻面解锁评分，标为待复习并展示全局到期数与下次日期。 / From one deck, select Review all decks and show the jump to an earlier due card in another deck. Recall, flip to unlock grading, then mark Review again and show the total due count and next date. |
| 55–90 s | 启动番茄钟，退出并重开，展示剩余时间恢复。「真实专注需要 25 分钟；短演示不会假装已经完成。」 / Start the timer, exit and reopen, then show the restored remaining time. “Focus takes 25 minutes; this short demo does not simulate a completion.” |

预先排练安装、退出、重开和 30 分钟完整流程，另备标注版本号的真实录屏。现场模拟器不可用时只播放已验证的录屏；没有录屏就展示流程图，并明确哪些行为还未验证。 / Rehearse install, exit, relaunch, and a real 30-minute cycle. Keep a verified recording with its revision as a backup. If neither the emulator nor the recording is available, describe the flow and identify what remains unverified.

## AI-tool declaration · AI 工具声明

- **AI IDE / AI 工具:** Devin AI by Cognition, used as the AI coding assistant to build the code. 由 Cognition 提供的 Devin AI 作为本项目的 AI 编程助手。
- **Primary model / 主要模型:** The session did not expose a confirmed model identifier. Confirm the exact model if the form requires it. 当前开发会话未提供可核实的模型标识；如表单要求，提交前应补充确认。
- **Explanation / 使用说明:** AI assistance covered SDK research, implementation, procedural assets, testing, CI, and documentation. The entrant decided the scope and design tradeoffs; no registration, upload, or submission was automated. AI 辅助 SDK 调研、功能与程序化资源开发、测试、CI 和文档；参赛者决定范围，不由 AI 代为报名、上传或提交。
