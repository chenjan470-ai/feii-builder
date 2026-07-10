namespace Feii.Shared.Errors
{
    /// <summary>
    /// 统一错误码定义，按模块前缀组织
    /// </summary>
    public static class ErrorCodes
    {
        /// <summary>公共设施错误码</summary>
        public static class Shared
        {
            public const string InitializationFailed = "SHARED_INIT_FAILED";
            public const string ConfigurationError = "SHARED_CONFIG_ERROR";
            public const string InvalidOperation = "SHARED_INVALID_OPERATION";
            public const string NotImplemented = "SHARED_NOT_IMPLEMENTED";
            public const string InternalError = "SHARED_INTERNAL_ERROR";
            public const string AggregateError = "SHARED_AGGREGATE_ERROR";
            public const string Timeout = "SHARED_TIMEOUT";
            public const string RetryExhausted = "SHARED_RETRY_EXHAUSTED";
            public const string SerializationFailed = "SHARED_SERIALIZATION_FAILED";
        }

        /// <summary>几何引擎错误码</summary>
        public static class Geom
        {
            public const string InvalidInput = "GEOM_INVALID_INPUT";
            public const string ComputeFailed = "GEOM_COMPUTE_FAILED";
            public const string InvalidGeometry = "GEOM_INVALID_GEOMETRY";
            public const string DegenerateGeometry = "GEOM_DEGENERATE_GEOMETRY";
            public const string ValidationFailed = "GEOM_VALIDATION_FAILED";
            public const string TransformFailed = "GEOM_TRANSFORM_FAILED";
            public const string IntersectionFailed = "GEOM_INTERSECTION_FAILED";
            public const string IOFormatNotSupported = "GEOM_IO_FORMAT_NOT_SUPPORTED";
            public const string IOReadFailed = "GEOM_IO_READ_FAILED";
            public const string IOWriteFailed = "GEOM_IO_WRITE_FAILED";
            public const string BooleanFailed = "GEOM_BOOLEAN_FAILED";
            public const string OffsetFailed = "GEOM_OFFSET_FAILED";
            public const string FilletFailed = "GEOM_FILLET_FAILED";
            public const string BlendFailed = "GEOM_BLEND_FAILED";
            public const string CapFailed = "GEOM_CAP_FAILED";
            public const string MeshRepairFailed = "GEOM_MESH_REPAIR_FAILED";
            public const string SurfaceAnalysisFailed = "GEOM_SURFACE_ANALYSIS_FAILED";
            public const string MassPropertyFailed = "GEOM_MASS_PROPERTY_FAILED";
            public const string GpuKernelFailed = "GEOM_GPU_KERNEL_FAILED";
            public const string InvalidMesh = "GEOM_INVALID_MESH";
            public const string ClosestPointFailed = "GEOM_CLOSEST_POINT_FAILED";
            public const string ArcLengthFailed = "GEOM_ARC_LENGTH_FAILED";
            public const string CurveFittingFailed = "GEOM_CURVE_FITTING_FAILED";
            public const string NurbsEvaluationFailed = "GEOM_NURBS_EVALUATION_FAILED";
            public const string TopologyInvalid = "GEOM_TOPOLOGY_INVALID";
            public const string TopologyCacheInvalid = "GEOM_TOPOLOGY_CACHE_INVALID";
            public const string SpatialQueryFailed = "GEOM_SPATIAL_QUERY_FAILED";
            public const string DegradedFallback = "GEOM_DEGRADED_FALLBACK";
            public const string ToleranceExceeded = "GEOM_TOLERANCE_EXCEEDED";
            public const string ParameterOutOfRange = "GEOM_PARAMETER_OUT_OF_RANGE";
        }

        /// <summary>工程文档错误码</summary>
        public static class Project
        {
            public const string OpenFailed = "PROJECT_OPEN_FAILED";
            public const string SaveFailed = "PROJECT_SAVE_FAILED";
            public const string NotFound = "PROJECT_NOT_FOUND";
            public const string InvalidFormat = "PROJECT_INVALID_FORMAT";
            public const string CorruptedData = "PROJECT_CORRUPTED_DATA";
            public const string FileNotFound = "PROJECT_FILE_NOT_FOUND";
            public const string DirectoryNotFound = "PROJECT_DIRECTORY_NOT_FOUND";
            public const string GeometryNotFound = "PROJECT_GEOMETRY_NOT_FOUND";
            public const string DeserializeFailed = "PROJECT_DESERIALIZE_FAILED";
            public const string InvalidArgument = "PROJECT_INVALID_ARGUMENT";
            public const string AlreadyExists = "PROJECT_ALREADY_EXISTS";
            public const string OperationFailed = "PROJECT_OPERATION_FAILED";
            public const string ReadFailed = "PROJECT_READ_FAILED";
            public const string CircularDependency = "PROJECT_CIRCULAR_DEPENDENCY";
            public const string HeaderInvalid = "PROJECT_HEADER_INVALID";
            public const string HeaderMagicMismatch = "PROJECT_HEADER_MAGIC_MISMATCH";
            public const string HeaderVersionUnsupported = "PROJECT_HEADER_VERSION_UNSUPPORTED";
            public const string HeaderCorrupted = "PROJECT_HEADER_CORRUPTED";
            public const string CoreDataCorrupted = "PROJECT_CORE_DATA_CORRUPTED";
            public const string CoreDataDecompressFailed = "PROJECT_CORE_DATA_DECOMPRESS_FAILED";
            public const string ManifestNotFound = "PROJECT_MANIFEST_NOT_FOUND";
            public const string ManifestInvalid = "PROJECT_MANIFEST_INVALID";
            public const string ChecksumMismatch = "PROJECT_CHECKSUM_MISMATCH";
            public const string Crc32Mismatch = "PROJECT_CRC32_MISMATCH";
            public const string Sha256Mismatch = "PROJECT_SHA256_MISMATCH";
            public const string BackupFailed = "PROJECT_BACKUP_FAILED";
            public const string BackupNotFound = "PROJECT_BACKUP_NOT_FOUND";
            public const string BackupCorrupted = "PROJECT_BACKUP_CORRUPTED";
            public const string RecoveryFailed = "PROJECT_RECOVERY_FAILED";
            public const string RecoveryDataInvalid = "PROJECT_RECOVERY_DATA_INVALID";
            public const string TempFileInvalid = "PROJECT_TEMP_FILE_INVALID";
            public const string AtomicRenameFailed = "PROJECT_ATOMIC_RENAME_FAILED";
            public const string WriteVerifyFailed = "PROJECT_WRITE_VERIFY_FAILED";
            public const string ProjectNotOpen = "PROJECT_NOT_OPEN";
            public const string ProjectAlreadyOpen = "PROJECT_ALREADY_OPEN";
            public const string CompressionFailed = "PROJECT_COMPRESSION_FAILED";
            public const string GeometryDataError = "PROJECT_GEOMETRY_DATA_ERROR";
            public const string PartDataError = "PROJECT_PART_DATA_ERROR";
            public const string PluginDataError = "PROJECT_PLUGIN_DATA_ERROR";
            public const string MigrationFailed = "PROJECT_MIGRATION_FAILED";
            public const string VersionMismatch = "PROJECT_VERSION_MISMATCH";
            public const string FileReadError = "PROJECT_FILE_READ_ERROR";
            public const string UndoStackEmpty = "PROJECT_UNDO_STACK_EMPTY";
            public const string UndoActionFailed = "PROJECT_UNDO_ACTION_FAILED";
            public const string RedoStackEmpty = "PROJECT_REDO_STACK_EMPTY";
            public const string RedoActionFailed = "PROJECT_REDO_ACTION_FAILED";
        }

        /// <summary>GPU 加速错误码</summary>
        public static class Gpu
        {
            public const string BackendInitFailed = "GPU_BACKEND_INIT_FAILED";
            public const string BackendNotInitialized = "GPU_BACKEND_NOT_INITIALIZED";
            public const string BackendNotSupported = "GPU_BACKEND_NOT_SUPPORTED";
            public const string ContextLost = "GPU_CONTEXT_LOST";
            public const string DeviceLost = "GPU_DEVICE_LOST";
            public const string ContextCreateFailed = "GPU_CONTEXT_CREATE_FAILED";
            public const string ShaderCompileFailed = "GPU_SHADER_COMPILE_FAILED";
            public const string ShaderCreateFailed = "GPU_SHADER_CREATE_FAILED";
            public const string OutOfMemory = "GPU_OUT_OF_MEMORY";
            public const string SyncCreateFailed = "GPU_SYNC_CREATE_FAILED";
            public const string FenceCreateFailed = "GPU_FENCE_CREATE_FAILED";
            public const string SemaphoreCreateFailed = "GPU_SEMAPHORE_CREATE_FAILED";
            public const string ResourceDisposed = "GPU_RESOURCE_DISPOSED";
            public const string ContextNull = "GPU_CONTEXT_NULL";
            public const string MapFailed = "GPU_MAP_FAILED";
            public const string CreateDeviceFailed = "GPU_CREATE_DEVICE_FAILED";
            public const string CreateBufferFailed = "GPU_CREATE_BUFFER_FAILED";
            public const string BufferCreateFailed = "GPU_BUFFER_CREATE_FAILED";
            public const string CreateTextureFailed = "GPU_CREATE_TEXTURE_FAILED";
            public const string TextureCreateFailed = "GPU_TEXTURE_CREATE_FAILED";
            public const string FramebufferCreateFailed = "GPU_FRAMEBUFFER_CREATE_FAILED";
            public const string OperationNotSupported = "GPU_OPERATION_NOT_SUPPORTED";
            public const string NotInitialized = "GPU_NOT_INITIALIZED";
            public const string NotImplemented = "GPU_NOT_IMPLEMENTED";
            public const string Timeout = "GPU_TIMEOUT";
            public const string InitializeFailed = "GPU_INITIALIZE_FAILED";
            public const string DetectionFailed = "GPU_DETECTION_FAILED";
            public const string AllBackendsFailed = "GPU_ALL_BACKENDS_FAILED";
            public const string AsyncError = "GPU_ASYNC_ERROR";
            public const string RetryExhausted = "GPU_RETRY_EXHAUSTED";
            public const string ComputeFailed = "GPU_COMPUTE_FAILED";
            public const string InvalidTexture = "GPU_INVALID_TEXTURE";
            public const string InvalidParameters = "GPU_INVALID_PARAMETERS";
            public const string TextureInvalid = "GPU_TEXTURE_INVALID";
            public const string TextureRegionOutOfRange = "GPU_TEXTURE_REGION_OUT_OF_RANGE";
            public const string TextureUpdateFailed = "GPU_TEXTURE_UPDATE_FAILED";
            public const string TextureResizeFailed = "GPU_TEXTURE_RESIZE_FAILED";
            public const string TextureFormatFailed = "GPU_TEXTURE_FORMAT_FAILED";
            public const string BufferInvalid = "GPU_BUFFER_INVALID";
            public const string BufferUpdateFailed = "GPU_BUFFER_UPDATE_FAILED";
            public const string BufferTooSmall = "GPU_BUFFER_TOO_SMALL";
            public const string BufferReadFailed = "GPU_BUFFER_READ_FAILED";
            public const string FramebufferInvalid = "GPU_FRAMEBUFFER_INVALID";
            public const string FramebufferIncomplete = "GPU_FRAMEBUFFER_INCOMPLETE";
            public const string FramebufferAttachmentFailed = "GPU_FRAMEBUFFER_ATTACHMENT_FAILED";
            public const string ShaderInvalid = "GPU_SHADER_INVALID";
            public const string ShaderSourceEmpty = "GPU_SHADER_SOURCE_EMPTY";
            public const string ShaderNoAttachments = "GPU_SHADER_NO_ATTACHMENTS";
            public const string ShaderLinkFailed = "GPU_SHADER_LINK_FAILED";
            public const string PipelineCreateFailed = "GPU_PIPELINE_CREATE_FAILED";
            public const string DescriptorPoolFailed = "GPU_DESCRIPTOR_POOL_FAILED";
            public const string DescriptorPoolFull = "GPU_DESCRIPTOR_POOL_FULL";
            public const string DescriptorAllocFailed = "GPU_DESCRIPTOR_ALLOC_FAILED";
            public const string DescriptorLayoutFailed = "GPU_DESCRIPTOR_LAYOUT_FAILED";
            public const string CommandBufferAllocFailed = "GPU_COMMAND_BUFFER_ALLOC_FAILED";
            public const string CommandBufferBeginFailed = "GPU_COMMAND_BUFFER_BEGIN_FAILED";
            public const string CommandBufferEndFailed = "GPU_COMMAND_BUFFER_END_FAILED";
            public const string QueueSubmitFailed = "GPU_QUEUE_SUBMIT_FAILED";
            public const string SwapchainCreateFailed = "GPU_SWAPCHAIN_CREATE_FAILED";
            public const string SwapchainInvalid = "GPU_SWAPCHAIN_INVALID";
            public const string SwapchainNotFound = "GPU_SWAPCHAIN_NOT_FOUND";
            public const string SwapchainOutOfDate = "GPU_SWAPCHAIN_OUT_OF_DATE";
            public const string AcquireImageFailed = "GPU_ACQUIRE_IMAGE_FAILED";
            public const string PresentFailed = "GPU_PRESENT_FAILED";
            public const string ResizeBuffersFailed = "GPU_RESIZE_BUFFERS_FAILED";
            public const string GetBufferFailed = "GPU_GET_BUFFER_FAILED";
            public const string CreateSwapChainFailed = "GPU_CREATE_SWAPCHAIN_FAILED";
            public const string CreateFactoryFailed = "GPU_CREATE_FACTORY_FAILED";
            public const string CreateInputLayoutFailed = "GPU_CREATE_INPUT_LAYOUT_FAILED";
            public const string CreateVertexShaderFailed = "GPU_CREATE_VS_FAILED";
            public const string CreatePixelShaderFailed = "GPU_CREATE_PS_FAILED";
            public const string CreateGeometryShaderFailed = "GPU_CREATE_GS_FAILED";
            public const string CreateComputeShaderFailed = "GPU_CREATE_CS_FAILED";
            public const string CreateSamplerFailed = "GPU_CREATE_SAMPLER_FAILED";
            public const string CreateShaderResourceViewFailed = "GPU_CREATE_SRV_FAILED";
            public const string CreateRenderTargetViewFailed = "GPU_CREATE_RTV_FAILED";
            public const string CreateDepthStencilViewFailed = "GPU_CREATE_DSV_FAILED";
            public const string VulkanInitFailed = "GPU_VULKAN_INIT_FAILED";
            public const string VulkanDeviceCreateFailed = "GPU_VULKAN_DEVICE_CREATE_FAILED";
            public const string VulkanExtensionNotFound = "GPU_VULKAN_EXTENSION_NOT_FOUND";
            public const string VulkanCommandPoolFailed = "GPU_VULKAN_COMMAND_POOL_FAILED";
            public const string VulkanNoDevice = "GPU_VULKAN_NO_DEVICE";
            public const string FactoryDisposed = "GPU_FACTORY_DISPOSED";
        }

        /// <summary>支撑服务错误码</summary>
        public static class Support
        {
            public const string FileNotFound = "SUPPORT_FILE_NOT_FOUND";
            public const string FileReadError = "SUPPORT_FILE_READ_ERROR";
            public const string FileWriteError = "SUPPORT_FILE_WRITE_ERROR";
            public const string InvalidFormat = "SUPPORT_INVALID_FORMAT";
            public const string ImportFailed = "SUPPORT_IMPORT_FAILED";
            public const string ExportFailed = "SUPPORT_EXPORT_FAILED";
            public const string ExportCancelled = "SUPPORT_EXPORT_CANCELLED";
            public const string PluginLoadFailed = "SUPPORT_PLUGIN_LOAD_FAILED";
            public const string EventBusPublishFailed = "SUPPORT_EVENTBUS_PUBLISH_FAILED";
            public const string EventBusSubscribeFailed = "SUPPORT_EVENTBUS_SUBSCRIBE_FAILED";
            public const string PluginVersionIncompatible = "SUPPORT_PLUGIN_VERSION_INCOMPATIBLE";
            public const string PluginDependencyUnresolved = "SUPPORT_PLUGIN_DEPENDENCY_UNRESOLVED";
            public const string PluginManifestInvalid = "SUPPORT_PLUGIN_MANIFEST_INVALID";
            public const string UndoTransactionFailed = "SUPPORT_UNDO_TRANSACTION_FAILED";
            public const string SerializationContextMissing = "SUPPORT_SERIALIZATION_CONTEXT_MISSING";
            public const string PerformanceCounterNotFound = "SUPPORT_PERFORMANCE_COUNTER_NOT_FOUND";
            public const string SnapInvalidGridSize = "SUPPORT_SNAP_INVALID_GRID_SIZE";
            public const string SnapInvalidAngleIncrement = "SUPPORT_SNAP_INVALID_ANGLE_INCREMENT";
            public const string SnapInvalidDistanceIncrement = "SUPPORT_SNAP_INVALID_DISTANCE_INCREMENT";
            public const string SnapInvalidTolerance = "SUPPORT_SNAP_INVALID_TOLERANCE";
            public const string SnapObjectNotFound = "SUPPORT_SNAP_OBJECT_NOT_FOUND";
            public const string SnapPreviewFailed = "SUPPORT_SNAP_PREVIEW_FAILED";
            public const string BackupCreateFailed = "SUPPORT_BACKUP_CREATE_FAILED";
            public const string BackupNotFound = "SUPPORT_BACKUP_NOT_FOUND";
            public const string BackupRestoreFailed = "SUPPORT_BACKUP_RESTORE_FAILED";
            public const string BackupCleanupFailed = "SUPPORT_BACKUP_CLEANUP_FAILED";
            public const string FileLockServiceDisposed = "SUPPORT_FILE_LOCK_SERVICE_DISPOSED";
            public const string FileAlreadyLockedByCurrentProcess = "SUPPORT_FILE_ALREADY_LOCKED_BY_CURRENT_PROCESS";
            public const string FileLockedByOtherProcess = "SUPPORT_FILE_LOCKED_BY_OTHER_PROCESS";
            public const string FileLockAcquireFailed = "SUPPORT_FILE_LOCK_ACQUIRE_FAILED";
            public const string FileLockPermissionDenied = "SUPPORT_FILE_LOCK_PERMISSION_DENIED";
            public const string FileLockNotFound = "SUPPORT_FILE_LOCK_NOT_FOUND";
            public const string FileLockReleaseFailed = "SUPPORT_FILE_LOCK_RELEASE_FAILED";
        }

        /// <summary>数据交换错误码</summary>
        public static class Exchange
        {
            public const string ImportFailed = "EXCHANGE_IMPORT_FAILED";
            public const string ExportFailed = "EXCHANGE_EXPORT_FAILED";
            public const string FormatNotSupported = "EXCHANGE_FORMAT_NOT_SUPPORTED";
            public const string FileReadError = "EXCHANGE_FILE_READ_ERROR";
            public const string FileWriteError = "EXCHANGE_FILE_WRITE_ERROR";
            public const string InvalidFormat = "EXCHANGE_INVALID_FORMAT";
            public const string ConversionFailed = "EXCHANGE_CONVERSION_FAILED";
            public const string SchemaNotSupported = "EXCHANGE_SCHEMA_NOT_SUPPORTED";
            public const string EntityMappingFailed = "EXCHANGE_ENTITY_MAPPING_FAILED";
            public const string GeometryConversionFailed = "EXCHANGE_GEOMETRY_CONVERSION_FAILED";
            public const string PropertyMappingFailed = "EXCHANGE_PROPERTY_MAPPING_FAILED";
            public const string ValidationFailed = "EXCHANGE_VALIDATION_FAILED";
            public const string GeometryIntegrityCheckFailed = "EXCHANGE_GEOMETRY_INTEGRITY_CHECK_FAILED";
            public const string TopologyValidationFailed = "EXCHANGE_TOPOLOGY_VALIDATION_FAILED";
            public const string IfcReadFailed = "EXCHANGE_IFC_READ_FAILED";
            public const string IfcWriteFailed = "EXCHANGE_IFC_WRITE_FAILED";
            public const string IfcSchemaUnsupported = "EXCHANGE_IFC_SCHEMA_UNSUPPORTED";
            public const string StepReadFailed = "EXCHANGE_STEP_READ_FAILED";
            public const string StepWriteFailed = "EXCHANGE_STEP_WRITE_FAILED";
            public const string StepSchemaUnsupported = "EXCHANGE_STEP_SCHEMA_UNSUPPORTED";
            public const string IgesReadFailed = "EXCHANGE_IGES_READ_FAILED";
            public const string IgesWriteFailed = "EXCHANGE_IGES_WRITE_FAILED";
            public const string GltfReadFailed = "EXCHANGE_GLTF_READ_FAILED";
            public const string GltfWriteFailed = "EXCHANGE_GLTF_WRITE_FAILED";
            public const string DwgReadFailed = "EXCHANGE_DWG_READ_FAILED";
            public const string DwgWriteFailed = "EXCHANGE_DWG_WRITE_FAILED";
            public const string DxfReadFailed = "EXCHANGE_DXF_READ_FAILED";
            public const string DxfWriteFailed = "EXCHANGE_DXF_WRITE_FAILED";
            public const string FbxReadFailed = "EXCHANGE_FBX_READ_FAILED";
            public const string FbxWriteFailed = "EXCHANGE_FBX_WRITE_FAILED";
            public const string PdfWriteFailed = "EXCHANGE_PDF_WRITE_FAILED";
            public const string PdfReadFailed = "EXCHANGE_PDF_READ_FAILED";
        }

        /// <summary>用户界面错误码</summary>
        public static class UI
        {
            public const string InitializationFailed = "UI_INIT_FAILED";
            public const string NotInitialized = "UI_NOT_INITIALIZED";
            public const string InvalidOperation = "UI_INVALID_OPERATION";
            public const string WindowCreateFailed = "UI_WINDOW_CREATE_FAILED";
            public const string LayoutFailed = "UI_LAYOUT_FAILED";
            public const string RenderFailed = "UI_RENDER_FAILED";
            public const string ThemeNotFound = "UI_THEME_NOT_FOUND";
            public const string ControlNotFound = "UI_CONTROL_NOT_FOUND";
            public const string GlyphPathFailed = "UI_GLYPH_PATH_FAILED";
            public const string GlyphOutlineFailed = "UI_GLYPH_OUTLINE_FAILED";
            public const string FontLoadFailed = "UI_FONT_LOAD_FAILED";
            public const string FontNotFound = "UI_FONT_NOT_FOUND";
            public const string LayoutSaveFailed = "UI_LAYOUT_SAVE_FAILED";
            public const string LayoutLoadFailed = "UI_LAYOUT_LOAD_FAILED";
            public const string LayoutNotFound = "UI_LAYOUT_NOT_FOUND";
            public const string LayoutDeleteFailed = "UI_LAYOUT_DELETE_FAILED";
            public const string PlatformUnavailable = "UI_PLATFORM_UNAVAILABLE";
            public const string ContextCreateFailed = "UI_CONTEXT_CREATE_FAILED";
        }

        /// <summary>渲染引擎错误码</summary>
        public static class Render
        {
            public const string FrameFailed = "RENDER_FRAME_FAILED";
            public const string PipelineError = "RENDER_PIPELINE_ERROR";
            public const string TextureCreateFailed = "RENDER_TEXTURE_CREATE_FAILED";
            public const string BufferCreateFailed = "RENDER_BUFFER_CREATE_FAILED";
            public const string ShaderLinkFailed = "RENDER_SHADER_LINK_FAILED";
            public const string ShaderCompileFailed = "RENDER_SHADER_COMPILE_FAILED";
            public const string ShadowAtlasFull = "RENDER_SHADOW_ATLAS_FULL";
            public const string ShadowSlotAllocFailed = "RENDER_SHADOW_SLOT_ALLOC_FAILED";
            public const string ShadowPipelineNotReady = "RENDER_SHADOW_PIPELINE_NOT_READY";
            public const string TextureLoadFailed = "RENDER_TEXTURE_LOAD_FAILED";
            public const string TextureFileNotFound = "RENDER_TEXTURE_FILE_NOT_FOUND";
            public const string TextureFormatUnsupported = "RENDER_TEXTURE_FORMAT_UNSUPPORTED";
            public const string TextureDataInvalid = "RENDER_TEXTURE_DATA_INVALID";
            public const string TextureAlreadyDisposed = "RENDER_TEXTURE_ALREADY_DISPOSED";
            public const string AccelerationStructureBuildFailed = "RENDER_ACCELERATION_STRUCTURE_BUILD_FAILED";
            public const string AccelerationStructureBlasNotFound = "RENDER_ACCELERATION_STRUCTURE_BLAS_NOT_FOUND";
            public const string AccelerationStructureUpdateFailed = "RENDER_ACCELERATION_STRUCTURE_UPDATE_FAILED";
            public const string RayTracingNotSupported = "RENDER_RAY_TRACING_NOT_SUPPORTED";
            public const string RayTracingPipelineCreateFailed = "RENDER_RAY_TRACING_PIPELINE_CREATE_FAILED";
            public const string RayTracingDispatchFailed = "RENDER_RAY_TRACING_DISPATCH_FAILED";
        }

        /// <summary>应用程序错误码</summary>
        public static class App
        {
            public const string StartupFailed = "APP_STARTUP_FAILED";
            public const string ShutdownFailed = "APP_SHUTDOWN_FAILED";
            public const string ConfigLoadFailed = "APP_CONFIG_LOAD_FAILED";
            public const string PluginLoadFailed = "APP_PLUGIN_LOAD_FAILED";
            public const string LicenseInvalid = "APP_LICENSE_INVALID";
            public const string CreateCommandFailed = "APP_CREATE_COMMAND_FAILED";
            public const string EditCommandFailed = "APP_EDIT_COMMAND_FAILED";
            public const string CommandExecutionFailed = "APP_COMMAND_EXECUTION_FAILED";
            public const string CommandParameterMissing = "APP_COMMAND_PARAM_MISSING";
            public const string CommandParameterInvalid = "APP_COMMAND_PARAM_INVALID";
            public const string FileOperationFailed = "APP_FILE_OPERATION_FAILED";
            public const string FilePathInvalid = "APP_FILE_PATH_INVALID";
            public const string FileFormatNotSupported = "APP_FILE_FORMAT_NOT_SUPPORTED";
            public const string SelectionEmpty = "APP_SELECTION_EMPTY";
            public const string ObjectNotFound = "APP_OBJECT_NOT_FOUND";
            public const string InputCancelled = "APP_INPUT_CANCELLED";
            public const string DocumentNotOpen = "APP_DOCUMENT_NOT_OPEN";
            public const string TransformFailed = "APP_TRANSFORM_FAILED";
            public const string JoinFailed = "APP_JOIN_FAILED";
            public const string ExplodeFailed = "APP_EXPLODE_FAILED";
            public const string ExtendFailed = "APP_EXTEND_FAILED";
            public const string SplitFailed = "APP_SPLIT_FAILED";
            public const string TrimFailed = "APP_TRIM_FAILED";
            public const string OffsetFailed = "APP_OFFSET_FAILED";
            public const string ExtrudeFailed = "APP_EXTRUDE_FAILED";
            public const string UnsupportedOperation = "APP_UNSUPPORTED_OPERATION";
            public const string LoftFailed = "APP_LOFT_FAILED";
            public const string RevolveFailed = "APP_REVOLVE_FAILED";
            public const string SweepFailed = "APP_SWEEP_FAILED";
            public const string ToolNotFound = "APP_TOOL_NOT_FOUND";
            public const string ToolNotRegistered = "APP_TOOL_NOT_REGISTERED";
            public const string ToolAlreadyActive = "APP_TOOL_ALREADY_ACTIVE";
            public const string ToolActivationFailed = "APP_TOOL_ACTIVATION_FAILED";
            public const string ToolDeactivationFailed = "APP_TOOL_DEACTIVATION_FAILED";
            public const string ToolContextNull = "APP_TOOL_CONTEXT_NULL";
            public const string ToolContextInvalid = "APP_TOOL_CONTEXT_INVALID";
            public const string ToolIdEmpty = "APP_TOOL_ID_EMPTY";
            public const string ToolRegistrationDuplicate = "APP_TOOL_REGISTRATION_DUPLICATE";
            public const string ThemeNotFound = "APP_THEME_NOT_FOUND";
            public const string ThemeAlreadyRegistered = "APP_THEME_ALREADY_REGISTERED";
            public const string ThemeApplyFailed = "APP_THEME_APPLY_FAILED";
            public const string ThemeVariantInvalid = "APP_THEME_VARIANT_INVALID";
            public const string WorkspaceNotFound = "APP_WORKSPACE_NOT_FOUND";
            public const string AreaNotFound = "APP_AREA_NOT_FOUND";
            public const string RegionNotFound = "APP_REGION_NOT_FOUND";
            public const string PluginExtensionNotFound = "APP_PLUGIN_EXTENSION_NOT_FOUND";
            public const string PluginExtensionAlreadyRegistered = "APP_PLUGIN_EXTENSION_ALREADY_REGISTERED";
            public const string PluginUiRegistrationFailed = "APP_PLUGIN_UI_REGISTRATION_FAILED";
            public const string GizmoRegistrationDuplicate = "APP_GIZMO_REGISTRATION_DUPLICATE";
            public const string GizmoNotFound = "APP_GIZMO_NOT_FOUND";
            public const string GizmoNotActive = "APP_GIZMO_NOT_ACTIVE";
            public const string GizmoNumericInputInvalid = "APP_GIZMO_NUMERIC_INPUT_INVALID";
            public const string PickingBackendNotAvailable = "APP_PICKING_BACKEND_NOT_AVAILABLE";
            public const string PickingBackendDuplicate = "APP_PICKING_BACKEND_DUPLICATE";
            public const string PickingBackendNotFound = "APP_PICKING_BACKEND_NOT_FOUND";
            public const string PickingBackendInitFailed = "APP_PICKING_BACKEND_INIT_FAILED";
            public const string WorkbenchAlreadyRegistered = "APP_WORKBENCH_ALREADY_REGISTERED";
            public const string InvalidParameter = "APP_INVALID_PARAMETER";
            public const string WorkbenchNotFound = "APP_WORKBENCH_NOT_FOUND";
        }

        /// <summary>AI 模块错误码</summary>
        public static class AI
        {
            public const string ServiceUnavailable = "AI_SERVICE_UNAVAILABLE";
            public const string ModelLoadFailed = "AI_MODEL_LOAD_FAILED";
            public const string ModelUnavailable = "AI_MODEL_UNAVAILABLE";
            public const string InferenceFailed = "AI_INFERENCE_FAILED";
            public const string InvalidInput = "AI_INVALID_INPUT";
            public const string Timeout = "AI_TIMEOUT";
        }

        /// <summary>命令行错误码</summary>
        public static class CLI
        {
            public const string InvalidCommand = "CLI_INVALID_COMMAND";
            public const string ParseError = "CLI_PARSE_ERROR";
            public const string ScriptParseError = "CLI_SCRIPT_PARSE_ERROR";
            public const string ArgumentMissing = "CLI_ARGUMENT_MISSING";
            public const string ExecutionFailed = "CLI_EXECUTION_FAILED";
            public const string HelpRequested = "CLI_HELP_REQUESTED";
        }

        /// <summary>扩展模块错误码</summary>
        public static class Plus
        {
            public const string LicenseRequired = "PLUS_LICENSE_REQUIRED";
            public const string LicenseInvalid = "PLUS_LICENSE_INVALID";
            public const string FeatureNotAvailable = "PLUS_FEATURE_NOT_AVAILABLE";
            public const string ActivationFailed = "PLUS_ACTIVATION_FAILED";
            public const string SubscriptionExpired = "PLUS_SUBSCRIPTION_EXPIRED";
            public const string QuotaExceeded = "PLUS_QUOTA_EXCEEDED";
        }
    }
}
