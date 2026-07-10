using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Advanced
{
    public class Squisher
    {
        private double _tolerance = 0.001;

        public bool UseAdvancedAlgorithm { get; set; } = true;

        public Action<string>? Logger { get; set; }

        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(0, value); }

        public Result<Mesh> Squish(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            if (mesh.VertexCount == 0 || mesh.FaceCount == 0)
            {
                Log("Squish: input mesh is empty or invalid");
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "input mesh invalid");
            }

            Log($"Squish: start processing mesh(verts={mesh.VertexCount}, faces={mesh.FaceCount})");
            string algoMode = UseAdvancedAlgorithm ? "LSCM" : "SimpleProjection";
            Log($"Squish: algorithm={algoMode}");

            if (UseAdvancedAlgorithm && mesh.FaceCount >= 3)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var advResult = SquishAdvanced(mesh);
                sw.Stop();

                if (advResult.IsSuccess)
                {
                    Log($"Squish: LSCM done ({sw.ElapsedMilliseconds}ms, output verts={advResult.Value!.VertexCount})");
                    return advResult;
                }

                Log("Squish: LSCM failed, fallback to simple projection");
                return Result<Mesh>.Success(SquishSimple(mesh));
            }

            return Result<Mesh>.Success(SquishSimple(mesh));
        }

        public Result<Mesh> Squish(Mesh mesh, SquishParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(parameters);

            _tolerance = parameters.AbsoluteTolerance;
            UseAdvancedAlgorithm = !parameters.SpringConstant;

            return Squish(mesh);
        }

        private void Log(string message)
        {
            Logger?.Invoke($"[Squisher] {DateTime.Now:HH:mm:ss.fff} {message}");
        }

        private static Mesh SquishSimple(Mesh mesh)
        {
            Mesh result = (Mesh)mesh.Duplicate();

            var bbox = result.GetBoundingBox(true);
            Point3d center = bbox.Center;

            for (int i = 0; i < result.VertexCount; i++)
            {
                Point3d v = result.Vertices[i];
                Vector3d toVertex = v - center;
                double u = Vector3d.DotProduct(toVertex, Vector3d.XAxis);
                double vCoord = Vector3d.DotProduct(toVertex, Vector3d.YAxis);
                result.Vertices[i] = new Point3d(u, vCoord, 0);
            }

            result.ComputeNormals();
            return result;
        }

        public Result<Mesh> SquishAdvanced(Mesh mesh)
        {
            try
            {
                Mesh result = (Mesh)mesh.Duplicate();

                var adjacency = BuildAdjacency(result);
                if (adjacency.Count == 0)
                    return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "cannot build adjacency");

                var boundaryVertices = FindBoundaryVertices(result);
                if (boundaryVertices.Count < 3)
                    return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "insufficient boundary vertices");

                var uvCoords = InitializeLSCM(result, boundaryVertices);

                if (!SolveLSCMSystem(result, adjacency, boundaryVertices, uvCoords))
                    return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, "LSCM solve failed");

                ApplyUVCoordinates(result, uvCoords);
                result.ComputeNormals();

                return result;
            }
            catch (Exception ex)
            {
                return Result<Mesh>.Failure(ErrorCodes.Geom.BooleanFailed, $"flatten error: {ex.Message}");
            }
        }

        private static Dictionary<int, HashSet<int>> BuildAdjacency(Mesh mesh)
        {
            var adj = new Dictionary<int, HashSet<int>>();
            for (int i = 0; i < mesh.VertexCount; i++)
                adj[i] = [];

            for (int fi = 0; fi < mesh.FaceCount; fi++)
            {
                var face = mesh.Faces[fi];
                for (int j = 0; j < face.VertexCount; j++)
                {
                    int v1 = face[j];
                    int v2 = face[(j + 1) % face.VertexCount];
                    if (v1 >= 0 && v1 < mesh.VertexCount && v2 >= 0 && v2 < mesh.VertexCount)
                    {
                        adj[v1].Add(v2);
                        adj[v2].Add(v1);
                    }
                }
            }
            return adj;
        }

        private static List<int> FindBoundaryVertices(Mesh mesh)
        {
            var edgeFaceCount = new Dictionary<(int, int), int>();

            for (int fi = 0; fi < mesh.FaceCount; fi++)
            {
                var face = mesh.Faces[fi];
                for (int j = 0; j < face.VertexCount; j++)
                {
                    int v1 = Math.Min(face[j], face[(j + 1) % face.VertexCount]);
                    int v2 = Math.Max(face[j], face[(j + 1) % face.VertexCount]);
                    var edge = (v1, v2);
                    edgeFaceCount[edge] = edgeFaceCount.GetValueOrDefault(edge, 0) + 1;
                }
            }

            var boundaryVerts = new HashSet<int>();
            foreach (var (edge, count) in edgeFaceCount)
            {
                if (count == 1)
                {
                    boundaryVerts.Add(edge.Item1);
                    boundaryVerts.Add(edge.Item2);
                }
            }

            return [.. boundaryVerts];
        }

        private static Dictionary<int, (double U, double V)> InitializeLSCM(Mesh mesh, List<int> boundaryVerts)
        {
            var uvCoords = new Dictionary<int, (double U, double V)>();

            Point3d center = Point3d.Origin;
            for (int i = 0; i < mesh.VertexCount; i++)
                center += mesh.Vertices[i];
            center /= mesh.VertexCount;

            for (int i = 0; i < mesh.VertexCount; i++)
            {
                if (boundaryVerts.Contains(i))
                {
                    Vector3d dir = mesh.Vertices[i] - center;
                    dir.Unitize();
                    uvCoords[i] = (dir.X, dir.Y);
                }
                else
                {
                    uvCoords[i] = (0.0, 0.0);
                }
            }

            return uvCoords;
        }

        private bool SolveLSCMSystem(Mesh mesh, Dictionary<int, HashSet<int>> adj,
                                      List<int> boundaryVerts, Dictionary<int, (double U, double V)> uvCoords)
        {
            int maxIterations = 100;
            double convergenceThreshold = _tolerance * _tolerance;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                double maxDelta = 0.0;

                foreach (var (vertexIdx, neighbors) in adj)
                {
                    if (boundaryVerts.Contains(vertexIdx)) continue;

                    double sumU = 0.0, sumV = 0.0, sumWeight = 0.0;

                    foreach (int neighborIdx in neighbors)
                    {
                        double weight = ComputeCotangentWeight(mesh, vertexIdx, neighborIdx, adj);

                        if (weight > 0 && uvCoords.TryGetValue(neighborIdx, out (double U, double V) nUV))
                        {
                            sumU += weight * nUV.U;
                            sumV += weight * nUV.V;
                            sumWeight += weight;
                        }
                    }

                    if (sumWeight > 1e-10)
                    {
                        double newU = sumU / sumWeight;
                        double newV = sumV / sumWeight;

                        double delta = (newU - uvCoords[vertexIdx].U) * (newU - uvCoords[vertexIdx].U) +
                                       (newV - uvCoords[vertexIdx].V) * (newV - uvCoords[vertexIdx].V);

                        uvCoords[vertexIdx] = (newU, newV);
                        maxDelta = Math.Max(maxDelta, delta);
                    }
                }

                if (maxDelta < convergenceThreshold)
                    break;
            }

            return true;
        }

        private static double ComputeCotangentWeight(Mesh mesh, int v1, int v2,
                                                      Dictionary<int, HashSet<int>> adj)
        {
            var commonNeighbors = adj[v1].Intersect(adj[v2]).ToList();
            if (commonNeighbors.Count < 1) return 1.0;

            double totalCot = 0.0;
            Point3d p1 = mesh.Vertices[v1];
            Point3d p2 = mesh.Vertices[v2];

            foreach (int neighbor in commonNeighbors)
            {
                Point3d pN = mesh.Vertices[neighbor];

                Vector3d e1 = p1 - pN;
                Vector3d e2 = p2 - pN;

                double dot = Vector3d.DotProduct(e1, e2);
                double cross = Vector3d.CrossProduct(e1, e2).Length;

                if (cross > 1e-10)
                {
                    totalCot += dot / cross;
                }
            }

            return Math.Max(totalCot, 0.1);
        }

        private static void ApplyUVCoordinates(Mesh mesh, Dictionary<int, (double U, double V)> uvCoords)
        {
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                if (uvCoords.TryGetValue(i, out (double U, double V) uv))
                {
                    mesh.Vertices[i] = new Point3d(uv.U, uv.V, 0);
                }
            }
        }
    }
}
