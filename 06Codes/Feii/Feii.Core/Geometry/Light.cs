namespace Feii.Core.Geometry
{
    /// <summary>
    /// 灯光
    /// 对标 Rhino.Geometry.Light
    /// </summary>
    public class Light : GeometryBase
    {
        private LightStyle _lightStyle;
        private Point3d _location;
        private Vector3d _direction;
        private System.Drawing.Color _color;
        private double _intensity;
        private double _spotAngleRadians;
        private double _hotSpot;
        private double _shadowIntensity;

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.Light;

        /// <summary>灯光样式</summary>
        public LightStyle LightStyle { get => _lightStyle; set => _lightStyle = value; }

        /// <summary>灯光位置</summary>
        public Point3d Location { get => _location; set => _location = value; }

        /// <summary>灯光方向</summary>
        public Vector3d Direction { get => _direction; set => _direction = value; }

        /// <summary>灯光颜色</summary>
        public System.Drawing.Color Color { get => _color; set => _color = value; }

        /// <summary>灯光强度</summary>
        public double Intensity { get => _intensity; set => _intensity = value; }

        /// <summary>聚光灯角度（弧度）</summary>
        public double SpotAngleRadians { get => _spotAngleRadians; set => _spotAngleRadians = value; }

        /// <summary>聚光灯热点</summary>
        public double HotSpot { get => _hotSpot; set => _hotSpot = value; }

        /// <summary>阴影强度</summary>
        public double ShadowIntensity { get => _shadowIntensity; set => _shadowIntensity = value; }

        /// <summary>是否为方向光</summary>
        public bool IsDirectional => _lightStyle == LightStyle.Directional;

        /// <summary>是否为点光源</summary>
        public bool IsPoint => _lightStyle == LightStyle.Point;

        /// <summary>是否为聚光灯</summary>
        public bool IsSpot => _lightStyle == LightStyle.Spot;

        /// <summary>是否为线性光</summary>
        public bool IsLinear => _lightStyle == LightStyle.Linear;

        /// <summary>是否为矩形光</summary>
        public bool IsRectangular => _lightStyle == LightStyle.Rectangular;

        /// <summary>是否为环境光</summary>
        public bool IsAmbient => _lightStyle == LightStyle.Ambient;

        public Light()
        {
            _lightStyle = LightStyle.Point;
            _location = Point3d.Origin;
            _direction = Vector3d.ZAxis;
            _color = System.Drawing.Color.White;
            _intensity = 1.0;
            _spotAngleRadians = Math.PI / 6.0;
            _hotSpot = 0.5;
            _shadowIntensity = 0.0;
        }

        public override bool Transform(Transform xform)
        {
            _location.Transform(xform);
            _direction.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) => new(_location, _location);

        public override GeometryBase Duplicate() => (Light)MemberwiseClone();
    }
}
