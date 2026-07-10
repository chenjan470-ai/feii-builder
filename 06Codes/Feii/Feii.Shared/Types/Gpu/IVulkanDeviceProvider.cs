namespace Feii.Shared.Types
{
    /// <summary>
    /// Vulkan设备提供者接口
    /// 由Feii.UI.Gpu实现，通过DI注入到Core.Gpu
    /// 避免Core.Gpu直接依赖UI.Gpu（违反分层原则）
    /// 定义在Shared层，使Core.Gpu和UI.Gpu均可引用
    /// </summary>
    public interface IVulkanDeviceProvider
    {
        /// <summary>Vk API实例句柄</summary>
        nint VkApiHandle { get; }

        /// <summary>VkDevice句柄</summary>
        nint DeviceHandle { get; }

        /// <summary>VkPhysicalDevice句柄</summary>
        nint PhysicalDeviceHandle { get; }

        /// <summary>Compute队列句柄</summary>
        nint ComputeQueueHandle { get; }

        /// <summary>Compute队列族索引</summary>
        uint ComputeQueueFamilyIndex { get; }

        /// <summary>队列提交锁（与渲染共享队列时需要同步）</summary>
        object QueueLock { get; }

        /// <summary>Vulkan设备是否可用</summary>
        bool IsAvailable { get; }

        /// <summary>GPU显存大小（字节）</summary>
        long VideoMemoryBytes { get; }

        /// <summary>设备名称</summary>
        string DeviceName { get; }

        /// <summary>厂商名称</summary>
        string VendorName { get; }

        /// <summary>是否支持shaderFloat64（双精度浮点）</summary>
        bool SupportsFloat64 { get; }

        /// <summary>最大Compute工作组数量[X, Y, Z]</summary>
        uint[] MaxComputeWorkGroupCount { get; }

        /// <summary>最大Compute工作组大小[X, Y, Z]</summary>
        uint[] MaxComputeWorkGroupSize { get; }

        /// <summary>最大Compute共享内存大小（字节）</summary>
        uint MaxComputeSharedMemorySize { get; }

        /// <summary>内存对齐要求（字节）</summary>
        uint MinStorageBufferOffsetAlignment { get; }
    }
}
