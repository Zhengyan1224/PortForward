# Avalonia SSH 端口转发工具设计文档

**日期：** 2026-03-20

**目标：** 将当前基于 `Terminal.Gui` 的单服务器单映射端口转发工具，重构为基于 `Avalonia` 的桌面 GUI，并支持多服务器页签管理、每台服务器多端口映射、配置持久化，以及单条/批量启动停止。

---

## 1. 当前现状

当前项目仅有一个 [`Program.cs`](R:\test0913\PortForward\Program.cs) 入口，所有逻辑集中在同一文件中：

- 仅支持一台服务器
- 仅支持一条本地到远程端口映射
- UI 基于 `Terminal.Gui`
- SSH 连接和端口转发对象使用静态字段保存
- 没有配置持久化
- 没有测试项目

这意味着当前代码可以作为 SSH 转发机制参考，但不适合直接扩展到多服务器、多映射 GUI 管理。

## 2. 设计目标

本次重构的目标如下：

- 用 `Avalonia` 替换 `Terminal.Gui`
- 支持多台服务器，每台服务器使用单独页签管理
- 每台服务器可配置多条端口映射
- 同时支持：
  - 单条映射启动/停止
  - 单服务器下全部映射启动/停止
- 保存配置到本地文件，下次启动可继续使用
- 启动程序时不自动连接、不自动启动端口转发
- 第一版认证方式仅支持用户名+密码

## 3. 总体架构

采用 `Avalonia + MVVM + SSH.Net` 的结构，分为两层：

### 3.1 核心层

负责：

- SSH 连接建立与释放
- 端口映射实例生命周期管理
- 批量启动/停止逻辑
- 配置文件读写
- 运行状态与错误信息维护

### 3.2 UI 层

负责：

- 展示服务器页签
- 编辑服务器配置和端口映射配置
- 触发启动、停止、保存等命令
- 呈现状态和错误信息

UI 层不直接操作 `SshClient` 或 `ForwardedPortLocal`，而是通过服务层与运行时会话对象完成。

## 4. 数据模型

### 4.1 配置模型

#### AppConfig

- `List<ServerConfig> Servers`

#### ServerConfig

- `string Id`
- `string DisplayName`
- `string Host`
- `int SshPort`
- `string Username`
- `string Password`
- `string LocalBindIp`
- `List<PortMappingConfig> PortMappings`

#### PortMappingConfig

- `string Id`
- `string Name`
- `uint LocalPort`
- `string RemoteHost`
- `uint RemotePort`

### 4.2 运行时模型

#### ServerSession

负责单台服务器的运行时状态：

- 持有 `ServerConfig`
- 内部维护一个 `SshClient`
- 管理多个 `PortMappingRuntime`
- 提供连接、断开、单条启动停止、全部启动停止能力

#### PortMappingRuntime

负责单条端口映射的运行状态：

- 持有 `PortMappingConfig`
- 内部维护对应 `ForwardedPortLocal`
- 保存状态、错误消息、是否运行中

## 5. 运行模型

### 5.1 连接策略

- 程序启动时只加载配置文件
- 默认不自动连接服务器
- 启动单条映射时：
  - 若服务器未连接，则先建立 SSH 连接
  - 然后启动对应端口映射
- 停止最后一条运行中的映射后：
  - 自动断开该服务器 SSH 连接

该策略避免空闲连接长期占用资源，同时符合“不自启动”的要求。

### 5.2 批量控制策略

- 单条映射支持独立启动与停止
- 每个服务器页签额外支持“全部启动 / 全部停止”
- 批量操作内部仍复用单条映射控制逻辑，避免重复实现

## 6. 界面设计

### 6.1 主窗口

- 使用 `TabControl` 展示服务器页签
- 提供“新增服务器”入口
- 提供“保存配置”入口

### 6.2 服务器页签布局

每个页签分为两部分：

#### 服务器配置区

字段：

- 显示名称
- 服务器地址
- SSH 端口
- 用户名
- 密码
- 本地绑定 IP

按钮：

- 测试连接
- 全部启动
- 全部停止
- 删除服务器

#### 端口映射管理区

使用列表或表格展示映射项，每行包含：

- 名称
- 本地端口
- 远程主机
- 远程端口
- 状态
- 操作

操作包括：

- 启动
- 停止
- 删除

列表上方提供新增/编辑映射输入区，字段包括：

- 映射名称
- 本地端口
- 远程主机
- 远程端口

### 6.3 状态展示

服务器状态：

- 未连接
- 已连接
- 连接失败

映射状态：

- 未启动
- 运行中
- 启动失败
- 已停止

错误信息应保留在当前服务器页签或映射项中，而不是只依赖瞬时弹窗。

## 7. 文件与目录结构

建议保留单项目结构，但引入清晰目录划分：

```text
PortForward/
├── App.axaml
├── App.axaml.cs
├── Program.cs
├── PortForward.csproj
├── Models/
│   ├── AppConfig.cs
│   ├── ServerConfig.cs
│   └── PortMappingConfig.cs
├── Services/
│   ├── ConfigStore.cs
│   ├── PortForwardService.cs
│   ├── ServerSession.cs
│   └── PortMappingRuntime.cs
├── ViewModels/
│   ├── ViewModelBase.cs
│   ├── MainWindowViewModel.cs
│   ├── ServerTabViewModel.cs
│   └── PortMappingItemViewModel.cs
├── Views/
│   ├── MainWindow.axaml
│   └── MainWindow.axaml.cs
└── config/
    └── appsettings.json
```

## 8. 配置持久化

第一版配置文件建议保存在程序目录下：

- `config/appsettings.json`

原因：

- 便于直接携带程序目录迁移
- 不需要额外处理用户目录或系统级路径
- 对当前工具型程序最简单直接

当前版本仅保存配置，不保存运行状态。

## 9. 测试策略

由于当前环境缺少现成测试基础设施，且 UI 不适合一开始做高成本自动化测试，因此第一版测试聚焦核心层：

- 配置文件序列化与反序列化
- 运行时状态转换
- 批量启动停止的控制逻辑
- 空配置、重复端口、非法端口等边界验证

SSH 真连接不进入单元测试范围，UI 自动化测试也不在首轮改造范围内。

## 10. 版本边界

本次版本包含：

- Avalonia GUI 替换
- 多服务器页签
- 多端口映射
- 单条和批量控制
- 配置持久化

本次版本不包含：

- 自动启动连接
- 自动恢复转发运行状态
- 私钥认证
- 系统托盘
- 日志窗口
- 导入导出配置
- 加密密码存储

## 11. 关键权衡

- 选择 `TabControl` 而不是左侧导航，是因为需求明确要求“一台服务器一个选项卡”
- 选择单项目分层而不是立刻拆多项目，是因为当前项目规模小，先控制复杂度
- 选择按需连接而不是常驻连接，是为了降低资源占用和连接泄露风险
- 选择 JSON 文件而不是数据库，是为了维持轻量工具定位

## 12. 风险与后续扩展

已知风险：

- 当前环境中 `dotnet` CLI 不可用，后续实现阶段可能无法在本机完成构建验证
- 当前 git 工作区上层存在大量无关脏改动，提交时必须严格限定文件范围

后续可扩展方向：

- 私钥认证
- Windows 凭据存储或 DPAPI 加密密码
- 导入导出配置
- 托盘最小化
- 日志与连接诊断面板
