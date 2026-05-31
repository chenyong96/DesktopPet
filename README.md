# DesktopPet 🐱

> AI-powered desktop companion pet for Windows 10/11 — chat, play, and interact with a cute virtual pet right on your desktop.

> 基于 AI 的 Windows 桌面宠物助手 — 在桌面上养一只会聊天、能互动的虚拟宠物。

---

## ✨ Features | 功能特性

### 🐾 Pet Interaction | 宠物交互
- **Drag to move** — Click and drag the pet anywhere on screen
- **Double-click to chat** — Opens an AI-powered chat window
- **Right-click menu** — Access all features via context menu
- **System tray** — Minimize to tray, restore with double-click

### 🤖 AI Chat | AI 聊天
- **Multi-provider support** — OpenAI-compatible (DeepSeek/GPT), Anthropic Claude API, or local Claude Code CLI
- **Customizable personality** — Edit the system prompt to define your pet's character
- **QQ-style chat bubbles** — Clean left-right conversation layout
- **Chat history** — Conversations persist across sessions
- **Model switching** — Change models directly from the right-click menu

### 🎨 Appearance | 外观定制
- **18 built-in emojis** — Choose from 🐱🐶🐰🐼🐨🐸🦊🐧🦄🐙 and more
- **Custom images** — Use any PNG/JPG/GIF/BMP/WebP as your pet
- **Visual panel** — Select appearance from a popup grid

### 🎮 Animations | 动画效果
- **Idle breathing** — Gentle scale animation when idle
- **Random movement** — Pet wanders around the screen
- **Mouse attraction** — Pet follows your cursor
- **Edge bounce** — Bounces off screen edges
- **Auto sleep** — Becomes translucent after inactivity
- **One-shot actions** — Jump, shake, spin, play dead, mirror flip, rainbow colors

### ⚙️ Settings | 设置
- **API Key management** — Configure keys for multiple AI providers
- **Connection test** — Verify API connectivity before saving
- **Startup with Windows** — Auto-launch on boot
- **Config persistence** — All settings saved to local JSON with backup

---

## 🚀 Quick Start | 快速开始

### Download | 下载

Two versions available | 提供两个版本:

| Version | Size | Requirements |
|---------|------|-------------|
| **Self-contained** | ~72 MB | None — double-click to run |
| **Framework-dependent** | ~266 KB | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |

### Build from Source | 从源码编译

```bash
# Prerequisites: .NET 10 SDK
git clone https://github.com/chenyong96/DesktopPet.git
cd DesktopPet
dotnet build
dotnet run
```

### Publish | 发布

```bash
# Self-contained (no runtime required)
dotnet publish DesktopPet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish-self

# Framework-dependent (requires .NET 10)
dotnet publish DesktopPet.csproj -c Release -r win-x64 -o publish-fd
```

---

## 🔧 Configuration | 配置

### AI Providers | AI 服务商

| Provider | API Key Required | Notes |
|----------|-----------------|-------|
| **OpenAI Compatible** | Yes | DeepSeek, GPT, Zhipu, Moonshot, Qwen, etc. |
| **Anthropic Claude** | Yes | Native Claude Messages API |
| **Claude Code CLI** | No | Uses local `claude` command-line tool |

### Setting up Claude Code CLI | 配置本地 Claude CLI

```bash
npm install -g @anthropic-ai/claude-code
claude login
```

Then select "Claude Code CLI" as the provider in settings.

---

## 📁 Project Structure | 项目结构

```
DesktopPet/
├── App.xaml / App.xaml.cs          # Application entry
├── MainWindow.xaml / MainWindow.xaml.cs  # Main pet window + all animations
├── DesktopPet.csproj               # .NET 10 WPF project
├── Models/
│   ├── AppConfig.cs                # Configuration data models
│   └── SharedConstants.cs          # Shared emoji/model lists & constants
├── Services/
│   ├── AIService.cs                # AI API integration (multi-provider)
│   └── ConfigService.cs            # JSON config load/save with backup
└── Views/
    ├── ChatWindow.xaml / .cs       # QQ-style chat window
    └── SettingsWindow.xaml / .cs   # Full settings panel
```

---

## 🖱 Controls | 操作说明

| Action | Gesture |
|--------|---------|
| Move pet | Left-click + drag |
| AI chat | Double-click pet |
| Context menu | Right-click pet |
| Send message | Enter (chat window) |
| New line | Shift+Enter (chat window) |

---

## 🛠 Tech Stack | 技术栈

- **Framework:** .NET 10 (WPF + Windows Forms)
- **Language:** C# 12
- **Target OS:** Windows 10/11 x64
- **AI APIs:** OpenAI-compatible REST, Anthropic Messages API, Claude Code CLI
- **Serialization:** System.Text.Json

---

## 📝 Developer | 开发者

本软件为研发经营管理部-陈勇开发，如使用中遇到问题，请与本人反馈。

Developed by Chen Yong, R&D Operations Management Department. For issues or feedback, please contact the developer.

---

## 📄 License | 许可证

MIT License

Copyright (c) 2025 Chen Yong

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
