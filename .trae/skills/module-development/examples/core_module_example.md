# 模块开发示例：Feii.Core

## 场景描述
以 Feii.Core 模块的几何引擎部分为例，展示完整的模块开发流程。

## 开发流程

### Step 1: 接收任务单

```
任务单 #002: Feii.Core模块开发
├─ 模块名称: Feii.Core
├─ 开发范围: 几何引擎 + 计算加速子系统
├─ 质量关卡: 编译通过 + 单元测试≥90% + 架构合规100% + 性能指标满足
├─ 交付时间: 4周
└─ 负责Agent: CoreAgent
```

### Step 2: 架构合规检查

CoreAgent 执行 architecture-compliance Skill：

1. **依赖检查**:
   - Feii.Core 依赖 Feii.Shared ✓
   - 无反向依赖 ✓
   - 无循环依赖 ✓

2. **命名空间检查**:
   - `Feii.Core.Geometry` ✓
   - `Feii.Core.Acceleration` ✓

3. **接口隔离检查**:
   - 定义公共接口 IGeometry, IValidatable
   - 实现类在内部命名空间

### Step 3: 接口定义

ArchitectAgent 设计核心接口：

```csharp
// IGeometry.cs
namespace Feii.Core.Geometry
{
    public interface IGeometry
    {
        BoundingBox GetBoundingBox();
        bool IsValid { get; }
        IGeometry Transform(Matrix matrix);
    }
}

// IValidatable.cs
namespace Feii.Core
{
    public interface IValidatable
    {
        bool IsValid { get; }
        ValidationResult Validate();
    }
}
```

### Step 4: 并行开发

CoreAgent 在 `.worktrees/CoreAgent` 中开发：

```csharp
// Point3d.cs
namespace Feii.Core.Geometry
{
    public readonly struct Point3d : IGeometry, IEquatable<Point3d>
    {
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        
        public bool IsValid => !double.IsNaN(X) && !double.IsNaN(Y) && !double.IsNaN(Z);
        
        public Point3d(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        
        public BoundingBox GetBoundingBox() => new BoundingBox(this, this);
        
        public IGeometry Transform(Matrix matrix) => matrix * this;
        
        public double DistanceTo(Point3d other)
        {
            var dx = X - other.X;
            var dy = Y - other.Y;
            var dz = Z - other.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }
}
```

### Step 5: 编写测试

```csharp
// Point3dTests.cs
public class Point3dTests
{
    [Fact]
    public void Constructor_ValidInput_CreatesPoint()
    {
        var point = new Point3d(1, 2, 3);
        point.X.Should().Be(1);
        point.Y.Should().Be(2);
        point.Z.Should().Be(3);
    }
    
    [Fact]
    public void DistanceTo_TwoPoints_ReturnsCorrectDistance()
    {
        var p1 = new Point3d(0, 0, 0);
        var p2 = new Point3d(1, 0, 0);
        p1.DistanceTo(p2).Should().BeApproximately(1, 1e-10);
    }
}
```

### Step 6: 编译验证

```bash
cd .worktrees/CoreAgent
dotnet build --configuration Release --warnaserror
```

### Step 7: 测试验证

```bash
dotnet test --collect:"XPlat Code Coverage"
```

目标：覆盖率 ≥90%

### Step 8: 代码审查

ReviewAgent 执行 TRAE-code-review Skill，检查：
- 架构合规 ✓
- 代码质量 ✓
- 性能优化 ✓
- 安全检查 ✓

### Step 9: 提交合并

```bash
git add .
git commit -m "feat(core): 完成Point3d几何类实现"
git push origin feature/core-module
```

OrchestratorAgent 协调合并到 main 分支。

### Step 10: 记忆沉淀

写入记忆系统：
- 模块状态：Feii.Core → In Progress
- 架构决策：ADR-002 几何系统命名空间
- 最佳实践：BP-002 核心层使用Span

## 关键经验

1. **依赖检查先行**: 开发前必须验证依赖合规
2. **接口冻结机制**: 接口定义后冻结，避免后续冲突
3. **测试先行**: 每个类都需要完整的单元测试
4. **持续集成**: 每次提交都触发质量关卡验证