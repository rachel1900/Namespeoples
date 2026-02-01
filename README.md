# PdfDictionary — 译名手册

.NET 8 解决方案：从扫描版词典 PDF 做 OCR，生成 SQLite 数据库，**单一 MAUI 应用**支持 iOS、macOS（MacCatalyst）、Windows 双向查询。

## 项目结构

| 项目 | 说明 |
|------|------|
| **PdfDictionary.Core** | 共享类库：实体、DbContext、TextNormalizer、DictionaryRepository（含 async 查询） |
| **PdfDictionary.Importer** | 控制台程序（Mac/Windows）：PDF → OCR → 解析词条 → 写入 SQLite |
| **PdfDictionary.App** | .NET MAUI 应用：iOS + MacCatalyst（macOS 桌面）+ Windows 桌面，外文↔中文查询 |

## 构建与运行

### 环境要求

- .NET 8 SDK
- **Importer**：Mac 或 Windows；已安装 [Tesseract OCR](https://github.com/tesseract-ocr/tesseract)（含 `eng`、`chi_sim`）
- **App**：Mac 开发需 MAUI 工作负载（iOS、MacCatalyst）；Windows 需 Windows 目标。可选：`dotnet workload install maui`

### 在 macOS 上构建

在 Mac 上建议只构建 iOS + MacCatalyst（不构建 Windows，避免 SDK 解析问题）：

```bash
./build-mac.sh
# 或
dotnet build PdfDictionary.sln -p:BuildMacOnly=true
```

在 Windows 上构建全部目标（含 Windows 桌面）：`dotnet build PdfDictionary.sln`

### 1. 导入词典数据（生成 dict.db）

```bash
# 设置 Tesseract 数据目录（如未使用默认路径）
# Windows: set TESSDATA_PREFIX=C:\Program Files\Tesseract-OCR
# 或在 Program.cs 中修改 GetTessDataPath()

dotnet run --project src/PdfDictionary.Importer/PdfDictionary.Importer.csproj -- doc/你的词典.pdf
# 可选第二参数：数据库路径，默认 ./data/dict.db
```

### 2. 运行 MAUI 应用（iOS / macOS 桌面 / Windows）

- 将生成的 `dict.db` 放入 `src/PdfDictionary.App/Resources/Raw/`，在 .csproj 中添加 MauiAsset 将 `dict.db` 打包；首次启动时 `DatabaseService` 会复制到应用数据目录。
- 运行：`dotnet run --project src/PdfDictionary.App`（指定 `-f net8.0-ios` / `net8.0-maccatalyst` / `net8.0-windows` 选择平台）。

## 配置要点

- **Tesseract**：Importer 的 `Program.cs` 中 `GetTessDataPath()` 与 `TessLanguage`（默认 `"eng+chi_sim"`）。
- **App 数据库**：`PdfDictionary.App/Services/DatabaseService.cs` 负责从应用包复制 `dict.db` 到可写目录；在 .csproj 中通过 MauiAsset 打包 `Resources/Raw/dict.db`。

## 查询方式

- **外文 → 中文**：输入外文（如 `Aarikka` 或 `A a r i k k a`），按规范化后精确匹配词头，返回中文译名。
- **中文 → 外文**：输入中文（如 `阿里卡`），按规范化后模糊匹配中文字段，返回所有匹配词条。
