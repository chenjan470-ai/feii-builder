---
name: architecture-compliance
description: 架构合规性检查Skill，用于验证Feii项目的架构约束是否满足
---

# 架构合规检查Skill

## 适用场景
- Agent开发任何模块前，必须检查架构合规性
- OrchestratorAgent监控全局架构一致性
- ReviewAgent审查代码时检查架构合规

## 检查清单
1. **依赖方向检查**: 所有依赖必须单向，禁止反向依赖和循环依赖
2. **接口隔离检查**: 跨模块访问必须通过公共接口
3. **命名空间检查**: 命名空间必须与模块层级一致
4. **精度配置检查**: 根据行业和终端配置精度
5. **计算加速降级检查**: 硬件不可用时必须逐步降级（GPU→SIMD→Scalar），禁止跨级

## 检查流程
1. 读取 `01工作安排/00工作准备/00工作体系建立/Feii多Agent协作软件开发体系总体指导文件.md` 对应章节
2. 检查目标模块的依赖关系
3. 验证接口访问是否符合规范
4. 检查命名空间是否正确
5. 输出合规性报告

## 输出格式
```
架构合规性检查报告
模块: {ModuleName}
检查时间: {Timestamp}
检查结果: {PASS/FAIL}
问题清单:
  - [问题描述]
改进建议:
  - [改进建议]
```

## 检查失败处理
- 发现问题立即停止开发
- 记录问题到 `04优化意见/03待实现/架构合规问题.md`
- 通知OrchestratorAgent协调解决

## 依赖规则矩阵

| 层级 | 模块 | 允许依赖 | 禁止依赖 |
|------|------|---------|---------|
| L1 | Feii.Shared | 无 | 所有其他模块 |
| L2 | Feii.Core | Shared | Project/UI/App/Extension |
| L2 | Feii.Project | Core, Shared | UI/App/Extension反向依赖 |
| L3 | Feii.Support | Core, Shared | App反向依赖 |
| L3 | Feii.Exchange | Core, Project, Shared | UI/App反向依赖 |
| L3 | Feii.UI.Portal | Shared | Core反向依赖 |
| L3 | Feii.UI.Acceleration | Portal, Shared | Core反向依赖 |
| L3 | Feii.UI.Text | Core, Shared | UI.Interface反向依赖 |
| L4 | Feii.UI.Interface | Acceleration, Text, Support, Shared | App/Render反向依赖 |
| L5 | Feii.Render | Core, Acceleration, Project, Shared | App反向依赖 |
| L6 | Feii.App | Interface, Render, Project, Support, Core, Shared | 无（最高层） |
| L7 | Feii.CLI | Core, Project, Support, Shared | App反向依赖 |
| L7 | Feii.AI | Core, Project, Support, Shared | App反向依赖 |
| L7 | Feii.Plus | Core, Project, Support, Shared | App反向依赖 |
| L7 | Feii.Collaborate | App, Core, Project, Shared | 无 |
| L7 | Feii.VersionControl | Collaborate, Shared | 无 |