# ChristmasSnowHouse-UnityOpenXR

PICO × TRAE「圣诞空间奇境」Vibe Coding 空间作品征集赛参赛作品「圣诞雪屋」的 **Unity / Tuanjie VR 扩展包**。

一棵悬浮在虚拟空间里的微缩圣诞树，树下围着六个礼物盒。注视或用控制器选中礼物即可拆开，弹出 80 年代复古机甲玩具，并浮出一句圣诞祝福。纯 VR 沉浸体验，面向 Quest 3 / PICO 等支持 OpenXR 的头显。

> 姊妹仓库：[ChristmasSnowHouse-PicoSpatial](https://github.com/cpufreestyle/ChristmasSnowHouse-PicoSpatial) —— 同题材的 **PICO Spatial SDK（Kotlin，MR 形态）** 主参赛包，两仓库独立迭代、不合并。

## 运行形态

- 包名：`com.trae.christmasxr`
- 场景：空场景 + `AppBootstrap` 在 `AfterSceneLoad` 时运行时生成整个世界（`ChristmasWorld`）
- 渲染：纯色背景，全虚拟沉浸；圣诞树与玩具使用 `Unlit/Texture` 材质，忽略场景光照，呈现扁平卡通风格
- 交互：
  - 注视 dwell（约 0.9 秒）或控制器选择拆礼物
  - 手柄 **B / Y** 打开世界空间菜单，注视选项约 0.65 秒确认（重播祝福 / 重开）
  - 拆出玩具后，拇指 + 食指捏合或手柄握持 / 扳机，把玩具拉到眼前舒适高度，拖动时**随头部 / 手柄多轴旋转**，松手自动泊车到不挡视线的位置

## 技术栈

| 项 | 值 |
| --- | --- |
| 引擎 | Tuanjie 2022.3.62t15（Tuanjie 1.9/1.10.3） |
| XR | OpenXR 1.14.0 + XR Hands 1.4.3（手部追踪与捏合） |
| 输入 | Input System 1.11.2 |
| UI | uGUI 1.0.0（世界空间 HUD 与菜单） |
| 包名 | `com.trae.christmasxr` |

## 仓库结构

```text
.
├── Assets/
│   ├── Scenes/Main.unity              # 空场景，世界由 AppBootstrap 运行时生成
│   ├── Scripts/                       # 运行时脚本
│   │   ├── AppBootstrap.cs            # 入口：AfterSceneLoad 创建 ChristmasWorld
│   │   ├── ChristmasWorld.cs          # 场景搭建、礼物、雪花、玩具动画
│   │   ├── Gift.cs                    # 礼物盒：拆盒、玩具出盒与悬停位置
│   │   ├── ToyHandDragger.cs          # 玩具抓取：偏移、多轴旋转跟随、松手泊车
│   │   ├── VrMenuController.cs        # B/Y 菜单、注视确认、重播/重开
│   │   ├── GazeInteractor.cs          # 注视交互
│   │   └── ...                        # Billboard、HudController、StarBob、WishBubble 等
│   ├── Editor/                        # ProjectBuilder（批处理构建）、AndroidManifestPatcher
│   ├── Resources/                     # ChristmasTree.fbx、Toys/toy_1..6.fbx + albedo
│   └── XR/                            # OpenXR Loader、Settings
│   ├── Packages/manifest.json         # 包依赖清单
│   └── ProjectSettings/               # 项目配置（含 Android 平台设置）
└── Builds/                            # 构建产物目录（.gitignore，不入库）
```

## 构建

需要 Tuanjie 2022.3.62t15 与 JDK 17（macOS 可 `brew install openjdk@17`）。

```bash
JAVA_HOME=/opt/homebrew/opt/openjdk@17/libexec/openjdk.jdk/Contents/Home \
/Applications/Tuanjie/Hub/Editor/2022.3.62t15/Tuanjie.app/Contents/MacOS/Tuanjie \
  -batchmode -quit \
  -projectPath "/Users/a1-6/AI Shared/repo/ChristmasSnowHouse-UnityOpenXR" \
  -buildTarget Android \
  -executeMethod ProjectBuilder.ConfigureAndBuild \
  -logFile /tmp/christmas-xr-build.log
```

日志出现 `BUILD_RESULT: Succeeded` 即为成功。

产物：`Builds/ChristmasSnowHouse.apk`（约 50 MB，IL2CPP Release，不含 Debug 日志）

## 部署到 Quest 3

```bash
adb connect 172.16.20.208:5555
adb install -r Builds/ChristmasSnowHouse.apk
adb shell am start -n com.trae.christmasxr/com.unity3d.player.UnityPlayerActivity
```

## 资产说明

- 圣诞树与 6 个玩具均由 V2Fun 文生 3D API 生成（与主包同源资产，Unity 侧导出为 FBX）。
- 运行时以对应礼物色的亮色 Unlit 材质覆盖玩具，面向头显当前位置；拆盒后玩具在视线以下悬停，不遮挡圣诞树与菜单。
- 玩具为 **致敬向同人造型，非官方授权角色**，公开传播统一使用「80 年代复古机甲玩具」表述，避免直接使用 IP 名称。

## 当前状态与交接

**最近更新：2026-12-20**

- **VibeLab 上架进展**：VibeLab 草稿已创建（app.id `7720621225638166562`，version.id `7720621225638182946`），首次提交（commit `34fccd1`）**Build Failed**：云端要求仓库根目录是 Unity 6 导出的完整 Android Gradle 工程，而当前仓库是 Unity 源工程。
- **修复路线（进行中）**：迁移 Unity 6 LTS（6000.3.31f1，已免 sudo 安装在 `~/UnityEditors/6000.3.31f1/`，含 Android Build Support 与 OpenJDK 17）→ 用官方 `Export-VibeLabAndroid` 脚本导出 Gradle 工程到独立仓库 → 推送 GitHub → `pico-release-cli-cn add/commit/push` 重新提交。
- **当前阻塞**：Unity 6 Personal 许可证未激活（旧 ULF 已过期；需 Unity Hub 客户端登录后「Add → Get a free personal license」，或命令行 `Unity.Licensing.Client --activate-ulf --username --password`）。
- **U6 迁移副本**：`/Users/a1-6/AI Shared/repo/ChristmasSnowHouse-U6/`（ProjectVersion=6000.3.31f1，targetSdk 已提升 34→35，NDK 路径已改 27.1.12297006，JDK 指向 Unity 官方 OpenJDK 17）。

- 真机验证（Quest 3，无线 ADB）：v9 版本已部署，机甲颜色（礼物色 Unlit 覆盖）、玩具出盒/悬停位置（视线下 0.40 m，向礼物侧偏移 ≤0.32 m）、抓取多轴旋转、松手自动泊车（距离 <0.45 m 或挡视线则移到下方 0.52 m/−0.38 m 处）、菜单/圣诞树视线无遮挡均按代码链路修复，**用户未再反馈问题**。
- 最近一次构建：v9，`BUILD_RESULT: Succeeded`，APK 约 50 MB，已安装到 Quest 机台。
- **已知限制**：Release 构建抑制 Debug.Log，设备日志中看不到脚本日志，真机问题诊断只能靠代码推理；如需调试日志，改用 Development Build。
- **待办**：上架 PICO VibeLab（授权、元数据、签名 APK、海报/详情图/演示视频、提交审核）；可选补录演示视频。
- 构建/运行中若遇到新问题，优先按代码链路诊断（Release 无日志）。
- 2026-12-16 缓存清理记录：已删除 `Library/`、`Temp/`、`Logs/`，首次打开工程会全量重新导入，属正常现象。

## 赛事信息

- 赛事：PICO × TRAE「圣诞空间奇境」Vibe Coding 空间作品征集赛
- 话题：`#PICO×TRAE 圣诞空间奇境#`
- 主参赛包（MR，PICO Spatial SDK）：[ChristmasSnowHouse-PicoSpatial](https://github.com/cpufreestyle/ChristmasSnowHouse-PicoSpatial)
