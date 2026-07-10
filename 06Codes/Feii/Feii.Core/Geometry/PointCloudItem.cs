namespace Feii.Core.Geometry
{
    /// <summary>
    /// 点云项
    /// 对标 Rhino.Geometry.PointCloudItem
    /// </summary>
    public struct PointCloudItem
    {
        private readonly PointCloud _cloud;
        private readonly int _index;

        /// <summary>点位置</summary>
        public Point3d Location
        {
            get => _cloud != null && _index >= 0 && _index < _cloud.Count ? _cloud.GetPoint(_index) : Point3d.Unset;
            set
            {
                if (_cloud != null && _index >= 0 && _index < _cloud.Count)
                    _cloud.SetPoint(_index, value);
            }
        }

        /// <summary>法向量</summary>
        public Vector3d Normal
        {
            get => _cloud != null && _cloud.HasNormals && _index >= 0 && _index < _cloud.Normals.Count ? _cloud.Normals[_index] : Vector3d.Unset;
            set
            {
                if (_cloud != null && _index >= 0 && _index < _cloud.Count)
                    _cloud.SetNormal(_index, value);
            }
        }

        /// <summary>颜色</summary>
        public System.Drawing.Color Color
        {
            get => _cloud != null && _cloud.HasColors && _index >= 0 && _index < _cloud.Colors.Count ? _cloud.Colors[_index] : System.Drawing.Color.White;
            set
            {
                if (_cloud != null && _index >= 0 && _index < _cloud.Count)
                    _cloud.SetColor(_index, value);
            }
        }

        /// <summary>标量值</summary>
        public double Value
        {
            get => _cloud != null && _cloud.HasValues && _index >= 0 && _index < _cloud.Values.Count ? _cloud.Values[_index] : 0.0;
            set
            {
                if (_cloud != null && _index >= 0 && _index < _cloud.Count)
                    _cloud.SetValue(_index, value);
            }
        }

        /// <summary>是否有效</summary>
        public bool IsValid => _cloud != null && _index >= 0 && _index < _cloud.Count;

        internal PointCloudItem(PointCloud cloud, int index)
        {
            _cloud = cloud;
            _index = index;
        }

        public static bool operator ==(PointCloudItem left, PointCloudItem right) =>
            ReferenceEquals(left._cloud, right._cloud) && left._index == right._index;

        public static bool operator !=(PointCloudItem left, PointCloudItem right) =>
            !(left == right);

        public override bool Equals(object? obj) =>
            obj is PointCloudItem item && this == item;

        public override int GetHashCode() =>
            HashCode.Combine(_cloud, _index);

        public override string ToString() =>
            IsValid ? $"PointCloudItem[{_index}] at {Location}" : "PointCloudItem(Invalid)";
    }
}
