# 《How They Built the Pyramids》L4 引擎级 Mod 开发宏观路线图

> **定位与边界**：面向单机及与同学联机（本人房主 Host）的纯娱乐功能 Mod（基于开源 BepInEx 框架，零修改游戏原始文件，随时可一键还原）。

---

## 1. 前期架构摸底结论

| 项目 | 实测结果 | Mod 开发意义 |
| :--- | :--- | :--- |
| **安装路径** | `C:\Program Files (x86)\Steam\steamapps\common\How They Built the Pyramids` | 标准 Steam 目录 |
| **游戏引擎** | **Unity 6 (`6000.4.10f1`) x64 Mono (`MonoBleedingEdge`)** | **非 IL2CPP**，直接支持 BepInEx 5 (x64) + Harmony |
| **代码形态** | `Pyramid_Data\Managed\Assembly-CSharp.dll` (5.3 MB，1,445 个类) | 无混淆、无反作弊，命名空间极清晰（25 个 `Pyramid.*` 模块） |
| **联机框架** | **FishNet (`FishNet.Runtime.dll`)** + Facepunch.Steamworks | 房主（Host）本机运行完整 Server 权威，改全局状态全房实时同步 |

---

## 2. 第一阶段目标范围（功能 1 ~ 3）

### 模块 1：官方隐藏 `DevPanel` 一键呼出
- **目标类**：`Pyramid.UI.DevPanel`
- **已探明内置能力**：
  - `GiveCoins(long amount)` — 发金币
  - `FinishDrying()` / `CycleDryScale()` — 全图泥砖秒干 / 切换晒干倍速
  - `TrainEveryone()` — 全房间玩家集体涨属性
  - `ToggleShabtiPaths()` — 显示沙布提工人寻路路径
- **实现方式**：在场景中定位（或按需激活）`DevPanel` 对应 `GameObject`，提供一键开关按钮与快捷键。

### 模块 2：房主级资源与世界控制（Host Server 权威，全房同步）
- **全队钱包（`Pyramid.World.TeamWallet`）**
  - 调用 `ServerAdd(long delta)` / `ServerSet(long coins)`，支持快捷按钮（`+1,000` / `+10,000` / `+100,000` / 自定义数值）。
- **个人金屑 / 黄金（`Pyramid.Player.PlayerCarry`）**
  - 调用 `ServerAddGold(int n)` / `ServerSetGold(int n)`。
- **全图泥砖晒干控制（`Pyramid.World.Mold` + `DevPanel`）**
  - `Mold.SetGlobalDryMultiplier(float multiplier)` 自由调节晒干倍率（`1x ~ 50x`）+ 一键全图秒干（`FinishDrying()`）。
- **防中暑 / 清凉状态锁定（`Pyramid.Heat.HeatState`）**
  - 调用 `ServerDevSetRest(int tier, float seconds)` 或定时维持最佳休息档位，实现「永不中暑 / 无限清凉 Buff」。

### 模块 3：玩家超能力（本地体验 + 房主全员强化）
- **移动速度 & 无负重减速（`Pyramid.Data.PlayerTuning` / `Pyramid.Player.PlayerMotor`）**
  - 记录原版初始值（支持一键还原），动态调整 `PlayerTuning.moveSpeed`（`1x ~ 10x` 滑块）以及开关「无视搬砖/粘土减速」（`slowPerBrick = 0`、`slowPerKgClay = 0`、`jumpLossPerBrick = 0`、`jumpLossPerKgClay = 0`）。
- **超级跳 & 自由飞行（`Pyramid.Player.PlayerMotor`）**
  - Hook 跳跃高度/重力或提供独立「自由飞行 / Noclip」模式（使用相机朝向 `WASD` + `Space` 上升 / `Ctrl` 下降，通过 `CharacterController` / `Teleport` 移动，关闭时无缝恢复原版物理）。
- **搬运负重与力量/速度等级（`Pyramid.Player.PlayerCarry` / `Pyramid.Training.PlayerStats`）**
  - 探明 `PlayerCarry` 上限计算方法与 `PlayerStats` 经验/等级同步接口（结合 `DevPanel.TrainEveryone()`），支持单人或全房一键提升力量/速度属性，并支持提高搬运容量或零负重惩罚。

---

## 3. 整体技术架构设计

```text
How They Built the Pyramids/
├── winhttp.dll                     # BepInEx Doorstop 入口代理（删掉即可100%还原原版）
├── doorstop_config.ini             # BepInEx 启动配置
└── BepInEx/
    ├── core/                       # BepInEx 5.4.x + HarmonyX 核心库
    ├── config/
    │   └── PyramidFunMod.cfg       # 持久化默认配置（快捷键、倍率等）
    └── plugins/
        └── PyramidFunMod.dll       # 我们的核心 Mod 插件（单个 DLL）
```

### 插件内部模块划分（`PyramidMod/` 源码放在本仓库统一管理）
1. **`Plugin.cs`（入口与生命周期）**：继承 `BaseUnityPlugin`，初始化配置、挂载 Harmony 补丁、在 `Update()` 监听菜单热键（如 `Insert` / `F1`）。
2. **`UiOverlay.cs`（游戏内悬浮面板）**：使用 Unity 原生 `OnGUI`（IMGUI）绘制紧凑暗色面板（Tab 分页：`官方Dev` / `房主世界` / `玩家超能力`），打开面板时自动临时解锁鼠标指针并拦截误点击，关闭面板时自动恢复游戏原本的鼠标锁定状态。
3. **`HostWorldService.cs`（模块 1 & 2）**：封装 `DevPanel`、`TeamWallet`、`Mold`、`HeatState` 的安全查找与调用，自动判断当前是否为 Host/Server，防止在客机状态误调 Server 方法报错。
4. **`PlayerSuperService.cs`（模块 3）**：备份与恢复 `PlayerTuning` 原始值，封装移速/无负重减速/超级跳/自由飞行/属性提升与 Harmony 补丁。

---

## 4. 明天开工执行步骤（Milestones）

### M1：安全备份（开工第一步，2 分钟）
- 定位并备份游戏本地存档目录（`%USERPROFILE%\AppData\LocalLow` 下对应游戏文件夹）到安全备份目录，确保娱乐测试不会污染正式存档。

### M2：部署 BepInEx 5 x64 运行环境（5 分钟）
- 下载 / 放置 **BepInEx 5.4.23.x (x64)** 到游戏根目录（确认兼容 Unity 6 `6000.4.10f1` Mono，必要时调整 `doorstop_config.ini` 与 `BepInEx.cfg` 中的 `HideManagerGameObject = true` 避免 Unity 6 场景销毁问题）。
- 启动游戏一次，确认生成 `BepInEx\LogOutput.log` 且正常进主菜单，验证零报错。

### M3：深度反射确认剩余精准签名（5 分钟）
- 在写代码前补充核对 4 个关键类的具体实现细节：
  1. `Pyramid.UI.DevPanel` 的实例化位置与显示/隐藏开关字段；
  2. `Pyramid.Player.PlayerMotor` 移动/跳跃核心更新方法（`OwnerTick` / `FixedUpdate` / `Update`）；
  3. `Pyramid.Player.PlayerCarry` 最大搬运数量的计算方法与 `ServerAddGold` 调用路径；
  4. `Pyramid.Training.PlayerStats` 的 `Server` 端加经验/设等级方法。

### M4：搭建插件工程与一键编译脚本（10 分钟）
- 在本仓库新增 `PyramidMod/` 目录，编写 `build_mod.bat`（直接调用系统自带或 .NET 工具链编译 `PyramidFunMod.dll`，引用游戏 `Managed/` 与 `BepInEx/core/` DLL，编译后自动复制到 `BepInEx\plugins\`）。
- 保证零重型 IDE 依赖，改代码后 2 秒即可重新构建生效。

### M5：实现模块 1 ~ 3 + 游戏内 UI 面板（20~30 分钟）
- 按顺序完成并逐项在房主建房环境中实测验证：
  1. `F1` / `Insert` 呼出与关闭面板（验证鼠标解锁/恢复正常，不卡视角）；
  2. 一键打开/关闭官方 `DevPanel`；
  3. 房主加全队金币、一键秒干泥砖、晒干倍速、永不中暑（确认 `LogOutput.log` 无异常且联机同步正常）；
  4. 移速滑块、无负重减速、超级跳、自由飞行、一键还原默认值。

### M6：收尾、文档与版本提交
- 在仓库补充 `PyramidMod` 安装/卸载说明（一键禁用方式）与免责提示，整理干净后 `commit & push`。

---

## 5. 第二阶段可选扩展（后续想继续玩再做）

- **模块 4（内存级 100% 完美小游戏）**：直接 Hook `WeightsMode.TestPress`、`SiftMode.AutoPress` / `Press(side, true, false)`、`ScrubMode.DevScrub`、`TreadmillMode`，实现零截屏开销、不占前台焦点的内置完美自动执行。
- **模块 5（联机沙雕整活）**：`OverseerWhip` 监工鞭子强化、`FlingMode` 超级弹飞、`SiegeArm` 投石机连发、`BeltSystem` / `WaterWheel` 全图物流超频、`Shabti` 工人全员狂暴加速。
