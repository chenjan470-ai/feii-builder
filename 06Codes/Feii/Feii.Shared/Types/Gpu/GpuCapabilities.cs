namespace Feii.Shared.Types
{
    public class GpuCapabilities
    {
        public GraphicsBackend BackendType { get; set; }
        public string Vendor { get; set; } = string.Empty;
        public string Renderer { get; set; } = string.Empty;
        public int MaxTextureSize { get; set; }
        public int Max3DTextureSize { get; set; }
        public int MaxTextureArrayLayers { get; set; }
        public int MaxVertexAttributes { get; set; }
        public int MaxUniformBufferBindings { get; set; }
        public int MaxShaderStorageBufferBindings { get; set; }
        public bool ComputeShaders { get; set; }
        public bool GeometryShaders { get; set; }
        public bool TessellationShaders { get; set; }
        public bool AnisotropicFiltering { get; set; }
        public float MaxAnisotropy { get; set; }
        public int MaxSamples { get; set; }
        public int VideoMemoryMB { get; set; }
        public string VersionString { get; set; } = string.Empty;
        public string ShadingLanguageVersion { get; set; } = string.Empty;

        public static GpuCapabilities Empty()
        {
            return new GpuCapabilities
            {
                BackendType = default,
                Vendor = string.Empty,
                Renderer = string.Empty,
                VersionString = string.Empty,
                ShadingLanguageVersion = string.Empty
            };
        }
    }
}
