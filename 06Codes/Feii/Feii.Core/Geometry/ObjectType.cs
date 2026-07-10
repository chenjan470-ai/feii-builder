namespace Feii.Core.Geometry
{
    /// <summary>
    /// 几何对象类型枚举
    /// 对标 Rhino.DocObjects.ObjectType
    /// </summary>
    public enum ObjectType
    {
        /// <summary>无类型</summary>
        None = 0,

        /// <summary>点</summary>
        Point = 1,

        /// <summary>点集</summary>
        PointSet = 2,

        /// <summary>曲线</summary>
        Curve = 4,

        /// <summary>曲面</summary>
        Surface = 8,

        /// <summary>Brep（边界表示）</summary>
        Brep = 16,

        /// <summary>网格</summary>
        Mesh = 32,

        /// <summary>细分曲面</summary>
        SubD = 64,

        /// <summary>标注</summary>
        Annotation = 128,

        /// <summary>实例引用</summary>
        InstanceReference = 256,

        /// <summary>灯光</summary>
        Light = 512,

        /// <summary>控制点</summary>
        Grip = 1024,

        /// <summary>变形控制</summary>
        MorphControl = 2048,

        /// <summary>填充</summary>
        Hatch = 4096,

        /// <summary>文本点</summary>
        TextDot = 8192,

        /// <summary>裁剪平面</summary>
        ClippingPlane = 16384,

        /// <summary>详图视图</summary>
        DetailView = 32768,

        /// <summary>粒子系统</summary>
        ParticleSystem = 65536,

        /// <summary>挤出体</summary>
        Extrusion = 131072,

        /// <summary>构造平面</summary>
        ConstructionPlane = 262144,

        /// <summary>代理对象</summary>
        Proxy = 524288
    }
}
