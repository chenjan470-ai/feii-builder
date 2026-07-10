---
name: quality-verification
description: 质量验证框架Skill，用于统一Feii项目的质量关卡标准
---

# 质量验证框架Skill

## 适用场景
- TestAgent执行质量验证
- 专项Agent提交代码前自检
- OrchestratorAgent监控全局质量

## 测试框架标准

### 单元测试
- **框架**: xUnit + Moq + FluentAssertions
- **覆盖率要求**:
  - 核心几何层: ≥90%
  - UI框架层: ≥85%
  - 应用集成层: ≥80%
  - 扩展模块层: ≥75%
- **命名**: `{ClassName}Tests.cs`，测试方法 `TestMethod_Scenario_ExpectedResult`

### 集成测试
- **框架**: xUnit + TestHost + Microsoft.Extensions.DependencyInjection
- **标记**: `[Trait("Category", "Integration")]`
- **场景**: 跨模块调用、接口兼容性、依赖关系

### 架构测试
- **工具**: architecture-compliance Skill + 自定义检查器
- **范围**: 依赖方向、接口隔离、命名空间、精度配置、计算加速降级

### 性能测试
- **框架**: BenchmarkDotNet
- **基准指标**:
  - 10万顶点变换 ≤10ms
  - 部件加载 ≤300ms
  - 高频交互响应 ≤50ms
- **标记**: `[Trait("Category", "Performance")]`

### E2E测试
- **框架**: Playwright
- **场景**: 用户操作流程、界面交互验证
- **标记**: `[Trait("Category", "E2E")]`

## 质量关卡定义

### Gate 1: 编译通过
```yaml
name: 编译通过
criteria:
  - 0错误
  - 0警告
enforcement: 强制
failure_action: 停止提交
```

### Gate 2: 单元测试
```yaml
name: 单元测试
criteria:
  - 覆盖率≥80%
  - 所有测试通过
enforcement: 强制
failure_action: 修复后重试
```

### Gate 3: 架构合规
```yaml
name: 架构合规
criteria:
  - 依赖单向
  - 接口隔离
  - 命名空间正确
  - 精度配置正确
  - 计算加速降级正确
enforcement: 强制
failure_action: 修复后重试
```

### Gate 4: 性能测试（核心模块）
```yaml
name: 性能测试
criteria:
  - 10万顶点变换≤10ms
  - 部件加载≤300ms
  - 高频交互响应≤50ms
enforcement: 推荐
failure_action: 优化建议
```

### Gate 5: 集成测试
```yaml
name: 集成测试
criteria:
  - 跨模块调用正常
  - 接口兼容性正常
  - 依赖关系正常
enforcement: 强制
failure_action: 协调修复
```

## 测试执行流程
1. Agent提交代码 → 触发 Gate 1 编译检查
2. Gate 1 通过 → 执行 Gate 2 单元测试
3. Gate 2 通过 → 执行 Gate 3 架构测试
4. Gate 3 通过 → 执行 Gate 4 性能测试（可选）
5. Gate 4 通过 → 执行 Gate 5 集成测试
6. 所有 Gate 通过 → 批准提交

## 测试报告格式
```markdown
## 质量验证报告

**模块**: {ModuleName}
**验证时间**: {Timestamp}
**验证结果**: {PASS/FAIL}

### 单元测试
- 覆盖率: {Coverage}%
- 通过率: {PassRate}%
- 失败测试: {FailedTests}

### 集成测试
- 场景通过: {Passed}/{Total}
- 失败场景: {FailedScenarios}

### 架构测试
- 合规率: {Compliance}%
- 违规项: {Violations}

### 性能测试
- 性能达标: {PASS/FAIL}
- 性能数据: {PerformanceData}

### 问题清单
- [严重] {问题描述}
- [警告] {问题描述}
- [建议] {问题描述}

### 改进建议
- {改进建议}
```

## 测试失败处理流程
1. **单元测试失败** → Agent修复 → 重新执行
2. **集成测试失败** → 协调修复 → 重新执行
3. **架构测试失败** → Orchestrator介入 → 修复后重新执行
4. **性能测试失败** → 优化建议 → 可选修复

## 回归测试
- **触发时机**: 每次合并到 main 分支
- **范围**: 全量单元测试 + 集成测试
- **要求**: 所有测试必须通过