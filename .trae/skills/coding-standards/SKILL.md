---
name: coding-standards
description: Feii编码规范Skill，用于统一项目的编码标准和质量要求
---

# Feii编码规范Skill

## 适用场景
- 所有专项Agent编写代码时遵循
- ReviewAgent审查代码质量时参照
- TestAgent验证代码合规时检查

## 核心编码规范

### 1. 命名规范
- **类名**: PascalCase，如 `Point3d`, `Vector3d`
- **方法名**: PascalCase，如 `CalculateDistance`, `GetBoundingBox`
- **属性名**: PascalCase，如 `X`, `Y`, `Z`
- **字段名**: camelCase加前缀，私有字段 `_fieldName`
- **参数名**: camelCase，如 `point`, `vector`
- **常量名**: PascalCase，如 `MaxPrecision`, `DefaultTolerance`
- **命名空间**: 与模块层级一致，如 `Feii.Core.Geometry`

### 2. 类型使用规范
- **JSON序列化**: 统一使用 `System.Text.Json` 源生成模式
- **几何热路径**: 使用 `Span<T>`, `Memory<T>`, `ArrayPool<T>`
- **UI层**: 禁止直接操作 `Span`，禁止使用 `SIMD/Hardware Intrinsics`
- **异步操作**: 所有异步方法使用 `CancellationToken` 全链路传递

### 3. 代码质量规范
- **删除而非注释**: 不保留"临时禁用"代码，直接删除
- **无过度工程**: 只创建当前任务必需的抽象
- **唯一实现原则**: 同一功能只在一个地方实现，禁止重复代码
- **注释规范**: 使用标准中文注释，复杂逻辑必须有注释

### 4. 性能规范
- **核心几何层**: 热路径必须使用 `Span<T>` 优化
- **对象池**: 高频创建对象使用 `ArrayPool<T>` 或自定义对象池
- **GC压力**: 减少不必要的对象分配，避免频繁装箱拆箱
- **异步边界**: 正确使用 `async/await`，避免不必要的同步阻塞

### 5. 安全规范
- **输入验证**: 所有公共方法验证输入参数
- **异常处理**: 使用 `Result<T>` 模式而非异常抛出
- **资源释放**: 实现 `IDisposable` 的类型必须正确释放资源
- **线程安全**: 共享资源必须使用锁或其他同步机制

## 模块特定规范

### Feii.Core（几何引擎）
- 全量参照 `Rhino.Geometry` API设计
- 禁止反射，禁止 `INotifyPropertyChanged`
- 计算加速根据硬件自动选择最优策略（GPU→SIMD→Scalar）

### Feii.UI.Interface（UI框架）
- 对标 `Avalonia` + `Blender` 设计
- 响应式数据流使用 `System.Reactive`
- 禁止在UI层直接操作 `Span<T>`

### Feii.Render（渲染引擎）
- 使用 `Feii.UI.Acceleration` 提供的硬件抽象接口
- 渲染管线优化必须遵循降级链规则

## 检查清单
- [ ] 命名规范是否正确
- [ ] 类型使用是否合规
- [ ] 是否有重复代码
- [ ] 是否有"临时禁用"代码
- [ ] 性能优化是否到位
- [ ] 输入验证是否完整
- [ ] 资源释放是否正确

## 输出格式
```
编码规范检查报告
模块: {ModuleName}
检查时间: {Timestamp}
检查结果: {PASS/FAIL/WARNING}

规范评分:
  - 命名规范: {Score}/100
  - 类型使用: {Score}/100
  - 代码质量: {Score}/100
  - 性能规范: {Score}/100
  - 安全规范: {Score}/100

问题清单:
  - [严重] {问题描述}
  - [警告] {问题描述}
  - [建议] {问题描述}
```