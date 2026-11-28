# AimTrace · KovaaK’s & Aimlabs 练枪轨迹教练

> 一款轻量、免费、零反作弊风险的 Windows FPS 练枪轨迹录制与 AI 复盘分析工具。  
> 自动监听 **KovaaK’s** 与 **Aimlabs** 的前台原生鼠标输入（Windows Raw Input），退出训练即刻生成包含 **六维能力评分、轨迹教练复盘、手部紧张度检测、8 种鼠标握法图解分析、动态灵敏度调试、KovaaK’s / Aimlabs 推荐场景与 20 分钟定制课表** 的离线交互式 HTML 报告。

![Desktop UI](docs/desktop-ui.png)

---

## ✨ 核心功能

- **无感自动录制 & 零封号风险**
  - 仅调用 Windows 原生 `Raw Input` 接口读取前台鼠标位移与左键事件，**不读取、不注入任何游戏内存**，100% 离线运行。
  - 开启 KovaaK’s 或 Aimlabs 自动开始记录，退出游戏自动保存 CSV 并生成复盘报告；支持系统托盘后台静默运行与开机自启。
- **六维瞄准能力专项评分 + 雷达图**
  - 自动识别训练模式（静态点射 `Clicking` / 动态跟枪 `Tracking` / 目标切换 `Target Switching` / 混合热身），分别评估：
    1. **路径直度（弹道效率）**
    2. **急停控枪（防过冲能力）**
    3. **微调定准（终段稳定性）**
    4. **甩枪节奏（定位与衔接）**
    5. **跟枪平滑（匀速控制）**
    6. **动作稳定（肌肉记忆与抗疲劳）**
- **轨迹教练深度复盘（先鼓励 → 再析因 → 再建议）**
  - 优先用真实数据肯定你的动作亮点给予鼓励，再精准拆解 1~3 个核心瓶颈（附带**一键跳转并慢放典型问题轨迹**按钮），最后给出可落地的动作口诀与下一轮冲分目标。
- **手部紧张度 / 绷紧过度检测**
  - 基于 **微调高频抖动、点击瞬时压抖、急停僵硬反弹、下压粘滞卡顿、后半程紧绷累积** 5 项客观轨迹指标，输出 `0–100` 综合手部紧张指数与全程 10 段走势热力图，精准判断是否存在“死捏鼠标 / 手部过度绷紧”。
- **8 种细分鼠标握法双视图配图 & 专属分析**
  - 内置 **标准趴握 / 混合趴抓握 / 前抓握 / 后抓握 / 内扣前抓握 / 倾腕抓握 / 纯指握 / 1-3-1 三指抓握** 8 套俯视接触热区 + 侧视指弓示意图，点击即可结合本轮真实轨迹给出握法适配诊断与专属放松要点。
- **动态灵敏度调试与适配区间（v2.2 新增）**
  - 支持**自动读取本地 KovaaK’s / Aimlabs 游戏灵敏度配置**（也支持随时手动填写/修改 DPI、灵敏度与游戏比例模板：`Valorant / CS2-Apex / OW2-COD / R6 / cm/360°`）。
  - 结合过冲回拉率、微调微颤、路径直度与定位耗时动态给出小幅微调建议与 **±8% 个人舒适适配区间**，并自动记录跨轮次练习历史对比（仅供参考，每个人的适应灵敏度是一个区间）。
- **KovaaK’s & Aimlabs 推荐项目 + 20 分钟定制课表**
  - 根据你的短板维度自动匹配对应平台热门场景（支持一键复制场景名），并生成 4 阶段 20 分钟练枪课表。
- **交互式轨迹回放实验室**
  - 全程鼠标移动速度曲线（含点击刻度标记）、按瞬时速度分段着色的单发轨迹图、理想直线虚线参照、过冲最远点标注，支持 `0.25x / 0.5x / 1.0x` 倍速回放与按问题类型筛选。

---

## 📸 报告预览

### 综合评分、六维雷达图与教练复盘
![Report Overview](docs/report-overview.png)

### 手部紧张度与绷紧过度检测
![Hand Tension](docs/report-tension.png)

### 8 种细分鼠标握法图解与专属轨迹分析
![Grip Analysis](docs/report-grip.png)

### 动态灵敏度调试与跨轮次追踪
![Sensitivity Tuner](docs/report-sensitivity.png)

---

## 🚀 快速使用（无需安装）

1. 前往本仓库右侧 **[Releases](../../releases)** 页面下载最新版的 `AimTrace.exe`（或 `AimTrace_v2.2_分享版.zip`）。
2. 双击运行 `AimTrace.exe`（基于 Windows 10/11 内置 `.NET Framework 4`，单文件约 200 KB，无需安装任何运行库）。
   > 若首次下载运行弹出 Windows SmartScreen 提示，点击 **「更多信息」→「仍要运行」** 即可。
3. 点击 **「更改目录」** 选择报告保存文件夹，并选择你的鼠标握法。
4. 正常打开 **KovaaK’s** 或 **Aimlabs** 练枪，退出后即可点击 **「打开最新复盘报告」** 查看完整复盘！

### 命令行批量分析模式
```powershell
AimTrace.exe --analyze "你的轨迹文件.csv" "输出目录"
```

---

## 🛠️ 从源码编译

只需 Windows 10/11 自带的 `.NET Framework 4` 编译器（`csc.exe`），无需安装 Visual Studio：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

编译完成后会在当前目录生成独立的单文件 `AimTrace.exe`（自动内嵌图标与离线报告模板 `ReportTemplate.html`）。

---

## 📁 项目结构

| 文件 | 说明 |
| --- | --- |
| `Program.cs` | 入口点、单实例互斥、托盘启动与 `--analyze` 命令行模式 |
| `Native.cs` | Windows Raw Input 监听、前台游戏进程检测、DWM 深色标题栏 |
| `SensitivityConfig.cs` | KovaaK’s / Aimlabs 灵敏度自动读取、cm/360° 换算与跨轮次历史存储 |
| `Storage.cs` | 设置持久化、CSV 录制/读写、HTML 报告导出 |
| `TraceAnalysis.cs` | 轨迹切分、六维评分引擎、教练反馈、手部紧张度检测与场景推荐 |
| `ModernControls.cs` | 深色电竞风自定义 WinForms 控件与矢量图标绘制 |
| `RecorderWindow.cs` | 桌面端主窗口、握法选择器与系统托盘管理 |
| `ReportTemplate.html` | 零外部依赖的单文件离线交互式复盘报告模板 |
| `build.ps1` | 一键编译打包脚本 |

---

## 💖 支持作者

如果 AimTrace 对你的练枪复盘有帮助，欢迎点个 **Star**，也可以在爱发电支持后续开发与维护：

- **爱发电主页**：[爱发电 · 连接创作者与粉丝的会员制平台](https://afdian.com/a/wsdeqa1)（`https://afdian.com/a/wsdeqa1`）

---

## 📄 开源协议

本项目基于 [MIT License](LICENSE) 开源，欢迎 Star、Fork 或提交 Issue / PR 一起完善！
