# Feii模块开发模板

> **注意**: 本文件为模板文件，包含占位符 `{EntityName}` 等，不是有效的 C# 代码。
> 请勿尝试编译此文件，仅供参考和复制使用。

## 模块接口模板

```csharp
// I{EntityName}.cs
namespace Feii.{ModuleName}.{SubModule}
{
    /// <summary>
    /// {实体名称}接口
    /// </summary>
    public interface I{EntityName}
    {
        /// <summary>
        /// {属性描述}
        /// </summary>
        {ReturnType} {PropertyName} { get; }
        
        /// <summary>
        /// {方法描述}
        /// </summary>
        /// <param name="{param}">{参数描述}</param>
        /// <returns>{返回值描述}</returns>
        {ReturnType} {MethodName}({ParamType} {param});
    }
}
```

## 模块实现模板

```csharp
// {EntityName}.cs
using System;
using Feii.Shared;

namespace Feii.{ModuleName}.{SubModule}
{
    /// <summary>
    /// {实体名称}实现类
    /// </summary>
    public class {EntityName} : I{EntityName}
    {
        // 常量
        private const double DefaultTolerance = 1e-6;
        
        // 私有字段
        private readonly double _field;
        
        // 构造函数
        public {EntityName}()
        {
            // 初始化逻辑
        }
        
        // 属性
        public {ReturnType} {PropertyName} { get; }
        
        // 方法
        public {ReturnType} {MethodName}({ParamType} {param})
        {
            // 输入验证
            if ({param} == null)
                throw new ArgumentNullException(nameof({param}));
            
            // 实现逻辑
            
            return default;
        }
    }
}
```

## 模块测试模板

```csharp
// {EntityName}Tests.cs
using Xunit;
using Moq;
using FluentAssertions;
using Feii.{ModuleName}.{SubModule};

namespace Feii.Tests.{ModuleName}
{
    /// <summary>
    /// {实体名称}测试类
    /// </summary>
    public class {EntityName}Tests
    {
        [Fact]
        public void MethodName_ValidInput_ReturnsExpectedResult()
        {
            // Arrange
            var entity = new {EntityName}();
            var input = new {InputType}();
            
            // Act
            var result = entity.{MethodName}(input);
            
            // Assert
            result.Should().NotBeNull();
        }
        
        [Fact]
        public void MethodName_NullInput_ThrowsArgumentNullException()
        {
            // Arrange
            var entity = new {EntityName}();
            
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => entity.{MethodName}(null));
        }
    }
}
```

## 模块配置模板

```xml
<!-- {ModuleName}.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>Feii.{ModuleName}</RootNamespace>
    <AssemblyName>Feii.{ModuleName}</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\Feii.Shared\Feii.Shared.csproj" />
    <!-- 其他项目引用根据依赖添加 -->
  </ItemGroup>
</Project>
```

## 占位符说明

| 占位符 | 说明 | 示例 |
|-------|------|------|
| `{ModuleName}` | 模块名称 | `Core`, `Project`, `Support` |
| `{SubModule}` | 子模块名称 | `Geometry`, `Documents` |
| `{EntityName}` | 实体名称 | `Point3d`, `Vector3d` |
| `{ReturnType}` | 返回类型 | `double`, `Point3d`, `void` |
| `{PropertyName}` | 属性名称 | `X`, `Y`, `Length` |
| `{MethodName}` | 方法名称 | `CalculateDistance`, `GetBoundingBox` |
| `{ParamType}` | 参数类型 | `Point3d`, `Matrix` |
| `{param}` | 参数名称 | `point`, `vector`, `matrix` |
| `{InputType}` | 输入类型 | `Point3d`, `Line` |