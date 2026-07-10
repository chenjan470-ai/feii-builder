# Feii MCP服务器配置说明

**创建日期**: 2026-07-10
**状态**: 待初始化

---

## 当前配置

MCP服务器配置文件：`.trae/config/mcp_servers.json`

### 已配置的MCP服务器

| MCP服务器 | 路径配置 | 当前状态 |
|----------|---------|---------|
| git-mcp | `d:\000Feii-00\06Codes\Feii` | ❌ 目录存在但无代码 |
| test-mcp | `d:\000Feii-00\06Codes\Feii\Feii.Tests` | ❌ 路径不存在 |
| build-mcp | `d:\000Feii-00\06Codes\Feii\Feii.sln` | ❌ 文件不存在 |
| coverage-mcp | `d:\000Feii-00\06Codes\Feii\Feii.Tests` | ❌ 路径不存在 |
| benchmark-mcp | `d:\000Feii-00\06Codes\Feii\Feii.PerformanceTests` | ❌ 路径不存在 |

---

## 初始化方案

### 方案1：从备份恢复（推荐）

将备份目录中的代码恢复到工作目录：

```powershell
# 备份源路径
$backupPath = "D:\000Feii-00\05备份\02过程代码备份\260710\Feii"

# 目标路径
$targetPath = "D:\000Feii-00\06Codes\Feii"

# 复制解决方案文件
Copy-Item -Path "$backupPath\Feii.sln" -Destination "$targetPath\"

# 复制所有项目目录
$projects = @(
    "Feii.Shared",
    "Feii.Core",
    "Feii.Core.Gpu",
    "Feii.Project",
    "Feii.Support",
    "Feii.Exchange",
    "Feii.UI.Portal",
    "Feii.UI.Gpu",
    "Feii.UI.Text",
    "Feii.UI.Interface",
    "Feii.Render",
    "Feii.App",
    "Feii.AI",
    "Feii.Tests"
)

foreach ($project in $projects) {
    Copy-Item -Path "$backupPath\$project" -Destination "$targetPath\$project" -Recurse
}

# 复制配置文件
Copy-Item -Path "$backupPath\.editorconfig" -Destination "$targetPath\" -Force
Copy-Item -Path "$backupPath\Directory.Build.props" -Destination "$targetPath\" -Force
```

### 方案2：创建新项目结构

如果需要全新开发，创建基础项目结构：

```powershell
# 创建目录结构
$basePath = "D:\000Feii-00\06Codes\Feii"
New-Item -ItemType Directory -Force -Path "$basePath"

# 创建核心模块目录
$modules = @(
    "Feii.Shared",
    "Feii.Core",
    "Feii.Core.Acceleration",
    "Feii.Project",
    "Feii.Support",
    "Feii.UI.Portal",
    "Feii.UI.Acceleration",
    "Feii.UI.Text",
    "Feii.UI.Interface",
    "Feii.Render",
    "Feii.App",
    "Feii.Exchange",
    "Feii.Tests",
    "Feii.PerformanceTests"
)

foreach ($module in $modules) {
    New-Item -ItemType Directory -Force -Path "$basePath\$module"
}
```

---

## 验证步骤

恢复或创建代码后，执行以下验证：

### 1. 验证编译

```powershell
cd D:\000Feii-00\06Codes\Feii
dotnet restore
dotnet build --configuration Release
```

### 2. 验证测试

```powershell
dotnet test --verbosity normal
```

### 3. 验证MCP服务器

在Trae IDE中：
1. Settings → MCP Servers
2. 验证各MCP服务器状态为"Connected"
3. 测试git-mcp执行简单命令

---

## 路径配置说明

### Git仓库路径

当前Git仓库根目录：`D:\000Feii-00`

Gitee远程仓库：
- URL: https://gitee.com/Flyar_World/feii.git
- 分支：main

GitHub远程仓库：
- URL: https://github.com/chenjan470-ai/feii-builder.git
- 分支：main

### MCP路径建议

如果采用Worktree方案（多Agent并行开发），建议更新MCP配置：

```json
{
  "mcpServers": {
    "git-mcp": {
      "env": {
        "GIT_REPO_PATH": "d:\\000Feii-00\\06Codes\\Feii\\.worktrees\\{AgentName}"
      }
    }
  }
}
```

每个Agent在独立的worktree中工作，避免文件冲突。

---

## 下一步

1. 选择初始化方案（恢复备份或新建）
2. 执行代码初始化
3. 验证编译和测试
4. 验证MCP服务器连接
5. 更新module_status.md记录模块状态

---

## 相关文件

- MCP配置：[.trae/config/mcp_servers.json](file:///D:\000Feii-00\.trae\config\mcp_servers.json)
- 备份目录：[05备份/02过程代码备份/260710/Feii/](file:///D:\000Feii-00\05备份\02过程代码备份\260710\Feii/)
- Worktree脚本：[06Codes/Feii/scripts/init_worktrees.ps1](file:///D:\000Feii-00\06Codes\Feii\scripts\init_worktrees.ps1)