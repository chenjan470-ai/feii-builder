using System.Globalization;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// BRep序列化与反序列化
    /// 对标 OCCT BRepTools::Write/Read
    /// 支持将Brep结构序列化为文本格式，以及从文本格式反序列化重建Brep
    /// </summary>
    public static class BrepSerialization
    {
        /// <summary>序列化格式版本标识</summary>
        private const string HeaderTag = "FEII_BREP_V1";

        /// <summary>结束标记</summary>
        private const string EndTag = "END";

        #region 曲线/曲面类型标识

        /// <summary>曲线类型标识</summary>
        private static class CurveTypeId
        {
            public const int Line = 0;
            public const int Nurbs = 1;
            public const int Arc = 2;
            public const int Unknown = 99;
        }

        /// <summary>
        /// 曲面类型标识
        /// Sphere(2)/Cylinder(3)/Cone(4)为预留标识，
        /// 对应的SphereSurface/CylinderSurface/ConeSurface类尚未实现，
        /// 反序列化时将作为Unknown处理（返回null几何）
        /// </summary>
        private static class SurfaceTypeId
        {
            public const int Plane = 0;
            public const int Nurbs = 1;
            public const int Sphere = 2;
            public const int Cylinder = 3;
            public const int Cone = 4;
            public const int Unknown = 99;
        }

        #endregion

        #region Write — 序列化

        /// <summary>
        /// 将Brep序列化为文本字符串
        /// 格式按节组织：Header → Vertices → Curves3d → Curves2d → Surfaces → Edges → Loops → Trims → Faces → Shells
        /// </summary>
        /// <param name="brep">待序列化的Brep对象</param>
        /// <returns>序列化后的文本字符串</returns>
        public static string Write(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var writer = new StringWriter(CultureInfo.InvariantCulture);
            WriteHeader(brep, writer);
            WriteVertices(brep, writer);
            WriteCurves3d(brep, writer);
            WriteCurves2d(brep, writer);
            WriteSurfaces(brep, writer);
            WriteEdges(brep, writer);
            WriteLoops(brep, writer);
            WriteTrims(brep, writer);
            WriteFaces(brep, writer);
            WriteShells(brep, writer);
            writer.WriteLine(EndTag);
            return writer.ToString();
        }

        /// <summary>
        /// 将Brep写入文件
        /// </summary>
        /// <param name="brep">待序列化的Brep对象</param>
        /// <param name="filePath">目标文件路径</param>
        /// <returns>是否写入成功</returns>
        public static bool WriteToFile(Brep brep, string filePath)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentException.ThrowIfNullOrEmpty(filePath);

            try
            {
                var data = Write(brep);
                File.WriteAllText(filePath, data);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 写入文件头：版本标识和元素计数
        /// </summary>
        private static void WriteHeader(Brep brep, StringWriter writer)
        {
            writer.WriteLine(HeaderTag);
            writer.WriteLine($"COUNTS {brep.Vertices.Count} {brep.Edges.Count} {brep.Faces.Count} " +
                             $"{brep.Loops.Count} {brep.Trims.Count} {brep.Surfaces.Count} " +
                             $"{brep.Curves2d.Count} {brep.Curves3d.Count} {brep.Shells.Count}");
        }

        /// <summary>
        /// 写入顶点节
        /// 格式：vertex_index x y z tolerance edge_count edge1 edge2 ...
        /// </summary>
        private static void WriteVertices(Brep brep, StringWriter writer)
        {
            writer.WriteLine("VERTICES");
            for (int i = 0; i < brep.Vertices.Count; i++)
            {
                var v = brep.Vertices[i];
                var parts = new List<string>
                {
                    v.VertexIndex.ToString(),
                    FormatDouble(v.Location.X),
                    FormatDouble(v.Location.Y),
                    FormatDouble(v.Location.Z),
                    FormatDouble(v.Tolerance),
                    v.EdgeIndices.Count.ToString()
                };
                parts.AddRange(v.EdgeIndices.Select(e => e.ToString()));
                writer.WriteLine(string.Join(' ', parts));
            }
        }

        /// <summary>
        /// 写入3D曲线节
        /// 格式：curve_index type domain_t0 domain_t1 [type_specific_data]
        /// </summary>
        private static void WriteCurves3d(Brep brep, StringWriter writer)
        {
            writer.WriteLine("CURVES3D");
            for (int i = 0; i < brep.Curves3d.Count; i++)
            {
                var curve = brep.Curves3d[i];
                WriteCurveData(i, curve, writer);
            }
        }

        /// <summary>
        /// 写入2D曲线节
        /// 格式与3D曲线相同
        /// </summary>
        private static void WriteCurves2d(Brep brep, StringWriter writer)
        {
            writer.WriteLine("CURVES2D");
            for (int i = 0; i < brep.Curves2d.Count; i++)
            {
                var curve = brep.Curves2d[i];
                WriteCurveData(i, curve, writer);
            }
        }

        /// <summary>
        /// 写入单条曲线数据
        /// 根据曲线类型输出不同的几何参数
        /// </summary>
        private static void WriteCurveData(int index, Curve curve, StringWriter writer)
        {
            if (curve is null)
            {
                writer.WriteLine($"{index} {CurveTypeId.Unknown} {FormatDouble(0)} {FormatDouble(1)}");
                return;
            }

            var parts = new List<string>
            {
                index.ToString(),
                GetCurveTypeId(curve).ToString(),
                FormatDouble(curve.Domain.T0),
                FormatDouble(curve.Domain.T1)
            };

            switch (curve)
            {
                case LineCurve lineCurve:
                    parts.Add(FormatDouble(lineCurve.Line.From.X));
                    parts.Add(FormatDouble(lineCurve.Line.From.Y));
                    parts.Add(FormatDouble(lineCurve.Line.From.Z));
                    parts.Add(FormatDouble(lineCurve.Direction.X));
                    parts.Add(FormatDouble(lineCurve.Direction.Y));
                    parts.Add(FormatDouble(lineCurve.Direction.Z));
                    break;

                case NurbsCurve nurbsCurve:
                    parts.Add(nurbsCurve.Degree.ToString());
                    parts.Add(nurbsCurve.ControlPointCount.ToString());
                    parts.Add(nurbsCurve.KnotCount.ToString());
                    // 节点向量
                    foreach (var knot in nurbsCurve.Knots)
                        parts.Add(FormatDouble(knot));
                    // 控制点（位置 + 权重）
                    foreach (var cp in nurbsCurve.ControlPoints)
                    {
                        parts.Add(FormatDouble(cp.Location.X));
                        parts.Add(FormatDouble(cp.Location.Y));
                        parts.Add(FormatDouble(cp.Location.Z));
                        parts.Add(FormatDouble(cp.Weight));
                    }
                    break;

                case ArcCurve arcCurve:
                    parts.Add(FormatDouble(arcCurve.Center.X));
                    parts.Add(FormatDouble(arcCurve.Center.Y));
                    parts.Add(FormatDouble(arcCurve.Center.Z));
                    parts.Add(FormatDouble(arcCurve.Normal.X));
                    parts.Add(FormatDouble(arcCurve.Normal.Y));
                    parts.Add(FormatDouble(arcCurve.Normal.Z));
                    parts.Add(FormatDouble(arcCurve.Radius));
                    parts.Add(FormatDouble(arcCurve.Arc.StartAngle));
                    parts.Add(FormatDouble(arcCurve.Arc.EndAngle));
                    break;

                default:
                    // Unknown类型：仅保存domain（已在前面输出）
                    break;
            }

            writer.WriteLine(string.Join(' ', parts));
        }

        /// <summary>
        /// 写入曲面节
        /// 格式：surface_index type domain_u_t0 domain_u_t1 domain_v_t0 domain_v_t1 [type_specific_data]
        /// </summary>
        private static void WriteSurfaces(Brep brep, StringWriter writer)
        {
            writer.WriteLine("SURFACES");
            for (int i = 0; i < brep.Surfaces.Count; i++)
            {
                var surface = brep.Surfaces[i];
                WriteSurfaceData(i, surface, writer);
            }
        }

        /// <summary>
        /// 写入单个曲面数据
        /// 根据曲面类型输出不同的几何参数
        /// SphereSurface/CylinderSurface/ConeSurface尚未实现，遇到时按Unknown处理
        /// </summary>
        private static void WriteSurfaceData(int index, Surface surface, StringWriter writer)
        {
            if (surface is null)
            {
                writer.WriteLine($"{index} {SurfaceTypeId.Unknown} {FormatDouble(0)} {FormatDouble(1)} {FormatDouble(0)} {FormatDouble(1)}");
                return;
            }

            int typeId = GetSurfaceTypeId(surface);
            var parts = new List<string>
            {
                index.ToString(),
                typeId.ToString(),
                FormatDouble(surface.DomainU.T0),
                FormatDouble(surface.DomainU.T1),
                FormatDouble(surface.DomainV.T0),
                FormatDouble(surface.DomainV.T1)
            };

            switch (surface)
            {
                case PlaneSurface planeSurface:
                    parts.Add(FormatDouble(planeSurface.Plane.Origin.X));
                    parts.Add(FormatDouble(planeSurface.Plane.Origin.Y));
                    parts.Add(FormatDouble(planeSurface.Plane.Origin.Z));
                    parts.Add(FormatDouble(planeSurface.Plane.ZAxis.X));
                    parts.Add(FormatDouble(planeSurface.Plane.ZAxis.Y));
                    parts.Add(FormatDouble(planeSurface.Plane.ZAxis.Z));
                    parts.Add(FormatDouble(planeSurface.Plane.XAxis.X));
                    parts.Add(FormatDouble(planeSurface.Plane.XAxis.Y));
                    parts.Add(FormatDouble(planeSurface.Plane.XAxis.Z));
                    break;

                case NurbsSurface nurbsSurface:
                    parts.Add(nurbsSurface.DegreeU.ToString());
                    parts.Add(nurbsSurface.DegreeV.ToString());
                    parts.Add(nurbsSurface.ControlPointCountU.ToString());
                    parts.Add(nurbsSurface.ControlPointCountV.ToString());
                    parts.Add(nurbsSurface.KnotsU.Count.ToString());
                    parts.Add(nurbsSurface.KnotsV.Count.ToString());
                    // U方向节点向量
                    foreach (var knot in nurbsSurface.KnotsU)
                        parts.Add(FormatDouble(knot));
                    // V方向节点向量
                    foreach (var knot in nurbsSurface.KnotsV)
                        parts.Add(FormatDouble(knot));
                    // 控制点网格（按行优先顺序：先U后V）
                    for (int u = 0; u < nurbsSurface.ControlPointCountU; u++)
                    {
                        for (int v = 0; v < nurbsSurface.ControlPointCountV; v++)
                        {
                            var cp = nurbsSurface.ControlPoints[u, v];
                            parts.Add(FormatDouble(cp.Location.X));
                            parts.Add(FormatDouble(cp.Location.Y));
                            parts.Add(FormatDouble(cp.Location.Z));
                            parts.Add(FormatDouble(cp.Weight));
                        }
                    }
                    break;

                default:
                    // Unknown类型（含未实现的SphereSurface/CylinderSurface/ConeSurface）：
                    // 仅保存domains（已在前面输出）
                    break;
            }

            writer.WriteLine(string.Join(' ', parts));
        }

        /// <summary>
        /// 写入边节
        /// 格式：edge_index start_vertex end_vertex domain_t0 domain_t1 tolerance curve3d_index
        ///       same_parameter same_range same_domain same_domain_edge_index
        ///       trim_count trim1 trim2 ... face_count face1 face2 ...
        /// </summary>
        private static void WriteEdges(Brep brep, StringWriter writer)
        {
            writer.WriteLine("EDGES");
            for (int i = 0; i < brep.Edges.Count; i++)
            {
                var e = brep.Edges[i];
                var parts = new List<string>
                {
                    e.EdgeIndex.ToString(),
                    e.StartVertex.ToString(),
                    e.EndVertex.ToString(),
                    FormatDouble(e.Domain.T0),
                    FormatDouble(e.Domain.T1),
                    FormatDouble(e.Tolerance),
                    e.Curve3dIndex.ToString(),
                    e.SameParameter ? "1" : "0",
                    e.SameRange ? "1" : "0",
                    e.SameDomain ? "1" : "0",
                    e.SameDomainEdgeIndex.ToString(),
                    e.TrimIndices.Count.ToString()
                };
                parts.AddRange(e.TrimIndices.Select(t => t.ToString()));
                parts.Add(e.FaceIndices.Count.ToString());
                parts.AddRange(e.FaceIndices.Select(f => f.ToString()));
                writer.WriteLine(string.Join(' ', parts));
            }
        }

        /// <summary>
        /// 写入环节
        /// 格式：loop_index face_index loop_type trim_count trim1 trim2 ...
        /// </summary>
        private static void WriteLoops(Brep brep, StringWriter writer)
        {
            writer.WriteLine("LOOPS");
            for (int i = 0; i < brep.Loops.Count; i++)
            {
                var l = brep.Loops[i];
                var parts = new List<string>
                {
                    l.LoopIndex.ToString(),
                    l.FaceIndex.ToString(),
                    ((int)l.LoopType).ToString(),
                    l.TrimIndices.Count.ToString()
                };
                parts.AddRange(l.TrimIndices.Select(t => t.ToString()));
                writer.WriteLine(string.Join(' ', parts));
            }
        }

        /// <summary>
        /// 写入修剪节
        /// 格式：trim_index edge_index loop_index face_index curve2d_index iso_status trim_type is_reversed tolerance
        /// </summary>
        private static void WriteTrims(Brep brep, StringWriter writer)
        {
            writer.WriteLine("TRIMS");
            for (int i = 0; i < brep.Trims.Count; i++)
            {
                var t = brep.Trims[i];
                var parts = new List<string>
                {
                    t.TrimIndex.ToString(),
                    t.EdgeIndex.ToString(),
                    t.LoopIndex.ToString(),
                    t.FaceIndex.ToString(),
                    t.Curve2dIndex.ToString(),
                    ((int)t.IsoStatus).ToString(),
                    ((int)t.TrimType).ToString(),
                    t.IsReversed ? "1" : "0",
                    FormatDouble(t.Tolerance)
                };
                writer.WriteLine(string.Join(' ', parts));
            }
        }

        /// <summary>
        /// 写入面节
        /// 格式：face_index surface_index is_reversed orientation outer_loop_index material_index
        ///       same_domain_face_index loop_count loop1 loop2 ...
        /// </summary>
        private static void WriteFaces(Brep brep, StringWriter writer)
        {
            writer.WriteLine("FACES");
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var f = brep.Faces[i];
                var parts = new List<string>
                {
                    f.FaceIndex.ToString(),
                    f.SurfaceIndex.ToString(),
                    f.IsReversed ? "1" : "0",
                    ((int)f.Orientation).ToString(),
                    f.OuterLoopIndex.ToString(),
                    f.MaterialIndex.ToString(),
                    f.SameDomainFaceIndex.ToString(),
                    f.LoopIndices.Count.ToString()
                };
                parts.AddRange(f.LoopIndices.Select(l => l.ToString()));
                writer.WriteLine(string.Join(' ', parts));
            }
        }

        /// <summary>
        /// 写入壳体节
        /// 格式：shell_index is_closed face_count face1 face2 ...
        /// </summary>
        private static void WriteShells(Brep brep, StringWriter writer)
        {
            writer.WriteLine("SHELLS");
            for (int i = 0; i < brep.Shells.Count; i++)
            {
                var s = brep.Shells[i];
                var parts = new List<string>
                {
                    s.ShellIndex.ToString(),
                    s.IsClosed ? "1" : "0",
                    s.FaceIndices.Count.ToString()
                };
                parts.AddRange(s.FaceIndices.Select(f => f.ToString()));
                writer.WriteLine(string.Join(' ', parts));
            }
        }

        #endregion

        #region Read — 反序列化

        /// <summary>
        /// 从文本字符串反序列化Brep
        /// 按节解析，重建完整的Brep拓扑和几何结构
        /// </summary>
        /// <param name="data">序列化文本</param>
        /// <returns>反序列化结果</returns>
        public static Result<Brep> Read(string data)
        {
            if (string.IsNullOrEmpty(data))
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidInput, "序列化数据为空");

            var lines = data.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidInput, "序列化数据为空");

            int lineIdx = 0;

            // 解析Header
            if (!ParseHeader(lines, ref lineIdx, out int vertexCount, out int edgeCount, out int faceCount,
                    out int loopCount, out int trimCount, out int surfaceCount, out int curve2dCount,
                    out int curve3dCount, out int shellCount, out string? headerError))
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, headerError!);
            }

            var brep = new Brep();

            // 按节顺序解析
            // Vertices
            if (!ParseSection(lines, ref lineIdx, "VERTICES", vertexCount,
                    (tokens, idx) => ParseVertex(tokens, idx, brep), out string? sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Curves3d
            var curves3d = new Curve?[curve3dCount];
            if (!ParseSection(lines, ref lineIdx, "CURVES3D", curve3dCount,
                    (tokens, idx) => ParseCurve(tokens, idx, curves3d), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Curves2d
            var curves2d = new Curve?[curve2dCount];
            if (!ParseSection(lines, ref lineIdx, "CURVES2D", curve2dCount,
                    (tokens, idx) => ParseCurve(tokens, idx, curves2d), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Surfaces
            var surfaces = new Surface?[surfaceCount];
            if (!ParseSection(lines, ref lineIdx, "SURFACES", surfaceCount,
                    (tokens, idx) => ParseSurface(tokens, idx, surfaces), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Edges
            if (!ParseSection(lines, ref lineIdx, "EDGES", edgeCount,
                    (tokens, idx) => ParseEdge(tokens, idx, brep, curves3d), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Loops
            if (!ParseSection(lines, ref lineIdx, "LOOPS", loopCount,
                    (tokens, idx) => ParseLoop(tokens, idx, brep), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Trims
            if (!ParseSection(lines, ref lineIdx, "TRIMS", trimCount,
                    (tokens, idx) => ParseTrim(tokens, idx, brep, curves2d), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Faces
            if (!ParseSection(lines, ref lineIdx, "FACES", faceCount,
                    (tokens, idx) => ParseFace(tokens, idx, brep, surfaces), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // Shells
            if (!ParseSection(lines, ref lineIdx, "SHELLS", shellCount,
                    (tokens, idx) => ParseShell(tokens, idx, brep), out sectionError))
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, sectionError!);

            // 验证结束标记
            if (lineIdx < lines.Length)
            {
                var remaining = lines[lineIdx].Trim();
                if (remaining != EndTag)
                    return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, $"缺少结束标记，期望'{EndTag}'，得到'{remaining}'");
            }

            // 将曲线和曲面填充到Brep内部列表
            PopulateBrepGeometry(brep, curves3d, curves2d, surfaces);

            return Result<Brep>.Success(brep);
        }

        /// <summary>
        /// 将解析后的曲线和曲面填充到Brep的内部列表中
        /// 反序列化时先解析到临时数组，再统一添加到Brep
        /// </summary>
        private static void PopulateBrepGeometry(Brep brep, Curve?[] curves3d, Curve?[] curves2d, Surface?[] surfaces)
        {
            for (int i = 0; i < curves3d.Length; i++)
                brep.Curves3d.Add(curves3d[i]!);

            for (int i = 0; i < curves2d.Length; i++)
                brep.Curves2d.Add(curves2d[i]!);

            for (int i = 0; i < surfaces.Length; i++)
                brep.Surfaces.Add(surfaces[i]!);
        }

        /// <summary>
        /// 从文件反序列化Brep
        /// </summary>
        /// <param name="filePath">源文件路径</param>
        /// <returns>反序列化结果</returns>
        public static Result<Brep> ReadFromFile(string filePath)
        {
            ArgumentException.ThrowIfNullOrEmpty(filePath);

            try
            {
                var data = File.ReadAllText(filePath);
                return Read(data);
            }
            catch (FileNotFoundException)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, $"文件不存在：{filePath}");
            }
            catch (IOException ex)
            {
                return Result<Brep>.Failure(ErrorCodes.Geom.IOReadFailed, $"读取文件失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 解析文件头
        /// </summary>
        private static bool ParseHeader(string[] lines, ref int lineIdx,
            out int vertexCount, out int edgeCount, out int faceCount,
            out int loopCount, out int trimCount, out int surfaceCount,
            out int curve2dCount, out int curve3dCount, out int shellCount,
            out string? error)
        {
            vertexCount = edgeCount = faceCount = loopCount = trimCount = 0;
            surfaceCount = curve2dCount = curve3dCount = shellCount = 0;
            error = null;

            if (lineIdx >= lines.Length || lines[lineIdx].Trim() != HeaderTag)
            {
                error = $"缺少文件头标识，期望'{HeaderTag}'";
                return false;
            }
            lineIdx++;

            if (lineIdx >= lines.Length)
            {
                error = "缺少COUNTS行";
                return false;
            }

            var countParts = lines[lineIdx].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            lineIdx++;

            if (countParts.Length < 1 || countParts[0] != "COUNTS")
            {
                error = "缺少COUNTS关键字";
                return false;
            }

            if (countParts.Length < 10)
            {
                error = $"COUNTS参数不足，期望9个计数值，实际{countParts.Length - 1}个";
                return false;
            }

            if (!TryParseInt(countParts[1], out vertexCount) ||
                !TryParseInt(countParts[2], out edgeCount) ||
                !TryParseInt(countParts[3], out faceCount) ||
                !TryParseInt(countParts[4], out loopCount) ||
                !TryParseInt(countParts[5], out trimCount) ||
                !TryParseInt(countParts[6], out surfaceCount) ||
                !TryParseInt(countParts[7], out curve2dCount) ||
                !TryParseInt(countParts[8], out curve3dCount) ||
                !TryParseInt(countParts[9], out shellCount))
            {
                error = "COUNTS行包含无效的整数值";
                return false;
            }

            return true;
        }

        /// <summary>
        /// 通用节解析器
        /// 逐行解析指定数量的元素，通过回调处理每行数据
        /// </summary>
        private static bool ParseSection(string[] lines, ref int lineIdx,
            string sectionName, int expectedCount,
            Action<string[], int> parseAction, out string? error)
        {
            error = null;

            if (lineIdx >= lines.Length || lines[lineIdx].Trim() != sectionName)
            {
                error = $"缺少节标识'{sectionName}'";
                return false;
            }
            lineIdx++;

            for (int i = 0; i < expectedCount; i++)
            {
                if (lineIdx >= lines.Length)
                {
                    error = $"{sectionName}节数据不足，期望{expectedCount}行，实际{i}行";
                    return false;
                }

                var tokens = lines[lineIdx].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                lineIdx++;

                try
                {
                    parseAction(tokens, i);
                }
                catch (Exception ex)
                {
                    error = $"{sectionName}节第{i}行解析失败：{ex.Message}";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 解析顶点行
        /// 格式：vertex_index x y z tolerance edge_count edge1 edge2 ...
        /// </summary>
        private static void ParseVertex(string[] tokens, int index, Brep brep)
        {
            double x = ParseDouble(tokens[1]);
            double y = ParseDouble(tokens[2]);
            double z = ParseDouble(tokens[3]);
            double tolerance = ParseDouble(tokens[4]);
            int edgeCount = int.Parse(tokens[5]);

            var vertex = new BrepVertex(new Point3d(x, y, z))
            {
                VertexIndex = index,
                Tolerance = tolerance
            };

            for (int i = 0; i < edgeCount; i++)
                vertex.EdgeIndices.Add(int.Parse(tokens[6 + i]));

            brep.Vertices.Add(vertex);
        }

        /// <summary>
        /// 解析曲线行（3D或2D通用）
        /// 格式：curve_index type domain_t0 domain_t1 [type_specific_data]
        /// </summary>
        private static void ParseCurve(string[] tokens, int index, Curve?[] curveArray)
        {
            int type = int.Parse(tokens[1]);
            double t0 = ParseDouble(tokens[2]);
            double t1 = ParseDouble(tokens[3]);
            var domain = new Interval(t0, t1);

            Curve? curve = type switch
            {
                CurveTypeId.Line => ParseLineCurve(tokens, domain),
                CurveTypeId.Nurbs => ParseNurbsCurve(tokens, domain),
                CurveTypeId.Arc => ParseArcCurve(tokens, domain),
                _ => null // Unknown及其他类型：跳过几何数据创建
            };

            curveArray[index] = curve;
        }

        /// <summary>
        /// 解析LineCurve数据
        /// 数据：origin_x origin_y origin_z dir_x dir_y dir_z
        /// </summary>
        private static LineCurve ParseLineCurve(string[] tokens, Interval domain)
        {
            double ox = ParseDouble(tokens[4]);
            double oy = ParseDouble(tokens[5]);
            double oz = ParseDouble(tokens[6]);
            double dx = ParseDouble(tokens[7]);
            double dy = ParseDouble(tokens[8]);
            double dz = ParseDouble(tokens[9]);

            var origin = new Point3d(ox, oy, oz);
            var direction = new Vector3d(dx, dy, dz);
            direction.Unitize();

            // 根据domain计算终点
            var endPoint = origin + direction * domain.Length;

            var lineCurve = new LineCurve(origin, endPoint);
            lineCurve.Domain = domain;
            return lineCurve;
        }

        /// <summary>
        /// 解析NurbsCurve数据
        /// 数据：degree control_point_count knot_count [knots] [control_points_with_weights]
        /// </summary>
        private static NurbsCurve ParseNurbsCurve(string[] tokens, Interval domain)
        {
            int degree = int.Parse(tokens[4]);
            int cpCount = int.Parse(tokens[5]);
            int knotCount = int.Parse(tokens[6]);

            int offset = 7;

            // 读取节点向量
            var knots = new List<double>(knotCount);
            for (int i = 0; i < knotCount; i++)
                knots.Add(ParseDouble(tokens[offset + i]));
            offset += knotCount;

            // 读取控制点（x y z weight）
            var controlPoints = new List<ControlPoint>(cpCount);
            for (int i = 0; i < cpCount; i++)
            {
                double x = ParseDouble(tokens[offset]);
                double y = ParseDouble(tokens[offset + 1]);
                double z = ParseDouble(tokens[offset + 2]);
                double w = ParseDouble(tokens[offset + 3]);
                controlPoints.Add(new ControlPoint(new Point3d(x, y, z), w));
                offset += 4;
            }

            var nurbsCurve = new NurbsCurve(degree, knots, controlPoints);
            nurbsCurve.Domain = domain;
            return nurbsCurve;
        }

        /// <summary>
        /// 解析ArcCurve数据
        /// 数据：center_x center_y center_z normal_x normal_y normal_z radius start_angle end_angle
        /// </summary>
        private static ArcCurve ParseArcCurve(string[] tokens, Interval domain)
        {
            double cx = ParseDouble(tokens[4]);
            double cy = ParseDouble(tokens[5]);
            double cz = ParseDouble(tokens[6]);
            double nx = ParseDouble(tokens[7]);
            double ny = ParseDouble(tokens[8]);
            double nz = ParseDouble(tokens[9]);
            double radius = ParseDouble(tokens[10]);
            double startAngle = ParseDouble(tokens[11]);
            double endAngle = ParseDouble(tokens[12]);

            var center = new Point3d(cx, cy, cz);
            var normal = new Vector3d(nx, ny, nz);
            normal.Unitize();

            // 构建圆弧所在平面
            var plane = new Plane(center, normal);

            // 构建Arc并设置角度域
            var arc = new Arc(plane, radius, new Interval(startAngle, endAngle));
            return new ArcCurve(arc) { Domain = domain };
        }

        /// <summary>
        /// 解析曲面行
        /// 格式：surface_index type domain_u_t0 domain_u_t1 domain_v_t0 domain_v_t1 [type_specific_data]
        /// SphereSurface/CylinderSurface/ConeSurface尚未实现，反序列化时返回null
        /// </summary>
        private static void ParseSurface(string[] tokens, int index, Surface?[] surfaceArray)
        {
            int type = int.Parse(tokens[1]);
            double u0 = ParseDouble(tokens[2]);
            double u1 = ParseDouble(tokens[3]);
            double v0 = ParseDouble(tokens[4]);
            double v1 = ParseDouble(tokens[5]);
            var domainU = new Interval(u0, u1);
            var domainV = new Interval(v0, v1);

            Surface? surface = type switch
            {
                SurfaceTypeId.Plane => ParsePlaneSurface(tokens, domainU, domainV),
                SurfaceTypeId.Nurbs => ParseNurbsSurface(tokens, domainU, domainV),
                // Sphere(2)/Cylinder(3)/Cone(4)尚未实现，返回null几何
                _ => null
            };

            surfaceArray[index] = surface;
        }

        /// <summary>
        /// 解析PlaneSurface数据
        /// 数据：origin_x origin_y origin_z normal_x normal_y normal_z xdir_x xdir_y xdir_z
        /// </summary>
        private static PlaneSurface ParsePlaneSurface(string[] tokens, Interval domainU, Interval domainV)
        {
            double ox = ParseDouble(tokens[6]);
            double oy = ParseDouble(tokens[7]);
            double oz = ParseDouble(tokens[8]);
            double nx = ParseDouble(tokens[9]);
            double ny = ParseDouble(tokens[10]);
            double nz = ParseDouble(tokens[11]);
            double xx = ParseDouble(tokens[12]);
            double xy = ParseDouble(tokens[13]);
            double xz = ParseDouble(tokens[14]);

            var origin = new Point3d(ox, oy, oz);
            var normal = new Vector3d(nx, ny, nz);
            var xDir = new Vector3d(xx, xy, xz);

            // 根据法线和X轴计算Y轴
            normal.Unitize();
            xDir.Unitize();
            var yDir = Vector3d.CrossProduct(normal, xDir);
            yDir.Unitize();

            var plane = new Plane(origin, xDir, yDir, normal);
            return new PlaneSurface(plane, domainU, domainV);
        }

        /// <summary>
        /// 解析NurbsSurface数据
        /// 数据：degree_u degree_v cp_count_u cp_count_v knot_count_u knot_count_v [knots_u] [knots_v] [control_points]
        /// </summary>
        private static NurbsSurface ParseNurbsSurface(string[] tokens, Interval domainU, Interval domainV)
        {
            int degreeU = int.Parse(tokens[6]);
            int degreeV = int.Parse(tokens[7]);
            int cpCountU = int.Parse(tokens[8]);
            int cpCountV = int.Parse(tokens[9]);
            int knotCountU = int.Parse(tokens[10]);
            int knotCountV = int.Parse(tokens[11]);

            int offset = 12;

            // 读取U方向节点向量
            var knotsU = new List<double>(knotCountU);
            for (int i = 0; i < knotCountU; i++)
                knotsU.Add(ParseDouble(tokens[offset + i]));
            offset += knotCountU;

            // 读取V方向节点向量
            var knotsV = new List<double>(knotCountV);
            for (int i = 0; i < knotCountV; i++)
                knotsV.Add(ParseDouble(tokens[offset + i]));
            offset += knotCountV;

            // 读取控制点网格（行优先：先U后V）
            var controlPoints = new ControlPoint[cpCountU, cpCountV];
            for (int u = 0; u < cpCountU; u++)
            {
                for (int v = 0; v < cpCountV; v++)
                {
                    double x = ParseDouble(tokens[offset]);
                    double y = ParseDouble(tokens[offset + 1]);
                    double z = ParseDouble(tokens[offset + 2]);
                    double w = ParseDouble(tokens[offset + 3]);
                    controlPoints[u, v] = new ControlPoint(new Point3d(x, y, z), w);
                    offset += 4;
                }
            }

            var nurbsSurface = new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
            nurbsSurface.DomainU = domainU;
            nurbsSurface.DomainV = domainV;
            return nurbsSurface;
        }

        /// <summary>
        /// 解析边行
        /// 格式：edge_index start_vertex end_vertex domain_t0 domain_t1 tolerance curve3d_index
        ///       same_parameter same_range same_domain same_domain_edge_index
        ///       trim_count [trims...] face_count [faces...]
        /// </summary>
        private static void ParseEdge(string[] tokens, int index, Brep brep, Curve?[] curves3d)
        {
            int startVertex = int.Parse(tokens[2]);
            int endVertex = int.Parse(tokens[3]);
            double t0 = ParseDouble(tokens[4]);
            double t1 = ParseDouble(tokens[5]);
            double tolerance = ParseDouble(tokens[6]);
            int curve3dIndex = int.Parse(tokens[7]);
            bool sameParameter = tokens[8] == "1";
            bool sameRange = tokens[9] == "1";
            bool sameDomain = tokens[10] == "1";
            int sameDomainEdgeIndex = int.Parse(tokens[11]);
            int trimCount = int.Parse(tokens[12]);

            var domain = new Interval(t0, t1);
            Curve? curve = curve3dIndex >= 0 && curve3dIndex < curves3d.Length
                ? curves3d[curve3dIndex]
                : null;

            var edge = new BrepEdge(curve, startVertex, endVertex, domain)
            {
                EdgeIndex = index,
                Curve3dIndex = curve3dIndex,
                Tolerance = tolerance,
                SameParameter = sameParameter,
                SameRange = sameRange,
                SameDomain = sameDomain,
                SameDomainEdgeIndex = sameDomainEdgeIndex
            };

            int offset = 13;
            for (int i = 0; i < trimCount; i++)
                edge.TrimIndices.Add(int.Parse(tokens[offset + i]));
            offset += trimCount;

            int faceCount = int.Parse(tokens[offset]);
            offset++;
            for (int i = 0; i < faceCount; i++)
                edge.FaceIndices.Add(int.Parse(tokens[offset + i]));

            brep.Edges.Add(edge);
        }

        /// <summary>
        /// 解析环行
        /// 格式：loop_index face_index loop_type trim_count [trims...]
        /// </summary>
        private static void ParseLoop(string[] tokens, int index, Brep brep)
        {
            int faceIndex = int.Parse(tokens[1]);
            var loopType = (BrepLoopType)int.Parse(tokens[2]);
            int trimCount = int.Parse(tokens[3]);

            var loop = new BrepLoop(faceIndex)
            {
                LoopIndex = index,
                LoopType = loopType
            };

            for (int i = 0; i < trimCount; i++)
                loop.AddTrimIndex(int.Parse(tokens[4 + i]));

            brep.Loops.Add(loop);
        }

        /// <summary>
        /// 解析修剪行
        /// 格式：trim_index edge_index loop_index face_index curve2d_index iso_status trim_type is_reversed tolerance
        /// </summary>
        private static void ParseTrim(string[] tokens, int index, Brep brep, Curve?[] curves2d)
        {
            int edgeIndex = int.Parse(tokens[1]);
            int loopIndex = int.Parse(tokens[2]);
            int faceIndex = int.Parse(tokens[3]);
            int curve2dIndex = int.Parse(tokens[4]);
            var isoStatus = (IsoStatus)int.Parse(tokens[5]);
            var trimType = (BrepTrimType)int.Parse(tokens[6]);
            bool isReversed = tokens[7] == "1";
            double tolerance = ParseDouble(tokens[8]);

            Curve? trimCurve2d = curve2dIndex >= 0 && curve2dIndex < curves2d.Length
                ? curves2d[curve2dIndex]
                : null;

            var trim = new BrepTrim(edgeIndex, loopIndex, trimCurve2d, isReversed)
            {
                TrimIndex = index,
                FaceIndex = faceIndex,
                Curve2dIndex = curve2dIndex,
                IsoStatus = isoStatus,
                TrimType = trimType,
                Tolerance = tolerance
            };

            brep.Trims.Add(trim);
        }

        /// <summary>
        /// 解析面行
        /// 格式：face_index surface_index is_reversed orientation outer_loop_index material_index
        ///       same_domain_face_index loop_count [loops...]
        /// </summary>
        private static void ParseFace(string[] tokens, int index, Brep brep, Surface?[] surfaces)
        {
            int surfaceIndex = int.Parse(tokens[1]);
            bool isReversed = tokens[2] == "1";
            var orientation = (BrepSolidOrientation)int.Parse(tokens[3]);
            int outerLoopIndex = int.Parse(tokens[4]);
            int materialIndex = int.Parse(tokens[5]);
            int sameDomainFaceIndex = int.Parse(tokens[6]);
            int loopCount = int.Parse(tokens[7]);

            Surface? surface = surfaceIndex >= 0 && surfaceIndex < surfaces.Length
                ? surfaces[surfaceIndex]
                : null;

            var face = new BrepFace(surface)
            {
                FaceIndex = index,
                SurfaceIndex = surfaceIndex,
                IsReversed = isReversed,
                Orientation = orientation,
                OuterLoopIndex = outerLoopIndex,
                MaterialIndex = materialIndex,
                SameDomainFaceIndex = sameDomainFaceIndex
            };

            for (int i = 0; i < loopCount; i++)
                face.AddLoop(int.Parse(tokens[8 + i]));

            brep.Faces.Add(face);
        }

        /// <summary>
        /// 解析壳体行
        /// 格式：shell_index is_closed face_count [faces...]
        /// </summary>
        private static void ParseShell(string[] tokens, int index, Brep brep)
        {
            bool isClosed = tokens[1] == "1";
            int faceCount = int.Parse(tokens[2]);

            var shell = new BrepShellData
            {
                ShellIndex = index,
                IsClosed = isClosed
            };

            for (int i = 0; i < faceCount; i++)
                shell.AddFace(int.Parse(tokens[3 + i]));

            brep.Shells.Add(shell);
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 获取曲线类型标识
        /// </summary>
        private static int GetCurveTypeId(Curve curve)
        {
            return curve switch
            {
                LineCurve => CurveTypeId.Line,
                NurbsCurve => CurveTypeId.Nurbs,
                ArcCurve => CurveTypeId.Arc,
                _ => CurveTypeId.Unknown
            };
        }

        /// <summary>
        /// 获取曲面类型标识
        /// SphereSurface/CylinderSurface/ConeSurface尚未实现，
        /// 若未来添加这些类型，需在此处补充case分支
        /// </summary>
        private static int GetSurfaceTypeId(Surface surface)
        {
            return surface switch
            {
                PlaneSurface => SurfaceTypeId.Plane,
                NurbsSurface => SurfaceTypeId.Nurbs,
                _ => SurfaceTypeId.Unknown
            };
        }

        /// <summary>
        /// 格式化浮点数为InvariantCulture字符串
        /// 使用G17格式保证双精度无损往返
        /// </summary>
        private static string FormatDouble(double value)
        {
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 使用InvariantCulture解析浮点数
        /// </summary>
        private static double ParseDouble(string s)
        {
            return double.Parse(s, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 安全解析整数
        /// </summary>
        private static bool TryParseInt(string s, out int result)
        {
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        #endregion
    }
}
