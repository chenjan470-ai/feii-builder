namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 稠密向量
    /// 对标 geometry4Sharp DenseVector
    /// </summary>
    public class DenseVector : IEquatable<DenseVector>
    {
        private readonly double[] _data;

        public int Length => _data.Length;

        public double this[int index]
        {
            get => _data[index];
            set => _data[index] = value;
        }

        public DenseVector(int size) { _data = new double[size]; }

        public DenseVector(double[] data) { _data = data; }

        /// <summary>
        /// 点积
        /// </summary>
        /// <param name="other">另一个向量</param>
        /// <returns>点积值</returns>
        public double Dot(DenseVector other)
        {
            if (other.Length != Length)
                throw new ArgumentException("向量长度不匹配");
            double sum = 0;
            for (int i = 0; i < _data.Length; i++)
                sum += _data[i] * other._data[i];
            return sum;
        }

        /// <summary>
        /// 向量范数（L2范数）
        /// </summary>
        public double Norm => Math.Sqrt(Dot(this));

        /// <summary>
        /// 范数平方
        /// </summary>
        public double NormSquared => Dot(this);

        /// <summary>
        /// 归一化向量
        /// </summary>
        /// <returns>单位向量</returns>
        public DenseVector Normalize()
        {
            double norm = Norm;
            if (norm < 1e-15)
                throw new InvalidOperationException("零向量无法归一化");
            var result = new DenseVector(Length);
            for (int i = 0; i < _data.Length; i++)
                result._data[i] = _data[i] / norm;
            return result;
        }

        /// <summary>
        /// 原地归一化
        /// </summary>
        public void NormalizeInPlace()
        {
            double norm = Norm;
            if (norm < 1e-15)
                throw new InvalidOperationException("零向量无法归一化");
            for (int i = 0; i < _data.Length; i++)
                _data[i] /= norm;
        }

        /// <summary>
        /// 叉积（仅适用于3D向量）
        /// </summary>
        /// <param name="other">另一个3D向量</param>
        /// <returns>叉积结果</returns>
        public DenseVector Cross(DenseVector other)
        {
            if (Length != 3 || other.Length != 3)
                throw new ArgumentException("叉积仅适用于3D向量");
            return new DenseVector([
                _data[1] * other._data[2] - _data[2] * other._data[1],
                _data[2] * other._data[0] - _data[0] * other._data[2],
                _data[0] * other._data[1] - _data[1] * other._data[0]
            ]);
        }

        /// <summary>
        /// 线性插值
        /// </summary>
        /// <param name="other">目标向量</param>
        /// <param name="t">插值参数 [0,1]</param>
        /// <returns>插值结果</returns>
        public DenseVector Lerp(DenseVector other, double t)
        {
            if (other.Length != Length)
                throw new ArgumentException("向量长度不匹配");
            var result = new DenseVector(Length);
            for (int i = 0; i < _data.Length; i++)
                result._data[i] = _data[i] * (1 - t) + other._data[i] * t;
            return result;
        }

        /// <summary>
        /// 深拷贝
        /// </summary>
        /// <returns>向量副本</returns>
        public DenseVector Clone()
        {
            var copy = new double[_data.Length];
            Array.Copy(_data, copy, _data.Length);
            return new DenseVector(copy);
        }

        public static DenseVector operator +(DenseVector a, DenseVector b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("向量长度不匹配");
            var result = new DenseVector(a.Length);
            for (int i = 0; i < a._data.Length; i++)
                result._data[i] = a._data[i] + b._data[i];
            return result;
        }

        public static DenseVector operator -(DenseVector a, DenseVector b)
        {
            if (a.Length != b.Length)
                throw new ArgumentException("向量长度不匹配");
            var result = new DenseVector(a.Length);
            for (int i = 0; i < a._data.Length; i++)
                result._data[i] = a._data[i] - b._data[i];
            return result;
        }

        public static DenseVector operator *(DenseVector v, double scalar)
        {
            var result = new DenseVector(v.Length);
            for (int i = 0; i < v._data.Length; i++)
                result._data[i] = v._data[i] * scalar;
            return result;
        }

        public static DenseVector operator *(double scalar, DenseVector v) => v * scalar;

        public static DenseVector operator -(DenseVector v)
        {
            var result = new DenseVector(v.Length);
            for (int i = 0; i < v._data.Length; i++)
                result._data[i] = -v._data[i];
            return result;
        }

        public bool Equals(DenseVector? other)
        {
            if (other is null || Length != other.Length) return false;
            for (int i = 0; i < _data.Length; i++)
                if (Math.Abs(_data[i] - other._data[i]) > 1e-10) return false;
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as DenseVector);
        public override int GetHashCode() => HashCode.Combine(_data);
        public override string ToString() => $"DenseVector({Length})";
    }
}
