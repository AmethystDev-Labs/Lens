# ARIA Sidebar
> **WinUI 3 Desktop Assistant — GPT-5.4 + Computer Use**
> 复刻并超越微软未完成的侧边栏 Copilot 设想

---

## 效果
- 右侧边栏，贴屏幕边缘，始终置顶
- **Win + Shift + A** 全局热键呼出/收起，带滑动动画
- 自动检测当前前台应用，感知屏幕内容
- 接入 GPT-5.4 Computer Use：AI 可直接替你点击、输入、操作任意窗口
- Mica / Acrylic 背景，原生 Windows 11 风格

---

## 快速开始

### 环境要求
- Windows 11 22H2+ (build 22621+)
- .NET 8 SDK
- Visual Studio 2022 17.8+ (含 Windows App SDK workload)

### 1. 克隆并配置 API Key

在 `Services/GptService.cs` 中替换 API Key，或通过环境变量注入：

```csharp
// App.xaml.cs → OnLaunched
var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
             ?? "sk-your-key-here";
_sidebarWindow = new SidebarWindow(apiKey);
```

### 2. 编译运行

```bash
dotnet build -c Release
dotnet run
```

或在 Visual Studio 中直接 F5。

---

## 项目结构

```
AriaSidebar/
├── App.xaml(.cs)              # 入口
├── SidebarWindow.xaml(.cs)    # 主窗口：定位、置顶、动画、热键
├── Controls/
│   ├── ChatInputBar           # 输入框（Enter 发送，Shift+Enter 换行）
│   ├── ChatMessageList        # 消息列表（待实现气泡渲染）
│   └── ScreenContextBar       # 屏幕感知状态栏
├── Services/
│   ├── GptService.cs          # GPT-5.4 流式 API + Computer Use 工具定义
│   ├── ScreenCaptureService.cs# GDI 截图 → Base64 JPEG
│   └── ComputerUseExecutor.cs # Win32 鼠标/键盘动作执行器
├── ViewModels/
│   └── ChatViewModel.cs       # MVVM 主逻辑
├── Models/
│   └── ChatMessage.cs         # 消息模型 + ActionBadge
└── Assets/
    └── Styles.xaml            # 图标按钮、气泡样式
```

---

## 下一步可扩展

| 功能 | 技术方案 |
|------|----------|
| 消息气泡 Markdown 渲染 | `CommunityToolkit.WinUI` MarkdownTextBlock |
| 多轮 Computer Use 循环 | 截图→发给模型→执行→再截图 的 agentic loop |
| 语音唤醒 | Windows Speech Recognition API |
| 历史记录持久化 | SQLite + EF Core |
| 设置页 | WinUI NavigationView |
| 开机自启 | Windows Task Scheduler / StartupTask API |

---

## 关于 Computer Use 权限

执行鼠标/键盘操作需要**普通用户权限**即可（`SendInput` / `keybd_event`）。  
如需操作管理员权限窗口（如 UAC 对话框），需要以管理员身份运行。
