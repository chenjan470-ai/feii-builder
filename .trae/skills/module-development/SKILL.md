---
name: module-development
description: 模块开发流程Skill，用于指导Agent完成模块开发的完整流程
---

# 模块开发流程Skill

## 适用场景
- 专项Agent开发特定模块时遵循
- OrchestratorAgent下发任务单时参照
- TestAgent验证开发成果时检查

## 开发流程

### Step 1: 任务接收
从 OrchestratorAgent 接收任务单，包含：
- 模块名称
- 开发范围
- 质量关卡要求
- 交付时间
- 前置依赖

### Step 2: 架构合规检查
调用 `architecture-compliance` Skill：
1. 检查依赖方向是否正确
2. 检查接口隔离是否合规
3. 检查命名空间是否一致
4. 发现问题立即停止并上报

### Step 3: 接口定义
与 ArchitectAgent 协作：
1. 提出接口需求
2. ArchitectAgent 设计接口契约
3. OrchestratorAgent 审批冻结
4. 基于接口契约开发

### Step 4: 并行开发
在 Git Worktree 中独立开发：
1. 创建独立 worktree
2. 调用 `coding-standards` Skill 编写代码
3. 持续编译验证
4. 持续单元测试

### Step 5: 代码审查
ReviewAgent 审查代码：
1. 架构合规审查
2. 代码质量审查
3. 性能分析审查
4. 安全检查审查

### Step 6: 质量验证
TestAgent 验证质量关卡：
1. 编译通过（0错误0警告）
2. 单元测试（覆盖率≥80%）
3. 架构合规（100%合规）
4. 性能测试（满足性能指标）

### Step 7: 提交合并
OrchestratorAgent 协调合并：
1. 提交代码到 feature 分支
2. 检查依赖冲突
3. 协调合并顺序
4. 回归测试验证
5. 合并到 main 分支

### Step 8: 记忆沉淀
写入记忆系统：
1. 模块状态记录
2. 架构决策记录
3. 经验教训记录
4. 最佳实践记录

## 质量关卡标准

| 关卡 | 要求 | 执行时机 |
|------|------|---------|
| 编译通过 | 0错误0警告 | 每次提交 |
| 单元测试 | 覆盖率≥80% | 每次提交 |
| 架构合规 | 100%合规 | 每次提交 |
| 性能测试 | 满足指标 | 核心模块 |
| 集成测试 | 接口兼容 | 合并前 |

## 模块优先级

| 优先级 | 模块 | 开发顺序 | 依赖关系 |
|-------|------|---------|---------|
| P0 | Feii.Shared | 第1个 | 无依赖 |
| P0 | Feii.Core | 第2个 | →Shared |
| P0-P1 | Feii.Project | 第3个 | →Core |
| P0-P1 | Feii.Support | 第4个 | →Core |
| P1-P2 | Feii.UI.Portal | 可并行 | →Shared |
| P1-P2 | Feii.UI.Acceleration | Portal后 | →Portal |
| P1-P2 | Feii.UI.Text | 可并行 | →Core |
| P1-P2 | Feii.UI.Interface | 高依赖 | →Acceleration+Text+Support |
| P2-P3 | Feii.Render | 高依赖 | →Core+Acceleration+Project |
| P2-P3 | Feii.App | 最高依赖 | →Interface+Render+Project |

## 开发进度模板

```markdown
### {ModuleName} 模块开发进度

**当前状态**: {To Do/In Progress/Done/Blocked}
**负责Agent**: {AgentName}
**开始时间**: {StartDate}
**进度**: {Percentage}%

**已完成子任务**:
- [x] {子任务1}
- [x] {子任务2}

**进行中子任务**:
- [ ] {子任务3} - {进度描述}

**待完成子任务**:
- [ ] {子任务4}
- [ ] {子任务5}

**质量关卡状态**:
- 编译通过: {PASS/PENDING/FAIL}
- 单元测试: {PASS/PENDING/FAIL}
- 架构合规: {PASS/PENDING/FAIL}
- 性能测试: {PASS/PENDING/N/A}

**阻塞问题**: {问题描述或无}

**下一步计划**: {下一步描述}
```

## 检查清单
- [ ] 任务单已接收并理解
- [ ] 架构合规检查已完成
- [ ] 接口定义已冻结
- [ ] Git Worktree 已创建
- [ ] 编译通过无错误无警告
- [ ] 单元测试覆盖率达标
- [ ] 代码审查已通过
- [ ] 记忆已沉淀写入