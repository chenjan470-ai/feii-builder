# Feii编码风格指南

## 命名规范

### 类命名
- PascalCase
- 名词或名词短语
- 避免缩写（常见缩写除外）

```csharp
// 正确
public class Point3d { }
public class BoundingBox { }
public class GeometryEngine { }

// 错误
public class point3d { }
public class BB { }
public class GeoEng { }
```

### 方法命名
- PascalCase
- 动词或动词短语
- 明确表达意图

```csharp
// 正确
public Point3d CalculateIntersection(Line line1, Line line2) { }
public bool TryGetBoundingBox(out BoundingBox box) { }
public void TransformPoints(Span<Point3d> points, Matrix matrix) { }

// 错误
public Point3d calc(Line l1, Line l2) { }
public void DoWork() { }
```

### 属性命名
- PascalCase
- 名词或形容词

```csharp
// 正确
public double X { get; set; }
public double Length { get; }
public bool IsValid { get; }

// 错误
public double x { get; set; }
public double get_length() { }
```

### 字段命名
- 私有字段: camelCase 加前缀 `_`
- 静态私有字段: camelCase 加前缀 `s_`
- 常量: PascalCase

```csharp
// 正确
private readonly double _tolerance;
private static int s_instanceCount;
public const double DefaultTolerance = 1e-6;

// 错误
private double tolerance;
private static int instanceCount;
public const double DEFAULT_TOLERANCE = 1e-6;
```

### 参数命名
- camelCase
- 描述性名称

```csharp
// 正确
public void Transform(Point3d point, Matrix matrix) { }
public void CalculateDistance(Point3d startPoint, Point3d endPoint) { }

// 错误
public void Transform(Point3d p, Matrix m) { }
public void CalculateDistance(Point3d p1, Point3d p2) { }
```

## 代码组织

### 文件结构
```csharp
// 1. 版权声明（可选）
// 2. using 语句
// 3. 命名空间
// 4. 类定义

using System;
using System.Collections.Generic;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维点几何类
    /// </summary>
    public class Point3d
    {
        // 常量
        public const double DefaultTolerance = 1e-6;
        
        // 静态字段
        private static int s_instanceCount;
        
        // 实例字段
        private readonly double _tolerance;
        
        // 构造函数
        public Point3d(double x, double y, double z) { }
        
        // 属性
        public double X { get; }
        
        // 方法
        public double DistanceTo(Point3d other) { }
    }
}
```

### 成员顺序
1. 常量
2. 静态字段
3. 实例字段
4. 构造函数
5. 析构函数
6. 属性
7. 索引器
8. 事件
9. 方法

## 注释规范

### XML文档注释
```csharp
/// <summary>
/// 计算两点之间的距离
/// </summary>
/// <param name="other">目标点</param>
/// <returns>距离值</returns>
/// <exception cref="ArgumentNullException">目标点为null时抛出</exception>
public double DistanceTo(Point3d other) { }
```

### 代码注释
```csharp
// 使用中文注释
// 单行注释用于简短说明

/*
 * 多行注释用于详细说明
 * 包含背景、实现思路、注意事项等
 */
```

## 代码质量

### 避免魔法数字
```csharp
// 错误
if (value > 0.001) { }

// 正确
private const double ComparisonTolerance = 1e-3;
if (value > ComparisonTolerance) { }
```

### 避免深层嵌套
```csharp
// 错误
if (condition1)
{
    if (condition2)
    {
        if (condition3)
        {
            DoSomething();
        }
    }
}

// 正确
if (!condition1) return;
if (!condition2) return;
if (!condition3) return;
DoSomething();
```

### 使用表达式体成员
```csharp
// 适用于简单属性和方法
public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
public override string ToString() => $"({X}, {Y}, {Z})";
```