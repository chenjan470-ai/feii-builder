namespace Feii.Shared.Types
{
    /// <summary>
    /// VulkanDeviceProvider延迟代理
    /// 解决DI时序问题：IGeometryAccelerator在DI容器构建时创建，
    /// 但VkGraphicsDevice在FeiiUiShell.InitializeGpuBackend()运行后才存在。
    ///
    /// 工作流程：
    /// 1. DI构建时创建VulkanDeviceProviderProxy，IsAvailable=false
    /// 2. AdaptiveAccelerator初始化时检测到Vulkan不可用，使用CPU降级
    /// 3. FeiiUiShell.InitializeGpuBackend()创建VkGraphicsDevice后调用SetProvider()
    /// 4. 后续VulkanComputeAccelerator.Initialize()可检测到Vulkan可用
    /// </summary>
    public sealed class VulkanDeviceProviderProxy : IVulkanDeviceProvider
    {
        private IVulkanDeviceProvider? _inner;

        /// <summary>设置真实的Vulkan设备提供者</summary>
        public void SetProvider(IVulkanDeviceProvider provider)
        {
            ArgumentNullException.ThrowIfNull(provider);
            _inner = provider;
        }

        /// <summary>清除提供者（GPU设备丢失或释放时调用）</summary>
        public void ClearProvider()
        {
            _inner = null;
        }

        public nint VkApiHandle => _inner?.VkApiHandle ?? nint.Zero;
        public nint DeviceHandle => _inner?.DeviceHandle ?? nint.Zero;
        public nint PhysicalDeviceHandle => _inner?.PhysicalDeviceHandle ?? nint.Zero;
        public nint ComputeQueueHandle => _inner?.ComputeQueueHandle ?? nint.Zero;
        public uint ComputeQueueFamilyIndex => _inner?.ComputeQueueFamilyIndex ?? 0;
        public object QueueLock => _inner?.QueueLock ?? new object();
        public bool IsAvailable => _inner?.IsAvailable ?? false;
        public long VideoMemoryBytes => _inner?.VideoMemoryBytes ?? 0;
        public string DeviceName => _inner?.DeviceName ?? string.Empty;
        public string VendorName => _inner?.VendorName ?? string.Empty;
        public bool SupportsFloat64 => _inner?.SupportsFloat64 ?? false;
        public uint[] MaxComputeWorkGroupCount => _inner?.MaxComputeWorkGroupCount ?? [0, 0, 0];
        public uint[] MaxComputeWorkGroupSize => _inner?.MaxComputeWorkGroupSize ?? [0, 0, 0];
        public uint MaxComputeSharedMemorySize => _inner?.MaxComputeSharedMemorySize ?? 0;
        public uint MinStorageBufferOffsetAlignment => _inner?.MinStorageBufferOffsetAlignment ?? 256;
    }
}
