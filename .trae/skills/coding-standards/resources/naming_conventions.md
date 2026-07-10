# Feii命名规范

## 基本规则

### 标识符命名
| 标识符类型 | 命名风格 | 示例 |
|-----------|---------|------|
| 命名空间 | PascalCase | `Feii.Core.Geometry` |
| 类 | PascalCase | `Point3d`, `BoundingBox` |
| 接口 | PascalCase + I前缀 | `IGeometry`, `IValidatable` |
| 结构体 | PascalCase | `Vector3d` |
| 枚举 | PascalCase | `ObjectType`, `GeometryType` |
| 枚举值 | PascalCase | `ObjectType.Point`, `ObjectType.Curve` |
| 常量 | PascalCase | `DefaultTolerance`, `MaxPrecision` |
| 属性 | PascalCase | `X`, `Y`, `Length`, `IsValid` |
| 方法 | PascalCase | `CalculateDistance`, `GetBoundingBox` |
| 私有字段 | _camelCase | `_tolerance`, `_points` |
| 静态私有字段 | s_camelCase | `s_instanceCount` |
| 参数 | camelCase | `point`, `vector`, `matrix` |
| 局部变量 | camelCase | `result`, `distance`, `index` |

## 命名空间规范

### 模块对应关系
```
Feii.Shared          → Feii.Shared, Feii.Shared.Errors, Feii.Shared.Logging
Feii.Core            → Feii.Core, Feii.Core.Geometry, Feii.Core.Acceleration
Feii.Project         → Feii.Project, Feii.Project.Documents
Feii.Support         → Feii.Support, Feii.Support.DI, Feii.Support.Events
Feii.UI.Portal       → Feii.UI.Portal
Feii.UI.Acceleration → Feii.UI.Acceleration
Feii.UI.Text         → Feii.UI.Text, Feii.UI.Text.Fonts
Feii.UI.Interface    → Feii.UI.Interface, Feii.UI.Interface.Controls
Feii.Render          → Feii.Render, Feii.Render.Passes
Feii.App             → Feii.App, Feii.App.Commands
Feii.Exchange        → Feii.Exchange, Feii.Exchange.Formats
Feii.CLI             → Feii.CLI
Feii.AI              → Feii.AI
Feii.Plus            → Feii.Plus.Architecture, Feii.Plus.Mechanical
```

## 类型命名规范

### 几何类命名
```
Point2d      - 二维点
Point3d      - 三维点
Vector2d     - 二维向量
Vector3d     - 三维向量
Line         - 直线
LineSegment  - 线段
Circle       - 圆
Arc          - 弧
Curve        - 曲线
Surface      - 曲面
Brep         - 边界表示实体
Mesh         - 网格
```

### 集合类命名
```
PointCollection    - 点集合
Point3dGrid        - 三维点网格
ObjectTable        - 对象表
LayerTable         - 图层表
```

### 接口命名
```
IGeometry          - 几何对象接口
IValidatable       - 可验证接口
ITransformable     - 可变换接口
ICloneable<T>      - 可克隆接口（泛型）
IComparable<T>     - 可比较接口（泛型）
```

### 枚举命名
```
ObjectType         - 对象类型
GeometryType       - 几何类型
CoordinateSystem   - 坐标系
ProjectionType     - 投影类型
```

## 方法命名规范

### 获取类方法
```
GetX()             - 获取属性
GetBoundingBox()   - 计算并返回
TryGetValue()      - 尝试获取，返回bool
```

### 设置类方法
```
SetX()             - 设置属性
SetTransform()     - 设置变换
```

### 计算类方法
```
CalculateDistance()     - 计算距离
ComputeBoundingBox()    - 计算包围盒
Evaluate()              - 求值
```

### 验证类方法
```
IsValid()          - 返回bool
Validate()         - 验证并抛出异常
TryValidate()      - 验证并返回bool
```

### 创建类方法
```
Create()           - 创建实例
CreateFromPoints() - 从点创建
Parse()            - 从字符串解析
TryParse()         - 尝试解析
```

## 特殊命名

### 异步方法
- 添加 `Async` 后缀
- 返回 `Task` 或 `Task<T>`

```csharp
public Task<Point3d> CalculateAsync(Point3d other, CancellationToken cancellationToken)
```

### 事件
- 使用动词或动词短语
- 使用现在时或过去时

```csharp
public event EventHandler ObjectAdded;
public event EventHandler ObjectAdding;
```

### 事件处理方法
- 使用 `On` 前缀

```csharp
protected virtual void OnObjectAdded(EventArgs e)
```

## 缩写规则

### 允许的缩写
```
3d     - 三维
2d     - 二维
Id     - 标识符
Xml    - 可扩展标记语言
Html   - 超文本标记语言
UI     - 用户界面
```

### 禁止的缩写
```
pt     → point
vec    → vector
calc   → calculate
dist   → distance
```