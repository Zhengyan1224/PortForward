# Zhengyan.PortForward

`Zhengyan.PortForward` 是一个基于 SSH 的本地端口转发工具。它包含 Avalonia 图形界面版和控制台版，两者共享同一套配置文件格式，可以在 Windows、Linux 和 macOS 上运行。

## 项目组成

```text
Zhengyan.PortForward
├─ Zhengyan.PortForward.GUI      Avalonia 图形界面项目
├─ Zhengyan.PortForward.CLI      控制台项目
├─ Zhengyan.PortForward.Core     共享配置模型和 SSH 转发服务
├─ Zhengyan.PortForward.Tests    单元测试项目
└─ Zhengyan.PortForward.sln      解决方案文件
```

核心职责如下：

- `Zhengyan.PortForward.GUI`：提供桌面窗口，用于编辑服务器、编辑端口映射、保存配置、测试连接、启动/停止转发。
- `Zhengyan.PortForward.CLI`：提供命令行工具，用于初始化配置、查看配置、追加服务器、追加端口映射、测试连接、启动转发。
- `Zhengyan.PortForward.Core`：提供 `AppConfig`、`ServerConfig`、`PortMappingConfig`、`ConfigStore`、`PortForwardService` 等共享代码，保证 GUI 和 CLI 的配置文件兼容。
- `Zhengyan.PortForward.Tests`：覆盖配置读写、SSH 会话状态、ViewModel 行为等基础逻辑。

## 功能概览

- 支持通过 SSH 建立本地端口转发。
- 支持配置多个 SSH 服务器。
- 每个 SSH 服务器支持多个端口映射。
- 支持按单个映射启动/停止，也支持按服务器批量启动/停止。
- GUI 和 CLI 共享同一个 JSON 配置格式。
- CLI 支持指定配置文件路径，便于脚本、服务、容器或多环境使用。
- 基于 .NET 和 Avalonia，目标是跨平台运行：Windows、Linux、macOS。

当前 SSH 登录方式使用用户名和密码。配置文件中的密码目前以明文 JSON 保存，请根据实际使用场景保护好配置文件权限。

## 环境要求

开发和运行源码需要安装：

- .NET SDK 10.0 或更高版本。
- 可用的 SSH 服务器账号。
- 本机可访问目标 SSH 服务器的网络环境。

查看本机 .NET SDK：

```bash
dotnet --info
```

还原、构建、测试：

```bash
dotnet restore Zhengyan.PortForward.sln
dotnet build Zhengyan.PortForward.sln
dotnet test Zhengyan.PortForward.Tests/Zhengyan.PortForward.Tests.csproj
```

Windows PowerShell 中也可以使用反斜杠路径：

```powershell
dotnet restore .\Zhengyan.PortForward.sln
dotnet build .\Zhengyan.PortForward.sln
dotnet test .\Zhengyan.PortForward.Tests\Zhengyan.PortForward.Tests.csproj
```

如果构建 Avalonia 项目时不希望发送 Avalonia 构建期遥测，可以设置：

```bash
AVALONIA_TELEMETRY_OPTOUT=1
```

PowerShell：

```powershell
$env:AVALONIA_TELEMETRY_OPTOUT = "1"
```

## 配置文件

GUI 和 CLI 使用完全相同的配置模型。默认配置路径由 `Zhengyan.PortForward.Core.Services.ConfigPathResolver` 解析。

解析顺序：

1. CLI 显式传入 `--config <path>` 时，优先使用该路径。
2. 环境变量 `ZHENGYAN_PORTFORWARD_CONFIG` 存在时，使用该环境变量指向的路径。
3. 如果程序所在目录下存在 `appsettings.json`，优先使用该路径，便于制作便携版。
4. 为兼容旧版，如果程序目录下的 `config/appsettings.json` 存在，则读取该旧路径。
5. 如果程序所在目录下没有配置文件且不适合写入，则使用用户应用数据目录下的默认路径：`Zhengyan.PortForward/appsettings.json`。
6. 如果以上路径都不存在，但程序所在目录可写，则新配置默认写入程序所在目录下的 `appsettings.json`。

推荐通过 CLI 查看当前默认配置路径：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- config-path
```

Windows PowerShell：

```powershell
dotnet run --project .\Zhengyan.PortForward.CLI\Zhengyan.PortForward.CLI.csproj -- config-path
```

使用指定配置文件：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- --config ./appsettings.json list
```

注意：`--config` 是全局选项，必须放在命令名称之前。正确写法是：

```bash
Zhengyan.PortForward.CLI --config ./appsettings.json list
```

不要写成：

```bash
Zhengyan.PortForward.CLI list --config ./appsettings.json
```

### 配置文件示例

```json
{
  "Servers": [
    {
      "Id": "server-1",
      "DisplayName": "生产服务器",
      "Host": "ssh.example.com",
      "SshPort": 22,
      "Username": "demo",
      "Password": "secret",
      "LocalBindIp": "127.0.0.1",
      "PortMappings": [
        {
          "Id": "mapping-1",
          "Name": "web",
          "LocalPort": 8080,
          "RemoteHost": "127.0.0.1",
          "RemotePort": 80
        },
        {
          "Id": "mapping-2",
          "Name": "mysql",
          "LocalPort": 13306,
          "RemoteHost": "127.0.0.1",
          "RemotePort": 3306
        }
      ]
    }
  ]
}
```

字段说明：

| 字段 | 说明 |
| --- | --- |
| `Servers` | SSH 服务器配置列表。 |
| `ServerConfig.Id` | 服务器唯一 ID。GUI/CLI 新增时会自动生成。 |
| `ServerConfig.DisplayName` | 服务器显示名称。CLI 可用它选择服务器，但名称重复时需要使用 ID。 |
| `ServerConfig.Host` | SSH 服务器地址，例如 `example.com` 或 `192.168.1.10`。 |
| `ServerConfig.SshPort` | SSH 端口，默认 `22`。 |
| `ServerConfig.Username` | SSH 用户名。 |
| `ServerConfig.Password` | SSH 密码。当前版本以明文保存。 |
| `ServerConfig.LocalBindIp` | 本地监听地址，默认 `127.0.0.1`。 |
| `PortMappings` | 当前服务器下的端口映射列表。 |
| `PortMappingConfig.Id` | 端口映射唯一 ID。GUI/CLI 新增时会自动生成。 |
| `PortMappingConfig.Name` | 映射名称。CLI 可用它选择映射，但名称重复时需要使用 ID。 |
| `PortMappingConfig.LocalPort` | 本机监听端口。 |
| `PortMappingConfig.RemoteHost` | SSH 服务器侧可访问的目标主机。常见值是 `127.0.0.1`。 |
| `PortMappingConfig.RemotePort` | SSH 服务器侧目标端口。 |

### 端口转发方向说明

每条映射表示：

```text
本机 LocalBindIp:LocalPort  ->  通过 SSH 服务器访问 RemoteHost:RemotePort
```

例如：

```json
{
  "LocalBindIp": "127.0.0.1",
  "LocalPort": 8080,
  "RemoteHost": "127.0.0.1",
  "RemotePort": 80
}
```

启动后，本机访问：

```text
http://127.0.0.1:8080
```

会通过 SSH 隧道转发到 SSH 服务器视角下的：

```text
127.0.0.1:80
```

注意 `RemoteHost` 是从 SSH 服务器所在网络环境解析的，不是从本机解析的。

## 运行 GUI

从源码运行 GUI：

```bash
dotnet run --project Zhengyan.PortForward.GUI/Zhengyan.PortForward.GUI.csproj
```

PowerShell：

```powershell
dotnet run --project .\Zhengyan.PortForward.GUI\Zhengyan.PortForward.GUI.csproj
```

GUI 启动后会自动加载共享配置文件。关闭窗口时会停止已经启动的转发会话。

### GUI 基本使用流程

1. 启动 GUI。
2. 点击新增服务器。
3. 填写服务器信息：
   - 显示名称。
   - SSH 服务器地址。
   - SSH 端口。
   - 用户名。
   - 密码。
   - 本地绑定 IP，通常保持 `127.0.0.1`。
4. 点击测试连接，确认 SSH 账号和网络可用。
5. 新增端口映射。
6. 填写映射信息：
   - 映射名称。
   - 本地端口。
   - 远程主机。
   - 远程端口。
7. 点击保存配置。
8. 按需启动单条映射，或启动当前服务器下的全部映射。
9. 使用完成后停止映射，或直接关闭窗口让程序停止所有会话。

### GUI 与配置保存

GUI 会在打开时加载配置。编辑服务器或映射后，需要点击保存配置才会写入 JSON 文件。

如果只是启动或停止端口转发，运行状态不会写入配置文件。配置文件只保存服务器和映射定义，不保存当前运行状态。

## 运行 CLI

从源码运行 CLI 的通用形式：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- <command> [options]
```

使用指定配置文件时：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- --config ./appsettings.json <command> [options]
```

发布后直接运行时，形式为：

```bash
Zhengyan.PortForward.CLI [--config <path>] <command> [options]
```

Windows 发布后通常是：

```powershell
.\Zhengyan.PortForward.CLI.exe [--config <path>] <command> [options]
```

Linux/macOS 发布后通常是：

```bash
./Zhengyan.PortForward.CLI [--config <path>] <command> [options]
```

### CLI 命令总览

```text
config-path
    输出默认配置文件路径。

init [--force]
    创建空配置文件。配置格式与 GUI 兼容。

list
    列出所有服务器和端口映射。

test [--server <id-or-name>]
    测试一个服务器，未指定 --server 时测试全部服务器。

start [--server <id-or-name>] [--mapping <id-or-name>]
    启动选中的端口映射并保持运行，按 Ctrl+C 停止。

add-server --name <name> --host <host> [--user <user>] [--password <password>] [--ssh-port <port>] [--bind <ip>]
    添加服务器配置。

add-mapping --server <id-or-name> --name <name> --local-port <port> --remote-port <port> [--remote-host <host>]
    给指定服务器添加端口映射。
```

### CLI 返回码

| 返回码 | 含义 |
| --- | --- |
| `0` | 命令成功。 |
| `1` | 运行时失败，例如连接失败、启动转发失败、部分停止失败。 |
| `2` | 参数错误或命令错误。 |

### 查看帮助

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- help
```

或发布后：

```bash
Zhengyan.PortForward.CLI help
```

### 查看配置路径

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- config-path
```

### 初始化配置

使用默认路径创建空配置：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- init
```

如果文件已经存在，命令会失败，避免覆盖已有配置。确认要覆盖时：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- init --force
```

指定配置文件路径：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- --config ./appsettings.json init
```

### 添加 SSH 服务器

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- add-server \
  --name prod \
  --host ssh.example.com \
  --user demo \
  --password secret \
  --ssh-port 22 \
  --bind 127.0.0.1
```

PowerShell：

```powershell
dotnet run --project .\Zhengyan.PortForward.CLI\Zhengyan.PortForward.CLI.csproj -- add-server `
  --name prod `
  --host ssh.example.com `
  --user demo `
  --password secret `
  --ssh-port 22 `
  --bind 127.0.0.1
```

参数说明：

| 参数 | 必填 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `--name` | 是 | 无 | 服务器显示名称。 |
| `--host` | 是 | 无 | SSH 服务器地址。 |
| `--user` / `--username` | 否 | 空字符串 | SSH 用户名。 |
| `--password` | 否 | 空字符串 | SSH 密码。 |
| `--ssh-port` | 否 | `22` | SSH 端口，范围 `1` 到 `65535`。 |
| `--bind` | 否 | `127.0.0.1` | 本地监听 IP。 |

命令成功后会输出服务器 ID，例如：

```text
Server added: 24f3ebb55acf467f80bdb27e7cce0281
```

后续命令可以用服务器 ID 或显示名称选择服务器。

### 添加端口映射

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- add-mapping \
  --server prod \
  --name web \
  --local-port 8080 \
  --remote-host 127.0.0.1 \
  --remote-port 80
```

PowerShell：

```powershell
dotnet run --project .\Zhengyan.PortForward.CLI\Zhengyan.PortForward.CLI.csproj -- add-mapping `
  --server prod `
  --name web `
  --local-port 8080 `
  --remote-host 127.0.0.1 `
  --remote-port 80
```

参数说明：

| 参数 | 必填 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `--server` / `-s` | 是 | 无 | 服务器 ID 或显示名称。 |
| `--name` | 是 | 无 | 映射名称。 |
| `--local-port` | 是 | 无 | 本机监听端口，范围 `1` 到 `65535`。 |
| `--remote-host` | 否 | `127.0.0.1` | SSH 服务器侧要访问的目标主机。 |
| `--remote-port` | 是 | 无 | SSH 服务器侧目标端口，范围 `1` 到 `65535`。 |

命令成功后会输出映射 ID，例如：

```text
Mapping added: 9ed5d0d0e72a41aab55d4188d21f18d7
```

后续命令可以用映射 ID 或映射名称选择映射。

### 列出配置

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- list
```

输出示例：

```text
Config: C:\Users\demo\AppData\Roaming\Zhengyan.PortForward\appsettings.json

24f3ebb55acf467f80bdb27e7cce0281  prod
  ssh: demo@ssh.example.com:22
  bind: 127.0.0.1
  9ed5d0d0e72a41aab55d4188d21f18d7  web  127.0.0.1:8080 -> 127.0.0.1:80
```

### 测试 SSH 连接

测试全部服务器：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- test
```

测试指定服务器：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- test --server prod
```

成功输出示例：

```text
OK    24f3ebb55acf467f80bdb27e7cce0281 prod demo@ssh.example.com:22
```

失败输出示例：

```text
FAIL  24f3ebb55acf467f80bdb27e7cce0281 prod demo@ssh.example.com:22  Permission denied
```

### 启动端口转发

启动某个服务器下的某条映射：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- start --server prod --mapping web
```

启动某个服务器下的全部映射：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- start --server prod
```

启动配置中的全部服务器和全部映射：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- start
```

启动成功后，CLI 会保持进程运行：

```text
START prod/web 127.0.0.1:8080->127.0.0.1:80
Forwarding is active. Press Ctrl+C to stop.
```

按 `Ctrl+C` 后，CLI 会停止已启动的映射并退出：

```text
STOP  prod/web 127.0.0.1:8080->127.0.0.1:80
```

## GUI 和 CLI 配置兼容

GUI 与 CLI 都依赖 `Zhengyan.PortForward.Core` 中的同一套模型：

- `AppConfig`
- `ServerConfig`
- `PortMappingConfig`
- `ConfigStore`
- `ConfigPathResolver`

因此：

- GUI 保存出来的配置文件可以直接被 CLI 使用。
- CLI `init`、`add-server`、`add-mapping` 写出的配置文件可以直接被 GUI 打开。
- 使用 `--config <path>` 可以让 CLI 指向任意 GUI 配置文件。
- 使用环境变量 `ZHENGYAN_PORTFORWARD_CONFIG` 可以让 GUI 和 CLI 都使用同一个固定配置路径。

示例：

```bash
export ZHENGYAN_PORTFORWARD_CONFIG=/home/demo/portforward/appsettings.json
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- list
dotnet run --project Zhengyan.PortForward.GUI/Zhengyan.PortForward.GUI.csproj
```

PowerShell：

```powershell
$env:ZHENGYAN_PORTFORWARD_CONFIG = "D:\configs\portforward\appsettings.json"
dotnet run --project .\Zhengyan.PortForward.CLI\Zhengyan.PortForward.CLI.csproj -- list
dotnet run --project .\Zhengyan.PortForward.GUI\Zhengyan.PortForward.GUI.csproj
```

## 发布

### 框架依赖发布

框架依赖发布要求目标机器已安装对应 .NET Runtime。

GUI：

```bash
dotnet publish Zhengyan.PortForward.GUI/Zhengyan.PortForward.GUI.csproj -c Release -o publish/gui
```

CLI：

```bash
dotnet publish Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -c Release -o publish/cli
```

### 自包含发布

自包含发布会把 .NET Runtime 一起打进发布目录，目标机器不需要额外安装 .NET Runtime，但发布体积会更大。

常用运行时标识：

| 平台 | RID |
| --- | --- |
| Windows x64 | `win-x64` |
| Windows ARM64 | `win-arm64` |
| Linux x64 | `linux-x64` |
| Linux ARM64 | `linux-arm64` |
| macOS Intel | `osx-x64` |
| macOS Apple Silicon | `osx-arm64` |

Windows x64 GUI：

```bash
dotnet publish Zhengyan.PortForward.GUI/Zhengyan.PortForward.GUI.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o publish/gui-win-x64
```

Windows x64 CLI：

```bash
dotnet publish Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o publish/cli-win-x64
```

Linux x64 CLI：

```bash
dotnet publish Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj \
  -c Release \
  -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o publish/cli-linux-x64
```

macOS Apple Silicon CLI：

```bash
dotnet publish Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o publish/cli-osx-arm64
```

Linux/macOS 发布后如果没有执行权限：

```bash
chmod +x publish/cli-linux-x64/Zhengyan.PortForward.CLI
```

或：

```bash
chmod +x publish/cli-osx-arm64/Zhengyan.PortForward.CLI
```

项目根目录下的 `Zhengyan.PortForward.GUI/build.bat` 提供了一个 Windows x64 GUI 发布示例。

## 常见使用场景

### 访问远程服务器上的 Web 服务

远程服务器的 `127.0.0.1:80` 有 Web 服务，但本机不能直接访问。配置：

```text
LocalBindIp: 127.0.0.1
LocalPort: 8080
RemoteHost: 127.0.0.1
RemotePort: 80
```

启动后本机访问：

```text
http://127.0.0.1:8080
```

### 访问远程内网数据库

SSH 服务器可以访问内网数据库 `10.0.0.20:3306`，本机不能直接访问。配置：

```text
LocalBindIp: 127.0.0.1
LocalPort: 13306
RemoteHost: 10.0.0.20
RemotePort: 3306
```

启动后本机数据库客户端连接：

```text
127.0.0.1:13306
```

### 允许局域网其他机器访问本机转发端口

默认 `LocalBindIp` 是 `127.0.0.1`，只有本机能访问。若确实需要让局域网其他机器访问，可以设置：

```text
LocalBindIp: 0.0.0.0
```

这会把本地端口暴露到本机所有网络接口。请确认防火墙、网络边界和访问控制，避免把敏感服务暴露给不可信网络。

## 常见问题

### 连接 SSH 失败

检查：

- `Host` 是否正确。
- `SshPort` 是否正确，默认是 `22`。
- 本机是否能访问 SSH 服务器。
- 用户名和密码是否正确。
- SSH 服务器是否允许密码登录。
- 防火墙、安全组、VPN、代理等网络条件是否阻断连接。

可以先用系统 SSH 客户端验证：

```bash
ssh demo@ssh.example.com -p 22
```

### 启动映射失败：端口被占用

如果本机 `LocalPort` 已被其他程序占用，映射会启动失败。换一个本地端口，或关闭占用该端口的进程。

Windows 查看端口占用：

```powershell
netstat -ano | findstr :8080
```

Linux/macOS 查看端口占用：

```bash
lsof -i :8080
```

### Linux/macOS 低端口无法绑定

在 Linux/macOS 上，`1` 到 `1023` 这类低端口通常需要管理员权限。建议使用 `1024` 以上端口，例如 `8080`、`13306`。

### 远程主机填什么

`RemoteHost` 是 SSH 服务器侧看到的目标地址：

- 如果目标服务就在 SSH 服务器本机，常用 `127.0.0.1`。
- 如果目标服务在 SSH 服务器可访问的内网机器上，填写该内网地址，例如 `10.0.0.20`。
- 如果目标服务是公网地址，也可以填写域名或公网 IP，但连接仍然由 SSH 服务器发起。

### CLI 选择服务器或映射时报名称重复

CLI 支持用 ID 或名称选择服务器/映射：

```bash
--server prod
--mapping web
```

如果名称重复，CLI 会要求使用 ID。可以先运行：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- list
```

然后复制对应 ID。

### 配置文件中的密码安全

当前版本把 `Password` 直接写入 JSON。建议：

- 不要把真实配置文件提交到 Git。
- 限制配置文件的文件系统权限。
- 对生产环境使用单独的最小权限 SSH 账号。
- 如果需要更强安全性，后续可以扩展为私钥认证、系统凭据管理器或交互式密码输入。

## 开发说明

解决方案构建：

```bash
dotnet build Zhengyan.PortForward.sln
```

运行测试：

```bash
dotnet test Zhengyan.PortForward.Tests/Zhengyan.PortForward.Tests.csproj
```

运行 GUI：

```bash
dotnet run --project Zhengyan.PortForward.GUI/Zhengyan.PortForward.GUI.csproj
```

运行 CLI：

```bash
dotnet run --project Zhengyan.PortForward.CLI/Zhengyan.PortForward.CLI.csproj -- help
```

清理构建产物：

```bash
dotnet clean Zhengyan.PortForward.sln
```

如果手动删除构建产物，通常只需要删除各项目下的 `bin` 和 `obj` 目录。
