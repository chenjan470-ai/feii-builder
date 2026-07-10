# 依赖检查示例

## 场景描述
检查 Feii.Core 模块的依赖关系是否符合架构规范。

## 检查过程

### 1. 读取模块定义
- 模块: Feii.Core
- 层级: L2
- 允许依赖: Feii.Shared
- 禁止依赖: Feii.Project, Feii.UI, Feii.App, Feii.Extension

### 2. 检查项目引用
打开 Feii.Core.csproj，检查 ItemGroup 中的 ProjectReference:

```xml
<ItemGroup>
  <ProjectReference Include="..\Feii.Shared\Feii.Shared.csproj" />
</ItemGroup>
```

### 3. 验证结果
- 引用了 Feii.Shared → 合规
- 无其他项目引用 → 合规

### 4. 检查代码引用
使用 Grep 搜索 using 语句:

```bash
grep -r "using Feii\." --include="*.cs" d:\000Feii-00\06Codes\Feii\Feii.Core
```

预期结果:
- 只有 `using Feii.Shared.*` 出现
- 无 `using Feii.Project.*`
- 无 `using Feii.UI.*`
- 无 `using Feii.App.*`

### 5. 检查结果
| 检查项 | 结果 |
|-------|------|
| 项目引用 | PASS |
| 命名空间引用 | PASS |
| 依赖方向 | PASS |
| 总体 | PASS |

## 问题处理

如果发现违规引用，处理步骤:
1. 记录问题到 `04优化意见/03待实现/架构合规问题.md`
2. 通知 OrchestratorAgent
3. 移除违规引用或重构代码
4. 重新执行检查