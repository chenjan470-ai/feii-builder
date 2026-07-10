# Feii Git Worktrees 初始化脚本
# 用于多Agent并行开发隔离
# 执行方式: 在 d:\000Feii-00\06Codes\Feii 目录下执行

# 创建worktrees目录
New-Item -ItemType Directory -Force -Path ".worktrees"

# 为各Agent创建worktree
# 注意：需要先创建对应的feature分支

# CoreAgent - 几何引擎模块
Write-Host "创建 CoreAgent worktree..."
git worktree add .worktrees\CoreAgent feature/core-module 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "CoreAgent worktree 可能已存在或分支不存在"
}

# ProjectAgent - 工程文档模块
Write-Host "创建 ProjectAgent worktree..."
git worktree add .worktrees\ProjectAgent feature/project-module 2>$null

# SupportAgent - 支撑服务模块
Write-Host "创建 SupportAgent worktree..."
git worktree add .worktrees\SupportAgent feature/support-module 2>$null

# UIAgent - UI框架模块
Write-Host "创建 UIAgent worktree..."
git worktree add .worktrees\UIAgent feature/ui-framework 2>$null

# RenderAgent - 渲染引擎模块
Write-Host "创建 RenderAgent worktree..."
git worktree add .worktrees\RenderAgent feature/render-engine 2>$null

# AppAgent - 应用集成模块
Write-Host "创建 AppAgent worktree..."
git worktree add .worktrees\AppAgent feature/app-integration 2>$null

# 验证worktrees
Write-Host "`n当前worktrees列表:"
git worktree list

Write-Host "`nWorktree初始化完成!"
Write-Host "各Agent在对应的 .worktrees\{AgentName} 目录中工作"