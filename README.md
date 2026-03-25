# 飞信聊天记录导出工具

一个 .NET Framework 命令行工具，用于将飞信（Fetion）聊天记录从加密的 SQLite 数据库导出为 HTML 文件。

## 环境要求

- **Windows**（仅支持 Windows，不支持 .NET Core / .NET 5+）
- **.NET Framework 4.8** 运行时
- **Visual Studio** 或 **MSBuild**（用于编译）

## 功能特性

- 将聊天记录导出为 HTML 文件（每位联系人一个文件）
- 自动识别数据库格式（Original 或 V5）
- 通过 `--format` 选项强制指定格式
- 仿微信界面风格，消息左右对齐显示
- 支持文本或 JSON 格式的统计信息输出
- 跳过没有消息记录的联系人

## 使用方法

```bash
FetionHistoryExporter --database <路径> --fetion-id <飞信号> [选项]
```

### 选项

| 选项 | 说明 | 默认值 |
|------|------|--------|
| `-d, --database` | 飞信数据库文件路径 | 必填 |
| `-f, --fetion-id` | 用户飞信号（同时用作数据库密码） | 必填 |
| `-o, --output` | HTML 文件输出目录 | `./export` |
| `--format` | 强制指定格式（original/v5/auto） | `auto` |
| `--stats-format` | 统计信息输出格式（text/json） | `text` |
| `--export-all-tables-csv` | 将所有数据库表导出为 CSV 文件（保存至输出目录） | `false` |

### 示例

```bash
# 自动识别数据库格式
.\src\bin\x86\Release\FetionHistoryExporter.exe -d "C:\fetion.db" -f "12345678"

# 强制指定格式
.\src\bin\x86\Release\FetionHistoryExporter.exe -d "C:\fetion.db" -f "12345678" --format v5

# 输出 JSON 格式统计信息
.\src\bin\x86\Release\FetionHistoryExporter.exe -d "C:\fetion.db" -f "12345678" --stats-format json
```

## 依赖说明

> **注意**：飞信使用加密的 SQLite 数据库，本项目**只能使用 `System.Data.SQLite` 1.0.90 或更早版本**（当前使用 `1.0.90.0`），更高版本无法正常解密数据库。
>
> 同样由于加密库的限制，编译和运行时必须以 **x86** 为目标平台，不支持 AnyCPU 或 x64。

## 构建

```bash
msbuild FetionHistoryExporter.sln /p:Configuration=Release /p:Platform=x86
```

## 测试

```bash
dotnet test
```

## 数据库格式

本工具支持两种飞信数据库格式：

- **Original**：包含 `MessageBody` 表，通过该表识别此格式（Player、Message、MessageBody）
- **V5**：不含 `MessageBody` 表，通过 `Player` 和 `Message` 表识别，还包含 `GroupMessage` 表

工具可自动识别数据库格式，也可通过 `--format` 选项手动指定。

## 输出

导出的 HTML 文件模仿微信界面风格：
- 左侧：接收的消息（灰色气泡）
- 右侧：发送的消息（绿色气泡）
- 每条消息附带时间戳

## 许可证

MIT 许可证
