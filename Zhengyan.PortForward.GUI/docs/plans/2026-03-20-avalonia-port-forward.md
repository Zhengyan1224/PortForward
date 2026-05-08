# Avalonia Port Forward Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** 将当前单文件 Terminal.Gui 版 SSH 端口转发工具重构为 Avalonia GUI，并支持多服务器页签、多端口映射、配置持久化，以及单条/批量启动停止。

**Architecture:** 使用单项目分层结构。`Models` 保存持久化配置，`Services` 负责 SSH 会话和端口转发运行时，`ViewModels` 暴露绑定状态与命令，`Views` 承载 Avalonia 界面。优先先搭建可测试的核心层，再接入 GUI。

**Tech Stack:** .NET, Avalonia, SSH.Net, System.Text.Json, xUnit

---

### Task 1: 切换项目基础依赖并建立目录骨架

**Files:**
- Modify: `R:\test0913\PortForward\PortForward.csproj`
- Modify: `R:\test0913\PortForward\Program.cs`
- Create: `R:\test0913\PortForward\App.axaml`
- Create: `R:\test0913\PortForward\App.axaml.cs`
- Create: `R:\test0913\PortForward\Views\MainWindow.axaml`
- Create: `R:\test0913\PortForward\Views\MainWindow.axaml.cs`
- Create: `R:\test0913\PortForward\ViewModels\ViewModelBase.cs`
- Create: `R:\test0913\PortForward\Models\.gitkeep`
- Create: `R:\test0913\PortForward\Services\.gitkeep`

**Step 1: 写依赖切换前的构建基线说明**

记录当前项目仍依赖 `Terminal.Gui`，目标是替换为 `Avalonia`，但保持 `SSH.Net`。

**Step 2: 修改项目文件**

- 移除 `Terminal.Gui`
- 增加 `Avalonia`
- 增加 `Avalonia.Desktop`
- 增加 `Avalonia.Themes.Fluent`
- 增加 MVVM 需要的包

**Step 3: 将入口改为 Avalonia 启动方式**

- `Program.cs` 改为 `BuildAvaloniaApp().StartWithClassicDesktopLifetime(args)`
- 增加 `App.axaml` 和 `App.axaml.cs`

**Step 4: 新建主窗口和基础 ViewModel**

- 创建空的 `MainWindow`
- 为后续绑定准备 `ViewModelBase`

**Step 5: 运行构建验证**

Run: `dotnet build`
Expected: Avalonia 项目可编译

### Task 2: 建立配置模型与配置存储

**Files:**
- Create: `R:\test0913\PortForward\Models\AppConfig.cs`
- Create: `R:\test0913\PortForward\Models\ServerConfig.cs`
- Create: `R:\test0913\PortForward\Models\PortMappingConfig.cs`
- Create: `R:\test0913\PortForward\Services\ConfigStore.cs`
- Create: `R:\test0913\PortForward\config\appsettings.json`

**Step 1: 写配置存储的失败测试**

需要新增测试项目，并先覆盖：

- 空文件时返回默认 `AppConfig`
- 保存后再次加载可以还原服务器和映射配置

**Step 2: 运行测试验证失败**

Run: `dotnet test`
Expected: 因 `ConfigStore` 不存在或行为未实现而失败

**Step 3: 写最小配置模型和 JSON 存储实现**

- 模型只包含当前需求字段
- 使用 `System.Text.Json`
- 若配置文件不存在则自动返回空配置

**Step 4: 再次运行测试**

Run: `dotnet test`
Expected: 配置读写相关测试通过

### Task 3: 为测试引入独立测试项目

**Files:**
- Modify: `R:\test0913\PortForward.sln`
- Create: `R:\test0913\PortForward.Tests\PortForward.Tests.csproj`
- Create: `R:\test0913\PortForward.Tests\ConfigStoreTests.cs`

**Step 1: 建立 xUnit 测试工程**

- 引入 `xunit`
- 引入 `Microsoft.NET.Test.Sdk`
- 引入 `xunit.runner.visualstudio`
- 引用主项目

**Step 2: 添加首个配置测试**

先只覆盖配置读写，不碰 SSH

**Step 3: 运行测试**

Run: `dotnet test R:\test0913\PortForward.sln`
Expected: 测试工程被发现并运行

### Task 4: 建立端口转发运行时核心

**Files:**
- Create: `R:\test0913\PortForward\Services\PortMappingRuntime.cs`
- Create: `R:\test0913\PortForward\Services\ServerSession.cs`
- Create: `R:\test0913\PortForward\Services\PortForwardService.cs`
- Create: `R:\test0913\PortForward\Models\PortMappingState.cs`
- Create: `R:\test0913\PortForward.Tests\ServerSessionTests.cs`

**Step 1: 写运行时状态测试**

覆盖：

- 新建会话默认未连接
- 启动映射时状态进入运行中
- 停止最后一条映射后连接自动关闭
- 全部停止会清空运行中映射状态

**Step 2: 运行测试验证失败**

Run: `dotnet test --filter ServerSessionTests`
Expected: 因 `ServerSession` 和状态模型未实现而失败

**Step 3: 抽象 SSH 依赖并实现最小运行时**

为了可测试：

- 不要在测试里直接依赖真实 SSH 连接
- 通过接口封装客户端和端口转发创建
- 生产环境用 `SSH.Net` 适配器实现

**Step 4: 运行测试验证通过**

Run: `dotnet test --filter ServerSessionTests`
Expected: 状态机相关测试通过

### Task 5: 接入 SSH.Net 适配层

**Files:**
- Create: `R:\test0913\PortForward\Services\SshClientAdapter.cs`
- Create: `R:\test0913\PortForward\Services\ISshClientAdapter.cs`
- Modify: `R:\test0913\PortForward\Services\ServerSession.cs`

**Step 1: 写适配层集成边界测试或最小契约测试**

目标不是连真实服务器，而是验证：

- `ServerSession` 通过接口驱动 SSH 客户端
- 启停映射会调用正确适配接口

**Step 2: 实现 SSH.Net 适配器**

- 负责创建 `SshClient`
- 负责创建 `ForwardedPortLocal`
- 负责启动、停止、断开

**Step 3: 运行测试**

Run: `dotnet test`
Expected: 核心逻辑测试仍通过

### Task 6: 建立主窗口 ViewModel 和服务器页签 ViewModel

**Files:**
- Create: `R:\test0913\PortForward\ViewModels\MainWindowViewModel.cs`
- Create: `R:\test0913\PortForward\ViewModels\ServerTabViewModel.cs`
- Create: `R:\test0913\PortForward\ViewModels\PortMappingItemViewModel.cs`
- Create: `R:\test0913\PortForward\Tests\ViewModelTests.cs`

**Step 1: 写 ViewModel 行为测试**

覆盖：

- 启动时从 `ConfigStore` 加载服务器列表
- 新增服务器后页签集合增加
- 新增映射后列表增加
- 删除映射和删除服务器同步更新配置集合

**Step 2: 运行测试验证失败**

Run: `dotnet test --filter ViewModelTests`
Expected: 因 ViewModel 未实现而失败

**Step 3: 实现最小 ViewModel**

- 暴露可绑定属性
- 提供保存配置、新增删除服务器、映射操作命令

**Step 4: 运行测试**

Run: `dotnet test --filter ViewModelTests`
Expected: ViewModel 测试通过

### Task 7: 构建 Avalonia 主界面

**Files:**
- Modify: `R:\test0913\PortForward\Views\MainWindow.axaml`
- Modify: `R:\test0913\PortForward\Views\MainWindow.axaml.cs`
- Modify: `R:\test0913\PortForward\App.axaml`

**Step 1: 实现服务器页签界面**

- 使用 `TabControl`
- 绑定服务器集合
- 提供新增服务器入口

**Step 2: 实现服务器配置区**

- 表单绑定主机、端口、用户名、密码、本地绑定 IP
- 布局同时容纳测试连接、全部启动、全部停止、删除服务器按钮

**Step 3: 实现映射列表区**

- 用 `DataGrid` 或 `ItemsControl`
- 显示状态和操作按钮
- 提供新增映射的输入区

**Step 4: 启动应用做人工验证**

Run: `dotnet run`
Expected: 主窗口可打开，能展示空状态和新增服务器页签

### Task 8: 打通 UI 与核心服务

**Files:**
- Modify: `R:\test0913\PortForward\App.axaml.cs`
- Modify: `R:\test0913\PortForward\Views\MainWindow.axaml.cs`
- Modify: `R:\test0913\PortForward\ViewModels\MainWindowViewModel.cs`
- Modify: `R:\test0913\PortForward\ViewModels\ServerTabViewModel.cs`
- Modify: `R:\test0913\PortForward\ViewModels\PortMappingItemViewModel.cs`

**Step 1: 将服务注入到 ViewModel**

- `ConfigStore`
- `PortForwardService`

**Step 2: 绑定单条启动停止**

- 点击行按钮可触发对应映射启动与停止
- 状态同步更新到界面

**Step 3: 绑定全部启动停止**

- 单服务器页签按钮触发批量控制

**Step 4: 运行测试和人工验证**

Run: `dotnet test`
Expected: 自动化测试保持通过

Run: `dotnet run`
Expected: 能完成增删改配和启动停止流程

### Task 9: 完善边界处理与退出清理

**Files:**
- Modify: `R:\test0913\PortForward\Services\PortForwardService.cs`
- Modify: `R:\test0913\PortForward\Services\ServerSession.cs`
- Modify: `R:\test0913\PortForward\ViewModels\ServerTabViewModel.cs`
- Modify: `R:\test0913\PortForward\Views\MainWindow.axaml.cs`
- Create: `R:\test0913\PortForward.Tests\ShutdownTests.cs`

**Step 1: 写退出与错误边界测试**

覆盖：

- 关闭程序时停止所有映射
- 删除运行中服务器前先停止其映射
- 启动失败后错误信息能留在状态中

**Step 2: 运行测试验证失败**

Run: `dotnet test --filter ShutdownTests`
Expected: 边界场景未实现导致失败

**Step 3: 实现退出清理和错误保留**

- 主窗口关闭时释放所有连接
- 启动失败时更新错误字段
- 删除运行中条目时先停后删

**Step 4: 运行测试**

Run: `dotnet test --filter ShutdownTests`
Expected: 边界测试通过

### Task 10: 完成验证与交付清单

**Files:**
- Modify: `R:\test0913\PortForward\build.bat`
- Modify: `R:\test0913\PortForward\docs\plans\2026-03-20-avalonia-port-forward.md`

**Step 1: 更新构建脚本**

- 让 `build.bat` 对 Avalonia 项目仍然可用

**Step 2: 运行完整验证**

Run: `dotnet test R:\test0913\PortForward.sln`
Expected: 所有测试通过

Run: `dotnet build R:\test0913\PortForward.sln`
Expected: 构建通过

Run: `dotnet publish -r win-x64 -p:PublishSingleFile=true`
Expected: 发布成功

**Step 3: 人工检查**

- 启动 GUI
- 新增两台服务器页签
- 为一台服务器新增多条映射
- 验证单条启动停止
- 验证全部启动停止
- 重启程序后配置仍存在

**Step 4: 更新计划状态**

在计划文档中记录：

- 已完成任务
- 被环境阻塞的验证项
- 剩余扩展项
