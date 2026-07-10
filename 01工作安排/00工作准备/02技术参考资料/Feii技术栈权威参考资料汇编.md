# Feii 技术栈权威参考资料汇编

> **文档定位**：为 Feii 三维软件开发各模块提供权威开源仓库、官方文档和参考实现指引。
>
> **适用范围**：Trae IDE SOLO 编码开发阶段，各 Agent 在实现对应模块时可参考借鉴。
>
> **更新维护**：由 Trae Work 定时任务（TW-008 Skills效果评估）周期性检查链接有效性，开发过程中发现新资源时由对应 Agent 即时补充。
>
>| **版本**：v1.1 | 编制日期：2026-07-10

---

## 目录

- [一、几何引擎 (Feii.Core)](#一几何引擎-feiicore)
- [二、GPU 计算加速 (Feii.Core.Gpu)](#二gpu-计算加速-feiicoregpu)
- [三、渲染引擎 (Feii.Render / Feii.UI.Gpu)](#三渲染引擎-feiirender--feiiuigpu)
- [四、文件交换格式 (Feii.Exchange)](#四文件交换格式-feiixchange)
- [五、UI 框架 (Feii.UI.*)](#五ui-框架-feiiui)
- [六、文本渲染 (Feii.UI.Text)](#六文本渲染-feiiuitext)
- [七、支撑服务 (Feii.Support)](#七支撑服务-feiisupport)
- [八、AI 集成 (Feii.AI)](#八ai-集成-feiiai)
- [九、多人协作 (Feii.Collaborate)](#九多人协作-feiicollaborate)
- [十、版本控制 (Feii.VersionControl)](#十版本控制-feiiversioncontrol)
- [十一、插件与 CLI (Feii.CLI / Feii.Plus)](#十一插件与-cli-feiicli--feiiplus)
- [十二、2D 布尔与计算几何](#十二2d-布尔与计算几何)
- [十三、数学基础库](#十三数学基础库)
- [十四、性能分析与测试](#十四性能分析与测试)
- [十五、命令系统参考模式](#十五命令系统参考模式)
- [附录：按模块快速索引](#附录按模块快速索引)
- [附录二：本地开源软件库备份清单](#附录二本地开源软件库备份清单)

---

## 一、几何引擎 (Feii.Core)

Feii.Core 对标 Rhino.Geometry，负责 NURBS 曲线曲面、BRep 实体、网格、布尔运算、变换等核心几何功能。

### 1.1 OpenNURBS — Rhino 官方开源 NURBS 库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/mcneel/opennurbs |
| **官方文档** | https://www.rhino3d.com/features/developer/opennurbs/ |
| **许可证** | MIT-like (免费使用，需遵守许可条款) |
| **语言** | C++ (提供 C# 绑定参考) |
| **关键特性** | 3DM 文件读写、NURBS 曲线/曲面、BRep 边界表示、Trim 曲面、跨平台 |
| **本地备份路径** | 无 |
| **参考建议** | **首要参考**：Feii.Core 的 NURBS/BRep 数据结构、精度控制、几何算法可直接对标其实现。3DM 文件格式解析逻辑具有极高参考价值。 |

### 1.2 Open CASCADE (OCCT) — 工业级 CAD 几何内核

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/Open-Cascade-SAS/OCCT |
| **官方文档** | https://dev.opencascade.org/doc/overview |
| **许可证** | LGPL |
| **语言** | C++ |
| **关键特性** | 完整 BRep/NURBS 建模内核、拓扑与几何分离、STEP/IGES 数据交换、可视化模块、布尔运算、曲面求交 |
| **本地备份路径** | `03开源软件库/01-CAD建模与几何处理/01-2GeoKernel/01-2-1-OCCT` |
| **参考建议** | **核心参考**：BRep 数据结构（TopoDS_Shape 层级）、布尔运算算法、曲面求交、拓扑遍历。Feii.Core.Geometry 的 BRep 设计可深度参考其 TopoDS 架构。 |

### 1.3 Geometry3Sharp — C# 动态网格处理库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/gradientspace/geometry3Sharp |
| **官方文档** | README + 博客教程（无独立文档站） |
| **许可证** | BSL-1.0 |
| **语言** | C# |
| **关键特性** | DMesh3 动态网格、网格简化/重网格化、隐式曲面、距离查询、点云处理、支持 Unity |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Core 的 Mesh 模块（网格数据结构、简化算法、法线计算）可直接参考。DMesh3 的半边数据结构实现尤为值得借鉴。 |

### 1.4 libigl — 头文件优先几何处理库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/libigl/libigl |
| **官方文档** | https://libigl.github.io/ |
| **许可证** | MPL-2.0 |
| **语言** | C++ (头文件库) |
| **关键特性** | 网格处理、参数化、曲面重建、离散微分几何、几何处理算法大全 |
| **本地备份路径** | 无 |
| **参考建议** | 网格算法参考（参数化、测地线、曲率计算、网格修复）。算法论文配套实现，学术权威性高。 |

### 1.5 CGAL — 计算几何算法库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/CGAL/cgal |
| **官方文档** | https://www.cgal.org/documentation.html |
| **许可证** | 双重许可 (GPL/LGPL 依模块而异) |
| **语言** | C++ |
| **关键特性** | 三角剖分、Voronoi 图、布尔运算、曲面重构、网格生成、Nef 多面体、凸包、排列 |
| **本地备份路径** | 无 |
| **参考建议** | 复杂几何算法参考（布尔运算、三角剖分、凸包）。Nef 多面体实现是 BRep 布尔运算的经典方案。 |

### 1.6 geometry-central — 现代表面网格处理

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/nmwsharp/geometry-central |
| **官方文档** | http://geometry-central.net/ |
| **许可证** | MIT |
| **语言** | C++ |
| **关键特性** | 表面网格处理、内在三角剖分、测地距离、方向场、离散微分几何算子 |
| **本地备份路径** | 无 |
| **参考建议** | 网格微分几何算法参考（测地距离、方向场、曲率流）。算法现代，文档优秀。 |

---

## 二、GPU 计算加速 (Feii.Core.Gpu)

Feii.Core.Gpu 负责 GPU 通用计算加速，技术路线：ILGPU (首选 C# 原生) + TileLang (Python 脚本专用)，降级链：GPU → SIMD → Scalar。

### 2.1 ILGPU — .NET JIT GPU 编译器

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/m4rs-mt/ILGPU |
| **官方文档** | https://ilgpu.net/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 纯 C# 编写 GPU 内核、JIT 编译为 CUDA/CPU 多线程、零原生依赖、共享内存/原子操作/调试支持 |
| **本地备份路径** | 无 |
| **参考建议** | **首选方案**：Feii.Core.Gpu 的核心 GPU 计算层应以 ILGPU 为首选技术。参考其内核编写模式、内存管理、性能优化策略。项目活跃，社区成熟。 |

### 2.2 ComputeSharp — DX12 GPU 计算

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/Sergio0694/ComputeSharp |
| **官方文档** | https://github.com/Sergio0694/ComputeSharp/wiki |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | C# 编写 HLSL 计算/像素着色器、源生成器编译、DX12 后端、生产级（Microsoft Store / Paint.NET 在用） |
| **本地备份路径** | 无 |
| **参考建议** | Windows 平台 GPU 计算备选方案。源生成器模式（编译时生成 HLSL）值得 Feii.Core.Gpu 的代码生成策略参考。 |

### 2.3 managedCuda — CUDA Driver API C# 封装

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/kunzmi/managedCuda |
| **官方文档** | README |
| **许可证** | MIT / BSD |
| **语言** | C# |
| **关键特性** | NVIDIA CUDA Driver API 完整 C# 封装、cuBLAS / cuFFT / cuDNN / cuRAND 全套绑定 |
| **本地备份路径** | 无 |
| **参考建议** | 需要直接调用 CUDA 的场景（如已有 CUDA 内核需要集成）。作为 ILGPU 的补充，非首选。 |

### 2.4 Silk.NET — .NET Foundation 跨平台图形/计算绑定

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/dotnet/Silk.NET |
| **官方文档** | https://dotnet.github.io/Silk.NET/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 绑定 OpenGL / Vulkan / OpenCL / OpenAL / OpenXR / GLFW / SDL / WebGPU / DirectX、.NET Foundation 官方项目 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.UI.Gpu 的 Vulkan 后端首选绑定库。Vulkan Compute 场景也可参考其 Vulkan 绑定。跨平台窗口和输入抽象同样适用于 Feii.UI.Portal。 |

---

## 三、渲染引擎 (Feii.Render / Feii.UI.Gpu)

Feii.Render 负责场景渲染、视口管线、材质、光照、后处理。Feii.UI.Gpu 负责 GPU 渲染后端抽象（Vulkan / D3D11 / OpenGL / Metal / WebGPU）。

### 3.1 Silk.NET — 跨平台图形绑定（详见 2.4）

| 参考建议 | Feii.UI.Gpu 的图形 API 绑定层首选。Vulkan / D3D11 / OpenGL 多后端统一抽象，与 Feii 的降级策略高度契合。 |

### 3.2 Veldrid — 跨平台图形 API 无关渲染库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/veldrid/veldrid |
| **官方文档** | https://mellinoe.github.io/veldrid-docs/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 统一资源/管线/命令列表抽象、支持 D3D11 / Vulkan / Metal / OpenGL / OpenGL ES |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Render 的渲染管线抽象层参考。其 Resource / Pipeline / CommandList 设计模式值得借鉴。**注意**：2023 年后公共更新停止，选型需评估维护风险。 |

### 3.3 Stride — 开源 C# 游戏引擎

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/stride3d/stride |
| **官方文档** | https://doc.stride3d.net/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 完整游戏引擎、Game Studio 编辑器、真实感渲染 / PBR / VR、高度模块化、多后端渲染 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Render 的渲染架构参考（场景图、材质系统、光照管线、后处理）。其渲染模块可独立使用，适合作为 CAD 渲染引擎的架构蓝本。 |

### 3.4 Avalonia UI — 跨平台 XAML UI 框架

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/AvaloniaUI/Avalonia |
| **官方文档** | https://docs.avaloniaui.net/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 自研渲染引擎（Skia / Direct2D / Vulkan / Metal 后端）、XAML 样式系统、跨平台（Windows / macOS / Linux / iOS / Android / WASM） |
| **本地备份路径** | `03开源软件库/02-UI框架与控件/02-1-Avalonia` |
| **参考建议** | Feii.UI.Interface 的渲染架构参考（自研渲染后端、场景图、控件渲染管线）。**注意**：Feii 的 UI 体系对标 WPF，Avalonia 作为 WPF 的跨平台精神续作，其设计模式具有高度参考价值。 |

---

## 四、文件交换格式 (Feii.Exchange)

Feii.Exchange 负责 IFC / STEP / IGES / glTF / DWG / DXF / FBX / PDF 等格式的读写转换。

### 4.1 IFC 格式

#### xBIM — .NET 原生 IFC 库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/xBimTeam/XbimEssentials |
| **官方文档** | http://docs.xbim.net/ |
| **许可证** | CDDL-1.0 |
| **语言** | C# |
| **关键特性** | IFC2x3 / IFC4 / IFC4x3 读写、几何引擎、WPF / Web UI 组件、完整 .NET 生态 |
| **本地备份路径** | 无 |
| **参考建议** | **IFC 首选参考**：Feii.Exchange 的 IFC 模块应深度参考。其 IFC 实体映射、几何解析、层次遍历模式是 .NET 平台最成熟的实现。 |

#### IfcOpenShell — C++/Python 开源 IFC 库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/IfcOpenShell/IfcOpenShell |
| **官方文档** | https://docs.ifcopenshell.org/ |
| **许可证** | LGPL-3.0 |
| **语言** | C++ / Python |
| **关键特性** | IFC2x3 至 IFC4x3 Add2 完整支持、IfcConvert 转换工具、Bonsai (Blender 插件)、几何解析 |
| **本地备份路径** | 无 |
| **参考建议** | IFC 几何解析和格式转换参考。其 IfcConvert 工具的转换逻辑对 Feii.Exchange 的 IFC 导出具有参考价值。 |

#### BuildingSMART IFC 标准

| 属性 | 内容 |
|------|------|
| **官方文档** | https://technical.buildingsmart.org/standards/ifc/ |
| **关键特性** | 国际 BIM 数据交换标准规范、IFC schema 定义、交换协议 |
| **本地备份路径** | 无 |
| **参考建议** | IFC 标准规范权威来源。Feii.Exchange 的 IFC 实现必须以 BuildingSMART 标准为准。 |

### 4.2 STEP / IGES 格式

#### Open CASCADE (OCCT) — STEP/IGES 数据交换（详见 1.2）

| 参考建议 | OCCT 的 STEP / IGES 读写模块 (STEPControl / IGESControl) 是工业级实现。Feii.Exchange 的 STEP/IGES 模块应深度参考其数据映射和拓扑转换逻辑。 |

#### STEPcode — STEP 文件解析与代码生成

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/stepcode/stepcode |
| **官方文档** | https://github.com/stepcode/stepcode/wiki |
| **许可证** | BSD-3-Clause |
| **语言** | C++ (含实验性 Python 支持) |
| **关键特性** | 读取 ISO 10303-11 EXPRESS schema 并生成 C++ 代码以读写 Part21 文件 |
| **本地备份路径** | 无 |
| **参考建议** | STEP 文件底层解析参考。EXPRESS schema 到代码的生成逻辑对理解 STEP 数据结构有帮助。 |

### 4.3 glTF 格式

#### SharpGLTF — .NET Standard glTF 2.0 库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/vpenades/SharpGLTF |
| **官方文档** | GitHub README + src 内各包 README |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 100% .NET Standard、glTF 2.0 读写、Core / Runtime / Toolkit 三层架构、3D Tiles 扩展 |
| **本地备份路径** | 无 |
| **参考建议** | **glTF 首选参考**：Feii.Exchange 的 glTF 模块应以 SharpGLTF 为主要参考。其三层架构设计（Core 数据模型 / Runtime GPU 就绪 / Toolkit 工具方法）与 Feii 的分层思想一致。 |

#### glTF-CSharp-Loader — Khronos 官方 C# 参考加载器

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/KhronosGroup/glTF-CSharp-Loader |
| **官方文档** | README（无独立文档站） |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | Khronos 官方、通过 schema 生成强类型类库、glTF / glb 读写 |
| **本地备份路径** | 无 |
| **参考建议** | glTF 标准合规性参考。作为 Khronos 官方实现，其数据模型定义是标准实现参考。 |

#### KhronosGroup glTF 规范

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/KhronosGroup/glTF |
| **官方规范** | https://registry.khronos.org/glTF/ |
| **关键特性** | Khronos 官方 glTF 2.0 标准规范、JSON schema、示例模型仓库 |
| **本地备份路径** | 无 |
| **参考建议** | glTF 格式规范权威来源。 |

### 4.4 DWG / DXF 格式

#### netDxf — 纯 C# DXF 读写库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/haplokuon/netDxf |
| **官方文档** | GitHub README + Wiki |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | AutoCAD 2000-2018 支持、文本和二进制格式、跨平台 .NET 4.8 / .NET 6+、纯 C# 无依赖 |
| **本地备份路径** | 无 |
| **参考建议** | **DXF 首选参考**：Feii.Exchange 的 DXF 模块应以此为主要参考。其实体映射、图层管理、块引用处理逻辑成熟稳定。 |

#### AutoCAD .NET API

| 属性 | 内容 |
|------|------|
| **官方文档** | https://help.autodesk.com/view/OARX/2024/ENU/ |
| **关键特性** | Autodesk 官方托管 API、DWG / DXF 原生读写、对象建模、图形编辑 |
| **本地备份路径** | 无 |
| **参考建议** | DWG 格式深度参考（需商业授权）。API 设计模式（Entity / Database / Transaction）对 Feii.Exchange 的 DWG 模块架构有参考价值。 |

#### ODA File Converter

| 属性 | 内容 |
|------|------|
| **官方页面** | https://www.opendesign.com/guestfiles/oda_file_converter |
| **关键特性** | Open Design Alliance 免费格式转换工具、DWG / DXF / DWF 跨版本批量转换 |
| **本地备份路径** | 无 |
| **参考建议** | DWG 版本兼容性参考。ODA 的 DWG 格式逆向工程成果是开源/免费 DWG 支持的重要参考。 |

### 4.5 FBX 格式

#### Assimp — 开源资产导入库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/assimp/assimp |
| **官方文档** | https://the-asset-importer-lib-documentation.readthedocs.io/en/latest/ |
| **许可证** | BSD-3-Clause |
| **语言** | C/C++ (含 .NET 绑定 AssimpNetter) |
| **关键特性** | 40+ 格式统一加载（含 FBX）、C/C++ API、网格后处理工具链、.NET 绑定 |
| **本地备份路径** | 无 |
| **参考建议** | **FBX 首选参考**：Feii.Exchange 的 FBX 模块应以 Assimp 为主要参考。其场景图、动画、材质的多格式统一抽象模式值得借鉴。 |

#### Autodesk FBX SDK

| 属性 | 内容 |
|------|------|
| **官方文档** | https://www.autodesk.com/developer-network/platform-technologies/fbx-sdk-2020-1-1 |
| **关键特性** | Autodesk 官方 C++ SDK、FBX 完整读写、场景图管理、动画/材质支持 |
| **本地备份路径** | 无 |
| **参考建议** | FBX 格式规范权威参考（需注册下载）。数据模型设计（FbxNode / FbxMesh / FbxMaterial）是 FBX 实现的行业标准。 |

### 4.6 PDF 格式

#### PDFsharp — .NET 跨平台 PDF 生成

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/empira/PDFsharp |
| **官方文档** | https://docs.pdfsharp.net/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | .NET 6/8/9/10 跨平台 PDF 生成、含 MigraDoc 文档布局引擎 |
| **本地备份路径** | 无 |
| **参考建议** | **PDF 首选参考**：Feii.Exchange 的 PDF 导出模块（3D PDF / 2D 图纸导出）应以此为主要参考。 |

#### PdfPig — 纯 .NET PDF 文本提取

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/UglyToad/PdfPig |
| **官方文档** | GitHub Wiki |
| **许可证** | Apache-2.0 |
| **语言** | C# |
| **关键特性** | 纯 .NET PDF 文本提取和内容分析、文档创建、布局分析、加密文档读取 |
| **本地备份路径** | 无 |
| **参考建议** | PDF 内容解析和文本提取参考。 |

---

## 五、UI 框架 (Feii.UI.*)

Feii.UI.Portal（窗口管理）、Feii.UI.Gpu（GPU 抽象）、Feii.UI.Text（文本渲染）、Feii.UI.Interface（UI 控件框架）共同构成完整的 UI 体系。

### 5.1 Avalonia UI — 跨平台 XAML UI 框架

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/AvaloniaUI/Avalonia |
| **官方文档** | https://docs.avaloniaui.net/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 跨平台 XAML、WPF 精神续作、自研渲染引擎、支持 .NET 10、Windows / macOS / Linux / iOS / Android / WASM |
| **本地备份路径** | `03开源软件库/02-UI框架与控件/02-1-Avalonia` |
| **参考建议** | **UI 框架首要参考**：Feii.UI.Interface 的控件体系、布局系统、样式系统、事件路由均可参考 Avalonia。其跨平台窗口抽象（Feii.UI.Portal）和渲染后端（Feii.UI.Gpu）也具有参考价值。 |

### 5.2 WPF — 微软官方 Windows UI 框架

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/dotnet/wpf |
| **官方文档** | https://learn.microsoft.com/dotnet/desktop/wpf/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 矢量渲染、XAML 声明式编程、丰富数据绑定、依赖属性系统、路由事件、控件模板 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.UI.Interface 的设计直接对标 WPF。依赖属性、路由事件、控件模板、数据绑定模式是 Feii UI 体系的核心参考。 |

### 5.3 CommunityToolkit.Mvvm — 微软官方 MVVM 工具包

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/CommunityToolkit/dotnet |
| **官方文档** | https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 源代码生成器自动生成属性和命令、支持 AOT、平台无关、.NET Standard 2.0+ |
| **本地备份路径** | 无 |
| **参考建议** | Feii.UI.Interface / Feii.App 的 MVVM 基础设施首选。源生成器模式可大幅减少 ViewModel 样板代码。 |

### 5.4 ReactiveUI — 跨平台响应式 MVVM

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/reactiveui/ReactiveUI |
| **官方文档** | https://reactiveui.net/docs/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 基于 Reactive Extensions 的响应式 MVVM、支持 Avalonia / WPF / MAUI / WinUI |
| **本地备份路径** | 无 |
| **参考建议** | Feii.App 中复杂交互逻辑（如 Gizmo 变换、实时参数调整）的响应式编程参考。 |

---

## 六、文本渲染 (Feii.UI.Text)

Feii.UI.Text 负责字体管理、文本整形（Shaping）、文本布局、字形缓存。

### 6.1 SkiaSharp — Google Skia 的 .NET 绑定

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/mono/SkiaSharp |
| **官方文档** | https://docs.microsoft.com/en-us/dotnet/api/SkiaSharp/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 跨平台 2D 图形渲染、文本/路径/图像/GPU 加速、覆盖全平台 |
| **本地备份路径** | `03开源软件库/05-场景图与图形库/05-3-SkiaSharp` |
| **参考建议** | **文本渲染核心参考**：SkiaSharp 包含完整的文本渲染管线（字体加载 → 整形 → 布局 → 光栅化）。Feii.UI.Text 的字形缓存和文本布局可参考其实现。 |

### 6.2 HarfBuzzSharp — HarfBuzz 文本整形 C# 绑定

| 属性 | 内容 |
|------|------|
| **归属** | SkiaSharp 生态（mono/SkiaSharp 维护） |
| **官方文档** | https://github.com/mono/SkiaSharp |
| **关键特性** | C# 绑定 HarfBuzz 文本整形引擎、复杂文字排版、GSUB/GPOS/OpenType 特性、Unicode 双向文本 |
| **本地备份路径** | `03开源软件库/05-场景图与图形库/05-3-SkiaSharp` |
| **参考建议** | Feii.UI.Text 的文本整形层核心依赖。复杂脚本（阿拉伯语、印地语等）的排版必须依赖 HarfBuzz。 |

### 6.3 SixLabors.Fonts — 跨平台字体排版库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/SixLabors/Fonts |
| **官方文档** | https://sixlabors.github.io/docs/ |
| **许可证** | Apache-2.0 |
| **语言** | C# |
| **关键特性** | TTF / OTF / WOFF / WOFF2 / 可变字体 / 彩色字体、完整 OpenType 布局引擎 |
| **本地备份路径** | 无 |
| **参考建议** | 字体解析和文字布局测量参考。作为纯 .NET 实现，对理解字体数据结构（CFF / glyf / GPOS / GSUB）有帮助。 |

---

## 七、支撑服务 (Feii.Support)

Feii.Support 负责 DI、事件总线、插件系统、Undo/Redo、序列化实现、性能监控。

### 7.1 MessagePack-CSharp — 高性能二进制序列化

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/MessagePack-CSharp/MessagePack-CSharp |
| **官方文档** | GitHub README |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 比 JSON 高效、比 Protobuf 易用、内置 LZ4 压缩、支持 Unity、.NET 生态最流行 MessagePack 实现 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Support 的网络传输序列化备选方案。与 System.Text.Json 形成互补（JSON 用于配置/调试，MessagePack 用于网络/缓存）。 |

### 7.2 protobuf-net — .NET Protobuf 实现

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/protobuf-net/protobuf-net |
| **官方文档** | https://protobuf-net.github.io/protobuf-net/ |
| **许可证** | Apache-2.0 |
| **语言** | C# |
| **关键特性** | .NET 生态最成熟的 Protobuf 实现、兼容 Google Protobuf 格式、Code-First / Contract-First 双模式 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Core.Gpu 的 TileLang gRPC 通信序列化、跨语言数据交换首选。 |

### 7.3 MemoryPack — C# 零拷贝二进制序列化

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/Cysharp/MemoryPack |
| **官方文档** | GitHub README |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | C# 专属零拷贝二进制序列化、基于 Source Generator 无反射、性能远超 JSON / Protobuf |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Core / Feii.Project 的大数组/几何数据序列化首选。零拷贝特性对三维数据（顶点缓冲区、索引缓冲区）的序列化性能提升显著。 |

### 7.4 BenchmarkDotNet — .NET 基准测试

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/dotnet/BenchmarkDotNet |
| **官方文档** | https://benchmarkdotnet.org/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 强大的基准测试库、自动生成统计报告、避免测量陷阱、支持内存分析 |
| **本地备份路径** | 无 |
| **参考建议** | Feii 全模块性能测试基础设施。几何算法、序列化、GPU 内核的性能对比测试均应以 BenchmarkDotNet 为工具。 |

---

## 八、AI 集成 (Feii.AI)

Feii.AI 负责智能辅助、参数推荐、自动建模、Python 脚本桥接。

### 8.1 Python.NET — Python 与 .NET 双向互操作

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/pythonnet/pythonnet |
| **官方文档** | https://pythonnet.github.io/pythonnet/ |
| **许可证** | MIT |
| **语言** | C# / Python |
| **关键特性** | Python 调用 .NET CLR 服务、双向互操作、保持原生执行速度、支持 .NET 6+ |
| **本地备份路径** | 无 |
| **参考建议** | **AI 桥接首选**：Feii.AI 的 Python 脚本执行层核心依赖。Blender API 兼容层（bpy / bmesh / mathutils 映射）基于此实现。 |

### 8.2 ML.NET — 微软官方 .NET 机器学习框架

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/dotnet/machinelearning |
| **官方文档** | https://dotnet.microsoft.com/learn/ml-dotnet |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 微软官方 .NET 跨平台 ML 框架、集成 TorchSharp 和 ONNX 互操作、AutoML |
| **本地备份路径** | 无 |
| **参考建议** | Feii.AI 的机器学习模型训练/推理参考。AutoML 功能可用于智能参数推荐和特征识别。 |

### 8.3 TorchSharp — PyTorch 的 .NET 绑定

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/dotnet/TorchSharp |
| **官方文档** | GitHub README |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | .NET 绑定 libtorch、支持 PyTorch 张量运算和神经网络、GPU 加速 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.AI 中需要直接运行深度学习模型推理的场景。与 ML.NET 形成互补（ML.NET 用于传统 ML，TorchSharp 用于深度学习）。 |

### 8.4 ONNX Runtime — 跨平台推理引擎

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/microsoft/onnxruntime |
| **官方文档** | https://onnxruntime.ai/ |
| **许可证** | MIT |
| **语言** | C++ / C# / Python / Java |
| **关键特性** | 跨平台高性能推理引擎、支持 CPU / GPU（CUDA / DirectML）、广泛的模型格式支持 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.AI 的模型部署首选。将训练好的模型（PyTorch/TensorFlow）导出为 ONNX 后，通过 ONNX Runtime 在 .NET 中高效推理。 |

---

## 九、多人协作 (Feii.Collaborate)

Feii.Collaborate 负责实时协同建模、冲突解决、权限管理。

### 9.1 Yjs — CRDT 共享数据类型库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/yjs/yjs |
| **官方文档** | https://docs.yjs.dev/ |
| **许可证** | MIT |
| **语言** | JavaScript / TypeScript (含多种语言绑定) |
| **关键特性** | 高性能 CRDT 共享数据类型、支持文本/数组/Map/Y.Map/Y.Array 自动冲突合并、无需中心化服务器 |
| **本地备份路径** | 无 |
| **参考建议** | **协作首选参考**：Feii.Collaborate 的实时协同编辑底层数据模型应参考 Yjs 的 CRDT 实现。其冲突合并算法和增量更新机制是多人协同建模的核心技术参考。 |

---

## 十、版本控制 (Feii.VersionControl)

Feii.VersionControl 负责设计历史、分支管理、变更追踪、回滚恢复。

### 10.1 LibGit2Sharp — .NET Git 操作库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/libgit2/libgit2sharp |
| **官方文档** | GitHub README |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | .NET 对 libgit2 的封装、仓库克隆/提交/分支/差异分析、无外部 Git 依赖 |
| **本地备份路径** | 无 |
| **参考建议** | **版本控制首选**：Feii.VersionControl 的 Git 操作层核心依赖。内置 Git 客户端、图纸变更追踪均可基于此实现。 |

---

## 十一、插件与 CLI (Feii.CLI / Feii.Plus)

### 11.1 .NET AssemblyLoadContext — 插件隔离加载

| 属性 | 内容 |
|------|------|
| **官方文档** | https://learn.microsoft.com/zh-cn/dotnet/core/dependency-loading/understanding-assemblyloadcontext |
| **关键特性** | 插件隔离加载、卸载与版本共存、AssemblyDependencyResolver 自动解析依赖 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Support / Feii.Plus 的插件系统核心机制。.NET 10 的 ALC 是插件热插拔的官方推荐方案。 |

### 11.2 MEF (Managed Extensibility Framework) — 声明式插件组合

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/dotnet/corefx (System.ComponentModel.Composition) |
| **官方文档** | https://learn.microsoft.com/zh-cn/dotnet/framework/mef/ |
| **关键特性** | 基于契约的声明式插件组合、延迟加载、元数据发现、目录扫描 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Plus 的第三方插件生态参考。MEF 的 `[Export]` / `[Import]` 契约模式适合大型 CAD 系统的模块化扩展。 |

---

## 十二、2D 布尔与计算几何

Feii.Core 和 Feii.Exchange 均涉及 2D 布尔运算和多边形处理。

### 12.1 Clipper2 — Angus Johnson 多边形库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/AngusJohnson/Clipper2 |
| **官方文档** | https://www.angusj.com/clipper2/Docs/Overview.htm |
| **许可证** | BSL-1.0 |
| **语言** | C++ / C# / Delphi |
| **关键特性** | 多边形裁剪、偏移、布尔运算（交/并/差/XOR）、约束 Delaunay 三角化、支持整数/浮点坐标 |
| **本地备份路径** | 无 |
| **参考建议** | **2D 布尔首选**：Feii.Core 的 2D 布尔运算、Feii.Exchange 的 DXF/PDF 2D 图形处理均应以 Clipper2 为参考。文档明确说明 Feii 已选用此库。 |

### 12.2 Boost.Geometry

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/boostorg/geometry |
| **官方文档** | https://www.boost.org/doc/libs/release/doc/html/geometry.html |
| **许可证** | Boost Software License |
| **语言** | C++ |
| **关键特性** | 通用计算几何算法库、2D/3D、多种坐标系与几何概念、R-tree 空间索引 |
| **本地备份路径** | 无 |
| **参考建议** | 空间索引（R-tree）和通用几何算法参考。 |

---

## 十三、数学基础库

### 13.1 Math.NET Numerics — .NET 数值计算基础库

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/mathnet/mathnet-numerics |
| **官方文档** | https://numerics.mathdotnet.com/ |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 线性代数、FFT、统计、插值、回归、优化、可选 Intel MKL / OpenBLAS 原生后端 |
| **本地备份路径** | `03开源软件库/06-数学与GPU计算/06-1-MathNet-Spatial` |
| **参考建议** | Feii.Core 的数值计算辅助库参考。大规模矩阵运算、线性方程组求解可作为 System.Numerics 的补充。 |

### 13.2 System.Numerics.Vectors — .NET BCL 内置 SIMD

| 属性 | 内容 |
|------|------|
| **官方文档** | https://learn.microsoft.com/en-us/dotnet/api/system.numerics |
| **关键特性** | Vector2/3/4、Matrix4x4、Quaternion、JIT 自动 SIMD 加速、零依赖 |
| **本地备份路径** | 无 |
| **参考建议** | Feii.Core 的基础数学运算首选。.NET 10 的 JIT 对 System.Numerics 类型有深度优化，应优先使用而非第三方库。 |

---

## 十四、性能分析与测试

### 14.1 BenchmarkDotNet

详见 [7.4 BenchmarkDotNet](#74-benchmarkdotnet--net-基准测试)。

### 14.2 PerfView — 微软官方性能分析工具

| 属性 | 内容 |
|------|------|
| **GitHub** | https://github.com/microsoft/perfview |
| **官方文档** | GitHub README + Releases |
| **许可证** | MIT |
| **语言** | C# |
| **关键特性** | 微软官方免费性能分析工具、采集 ETW 数据、分析 CPU / 内存 / GC |
| **本地备份路径** | 无 |
| **参考建议** | Feii 应用程序 CPU 热点定位、内存泄漏排查、启动耗时分析首选工具。 |

---

## 十五、命令系统参考模式

Feii.App 的命令系统、Undo/Redo、Gizmo 交互等需要参考成熟 CAD 软件的设计模式。

### 15.1 Rhino Common 命令模式

| 属性 | 内容 |
|------|------|
| **官方文档** | https://developer.rhino3d.com/ |
| **关键特性** | 命令封装为 Command 类、RunCommand 内操作支持自动 Undo/Redo 堆栈、命令宏录制、命令行参数解析 |
| **本地备份路径** | `03开源软件库/00-综合参考/00-1-RhinoCommon` |
| **参考建议** | Feii.App 的命令系统（CommandDispatcher / CommandRegistrar / UndoAction）直接对标 Rhino Common 模式。其命令分层（文档级/应用级/全局级）和事务边界管理值得深度参考。 |

### 15.2 Blender Operator 模式

| 属性 | 内容 |
|------|------|
| **官方文档** | https://docs.blender.org/api/current/bpy.ops.html |
| **关键特性** | 每个操作封装为 Operator 对象、含 execute / undo / redo / poll 方法、与场景数据解耦、支持宏录制 |
| **本地备份路径** | `03开源软件库/00-综合参考/00-2-blender-main` |
| **参考建议** | Feii.App 的 Gizmo / 变换控制器设计参考。Operator 的 poll 方法（上下文可用性检查）模式对 Feii 的命令状态管理有参考价值。 |

---

## 附录：按模块快速索引

| Feii 模块 | 核心参考资料 | 辅助参考资料 |
|-----------|-------------|-------------|
| **Feii.Core** (几何引擎) | OpenNURBS, Open CASCADE, Geometry3Sharp | libigl, CGAL, geometry-central, Clipper2, System.Numerics |
| **Feii.Core.Gpu** (GPU计算) | ILGPU, Silk.NET.Vulkan | ComputeSharp, managedCuda |
| **Feii.Project** (工程文档) | OpenNURBS (3DM), MemoryPack | System.Text.Json Source Generator |
| **Feii.Support** (支撑服务) | .NET ALC, MEF | MessagePack-CSharp, protobuf-net, BenchmarkDotNet |
| **Feii.Exchange** (文件交换) | xBIM, SharpGLTF, netDxf, Assimp, PDFsharp | IfcOpenShell, Open CASCADE, glTF-CSharp-Loader, iText, PdfPig |
| **Feii.UI.Portal** (窗口管理) | Avalonia, WPF | Silk.NET (窗口抽象) |
| **Feii.UI.Gpu** (GPU渲染后端) | Silk.NET, Veldrid | Stride (渲染模块) |
| **Feii.UI.Text** (文本渲染) | HarfBuzzSharp, SkiaSharp | SixLabors.Fonts |
| **Feii.UI.Interface** (UI控件) | WPF, Avalonia | CommunityToolkit.Mvvm, ReactiveUI |
| **Feii.Render** (渲染引擎) | Stride, Veldrid | Silk.NET |
| **Feii.App** (应用程序) | Rhino Common (命令模式), Blender Operator | BenchmarkDotNet |
| **Feii.CLI** (命令行) | .NET ALC | — |
| **Feii.AI** (AI集成) | Python.NET, ML.NET, ONNX Runtime | TorchSharp |
| **Feii.Plus** (领域扩展) | .NET ALC, MEF | — |
| **Feii.Collaborate** (多人协作) | Yjs | — |
| **Feii.VersionControl** (版本控制) | LibGit2Sharp | — |

---

## 附录二：本地开源软件库备份清单

> 本清单记录已下载到 `03开源软件库/` 目录下的开源项目备份。当网络查询不顺畅时，可直接查阅本地备份源码。
>
> 维护规则：由 Trae Work 定时任务（TW-011）定期检查各项目GitHub最新版本，若本地版本落后>=2个版本号则提醒更新。

### 00-综合参考

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| RhinoCommon | https://github.com/mcneel/rhinocommon | `03开源软件库/00-综合参考/00-1-RhinoCommon` | 已备份 |
| Blender | https://github.com/blender/blender | `03开源软件库/00-综合参考/00-2-blender-main` | 已备份 |

### 01-CAD建模与几何处理

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| FreeCAD | https://github.com/FreeCAD/FreeCAD | `03开源软件库/01-CAD建模与几何处理/01-1CAD/01-1-1-FreeCAD` | 已备份 |
| LearnMiniCAD | 待确认 | `03开源软件库/01-CAD建模与几何处理/01-1CAD/01-1-2-LearnMiniCAD` | 已备份 |
| OpenCADStudio | 待确认 | `03开源软件库/01-CAD建模与几何处理/01-1CAD/01-1-3-OpenCADStudio` | 已备份 |
| OpenSCAD | https://github.com/openscad/openscad | `03开源软件库/01-CAD建模与几何处理/01-1CAD/01-1-4-OpenSCAD` | 已备份 |
| Open CASCADE (OCCT) | https://github.com/Open-Cascade-SAS/OCCT | `03开源软件库/01-CAD建模与几何处理/01-2GeoKernel/01-2-1-OCCT` | 已备份 |
| libopencad | https://github.com/sandyre/libopencad | `03开源软件库/01-CAD建模与几何处理/01-2GeoKernel/01-2-6-libopencad` | 已备份 |
| PtCloudMesh | 待确认 | `03开源软件库/01-CAD建模与几何处理/01-3PtCloudMesh` | 已备份 |
| BlenderPlugin | 待确认 | `03开源软件库/01-CAD建模与几何处理/01-4BlenderPlugin` | 已备份 |
| RhinoGH | 待确认 | `03开源软件库/01-CAD建模与几何处理/01-5RhinoGH` | 已备份 |
| Other | 待确认 | `03开源软件库/01-CAD建模与几何处理/01-6Other` | 已备份 |

### 02-UI框架与控件

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| Avalonia UI | https://github.com/AvaloniaUI/Avalonia | `03开源软件库/02-UI框架与控件/02-1-Avalonia` | 已备份 |
| Avalonia-SilkTemplate | 待确认 | `03开源软件库/02-UI框架与控件/02-2-Avalonia-SilkTemplate` | 已备份 |
| AvaloniaOpenGLTest | 待确认 | `03开源软件库/02-UI框架与控件/02-3-AvaloniaOpenGLTest` | 已备份 |
| Dock | https://github.com/wieslawsoltes/Dock | `03开源软件库/02-UI框架与控件/02-4-Dock` | 已备份 |
| AvaloniaUI-Silk | 待确认 | `03开源软件库/02-UI框架与控件/02-5-AvaloniaUI-Silk` | 已备份 |
| Avalonia-SilkExample | 待确认 | `03开源软件库/02-UI框架与控件/02-6-Avalonia-SilkExample` | 已备份 |
| xNode | https://github.com/Siccity/xNode | `03开源软件库/02-UI框架与控件/02-7-xNode` | 已备份 |
| NodeNetwork | https://github.com/Wouterdek/NodeNetwork | `03开源软件库/02-UI框架与控件/02-8-NodeNetwork` | 已备份 |
| Nodify | https://github.com/wieslawsoltes/Nodify | `03开源软件库/02-UI框架与控件/02-9-nodify` | 已备份 |
| VeloxDev | 待确认 | `03开源软件库/02-UI框架与控件/02-10-VeloxDev` | 已备份 |

### 03-图形渲染与引擎

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| General | 待确认 | `03开源软件库/03-图形渲染与引擎/03-1General` | 已备份 |
| Vulkan | 待确认 | `03开源软件库/03-图形渲染与引擎/03-2Vulkan` | 已备份 |
| DirectX | 待确认 | `03开源软件库/03-图形渲染与引擎/03-3DirectX` | 已备份 |
| OpenGL | 待确认 | `03开源软件库/03-图形渲染与引擎/03-4OpenGL` | 已备份 |
| UnityShader | 待确认 | `03开源软件库/03-图形渲染与引擎/03-5UnityShader` | 已备份 |
| CPURayECS | 待确认 | `03开源软件库/03-图形渲染与引擎/03-6CPURayECS` | 已备份 |

### 04-ImGui即时GUI

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| Dear ImGui | https://github.com/ocornut/imgui | `03开源软件库/04-ImGui即时GUI/04-1-imgui` | 已备份 |
| imgui-node-editor | https://github.com/thedmd/imgui-node-editor | `03开源软件库/04-ImGui即时GUI/04-2-imgui-node-editor` | 已备份 |
| imgui-docking | https://github.com/ocornut/imgui (docking分支) | `03开源软件库/04-ImGui即时GUI/04-3-imgui-docking` | 已备份 |
| Hexa.NET.ImGui | https://github.com/HexaEngine/Hexa.NET.ImGui | `03开源软件库/04-ImGui即时GUI/04-4-Hexa-Net-ImGui` | 已备份 |

### 05-场景图与图形库

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| OpenSceneGraph | https://github.com/openscenegraph/OpenSceneGraph | `03开源软件库/05-场景图与图形库/05-1-OpenSceneGraph` | 已备份 |
| Skia | https://github.com/google/skia | `03开源软件库/05-场景图与图形库/05-2-Skia` | 已备份 |
| SkiaSharp | https://github.com/mono/SkiaSharp | `03开源软件库/05-场景图与图形库/05-3-SkiaSharp` | 已备份 |

### 06-数学与GPU计算

| 项目名称 | GitHub地址 | 本地备份路径 | 状态 |
|---------|-----------|-------------|------|
| Math.NET Spatial | https://github.com/mathnet/mathnet-spatial | `03开源软件库/06-数学与GPU计算/06-1-MathNet-Spatial` | 已备份 |
| TileLang | https://github.com/tile-ai/tilelang | `03开源软件库/06-数学与GPU计算/06-2-tilelang` | 已备份 |

---

**说明**：标注"待确认"的项目为本地目录名，尚未确认对应的公开GitHub仓库地址。建议开发过程中逐步核实并补充。

---

## 持续更新说明

1. **链接有效性检查**：由 Trae Work TW-008（Skills 效果评估，每月1日）检查本文档中所有 URL 的有效性，发现失效链接时标记并提醒更新。
2. **新增资源补充**：各 Agent 在开发过程中发现新的权威参考资料时，应在对应模块开发完成后向本文档追加条目。
3. **版本管理**：本文档重大更新时递增版本号（v1.0 -> v1.1 -> v2.0），并在修订记录中注明更新内容和日期。
4. **与体系联动**：本文档作为《Feii 多 Agent 协作软件开发体系总体指导文件》的配套参考资料，各 Agent 的模块开发任务描述中应引用本文档对应章节。
