using System.Diagnostics;

namespace Feii.Shared.Types
{
    /// <summary>
    /// 物理像素坐标点，参考 Avalonia PixelPoint 设计
    /// 使用 int 表示设备像素坐标，与逻辑坐标（double）区分
    /// 用于 DPI 感知的 UI 渲染和屏幕坐标操作
    /// </summary>
    [DebuggerDisplay("({X}, {Y})")]
    public readonly struct PixelPoint : IEquatable<PixelPoint>
    {
        /// <summary>X 坐标（设备像素）</summary>
        public int X { get; }
        /// <summary>Y 坐标（设备像素）</summary>
        public int Y { get; }

        public PixelPoint(int x, int y) { X = x; Y = y; }

        /// <summary>原点坐标</summary>
        public static readonly PixelPoint Origin = new(0, 0);

        /// <summary>创建修改 X 坐标的新实例</summary>
        public PixelPoint WithX(int x) => new(x, Y);

        /// <summary>创建修改 Y 坐标的新实例</summary>
        public PixelPoint WithY(int y) => new(X, y);

        /// <summary>
        /// 从逻辑坐标转换为设备像素坐标（使用缩放因子）
        /// </summary>
        /// <param name="point">逻辑坐标点</param>
        /// <param name="scale">缩放因子（1.0 = 96 DPI）</param>
        public static PixelPoint FromPoint(Vector2 point, double scale)
        {
            return new PixelPoint(
                (int)Math.Round(point.X * scale),
                (int)Math.Round(point.Y * scale));
        }

        /// <summary>
        /// 从逻辑坐标转换为设备像素坐标（使用 DPI 值，以 96 为基准）
        /// </summary>
        public static PixelPoint FromPointWithDpi(Vector2 point, double dpi)
        {
            var scale = dpi / 96.0;
            return FromPoint(point, scale);
        }

        /// <summary>
        /// 转换为逻辑坐标（使用缩放因子）
        /// </summary>
        public Vector2 ToPoint(double scale)
        {
            return new Vector2(X / scale, Y / scale);
        }

        /// <summary>
        /// 转换为逻辑坐标（使用 DPI 值）
        /// </summary>
        public Vector2 ToPointWithDpi(double dpi)
        {
            return ToPoint(dpi / 96.0);
        }

        /// <summary>偏移</summary>
        public PixelPoint Offset(int dx, int dy) => new(X + dx, Y + dy);

        public bool Equals(PixelPoint other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is PixelPoint other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X}, {Y})";

        public static bool operator ==(PixelPoint left, PixelPoint right) => left.Equals(right);
        public static bool operator !=(PixelPoint left, PixelPoint right) => !left.Equals(right);
        public static PixelPoint operator +(PixelPoint a, PixelPoint b) => new(a.X + b.X, a.Y + b.Y);
        public static PixelPoint operator -(PixelPoint a, PixelPoint b) => new(a.X - b.X, a.Y - b.Y);
    }

    /// <summary>
    /// 物理像素尺寸，参考 Avalonia PixelSize 设计
    /// 使用 int 表示设备像素尺寸，保证零小数像素
    /// </summary>
    [DebuggerDisplay("{Width}x{Height}")]
    public readonly struct PixelSize : IEquatable<PixelSize>
    {
        /// <summary>宽度（设备像素）</summary>
        public int Width { get; }
        /// <summary>高度（设备像素）</summary>
        public int Height { get; }

        public PixelSize(int width, int height)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(width, nameof(width));
            ArgumentOutOfRangeException.ThrowIfNegative(height, nameof(height));
            Width = width;
            Height = height;
        }

        /// <summary>空尺寸（0x0）</summary>
        public static readonly PixelSize Empty = new(0, 0);

        /// <summary>是否为空</summary>
        public bool IsEmpty => Width == 0 && Height == 0;

        /// <summary>宽高比</summary>
        public double AspectRatio => Height == 0 ? 0.0 : (double)Width / Height;

        /// <summary>创建修改宽度的新实例</summary>
        public PixelSize WithWidth(int width) => new(width, Height);

        /// <summary>创建修改高度的新实例</summary>
        public PixelSize WithHeight(int height) => new(Width, height);

        /// <summary>
        /// 从逻辑尺寸转换为设备像素尺寸（向上取整，确保覆盖）
        /// </summary>
        public static PixelSize FromSize(Size size, double scale)
        {
            return new PixelSize(
                (int)Math.Ceiling(size.Width * scale),
                (int)Math.Ceiling(size.Height * scale));
        }

        /// <summary>
        /// 从逻辑尺寸转换为设备像素尺寸（四舍五入，可逆转换）
        /// </summary>
        public static PixelSize FromSizeRounded(Size size, double scale)
        {
            return new PixelSize(
                (int)Math.Round(size.Width * scale),
                (int)Math.Round(size.Height * scale));
        }

        /// <summary>
        /// 从逻辑尺寸转换（使用 DPI 值）
        /// </summary>
        public static PixelSize FromSizeWithDpi(Size size, double dpi)
        {
            return FromSize(size, dpi / 96.0);
        }

        /// <summary>
        /// 转换为逻辑尺寸
        /// </summary>
        public Size ToSize(double scale)
        {
            return new Size(Width / scale, Height / scale);
        }

        /// <summary>
        /// 转换为逻辑尺寸（使用 DPI 值）
        /// </summary>
        public Size ToSizeWithDpi(double dpi)
        {
            return ToSize(dpi / 96.0);
        }

        public bool Equals(PixelSize other) => Width == other.Width && Height == other.Height;
        public override bool Equals(object? obj) => obj is PixelSize other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Width, Height);
        public override string ToString() => $"{Width}x{Height}";

        public static bool operator ==(PixelSize left, PixelSize right) => left.Equals(right);
        public static bool operator !=(PixelSize left, PixelSize right) => !left.Equals(right);
    }

    /// <summary>
    /// 物理像素矩形，参考 Avalonia PixelRect 设计
    /// 使用 int 表示设备像素矩形，确保像素对齐
    /// </summary>
    [DebuggerDisplay("({X}, {Y}, {Width}, {Height})")]
    public readonly struct PixelRect : IEquatable<PixelRect>
    {
        /// <summary>X 坐标</summary>
        public int X { get; }
        /// <summary>Y 坐标</summary>
        public int Y { get; }
        /// <summary>宽度</summary>
        public int Width { get; }
        /// <summary>高度</summary>
        public int Height { get; }

        /// <summary>左边界</summary>
        public int Left => X;
        /// <summary>上边界</summary>
        public int Top => Y;
        /// <summary>右边界（不含）</summary>
        public int Right => X + Width;
        /// <summary>下边界（不含）</summary>
        public int Bottom => Y + Height;

        /// <summary>中心点</summary>
        public PixelPoint Center => new(X + Width / 2, Y + Height / 2);

        /// <summary>尺寸</summary>
        public PixelSize Size => new(Width, Height);

        /// <summary>位置</summary>
        public PixelPoint Position => new(X, Y);

        public PixelRect(int x, int y, int width, int height)
        {
            X = x; Y = y; Width = width; Height = height;
        }

        public PixelRect(PixelPoint position, PixelSize size)
        {
            X = position.X; Y = position.Y;
            Width = size.Width; Height = size.Height;
        }

        /// <summary>从左上和右下两点构造</summary>
        public static PixelRect FromLTRB(int left, int top, int right, int bottom)
        {
            return new PixelRect(left, top, right - left, bottom - top);
        }

        /// <summary>空矩形</summary>
        public static readonly PixelRect Empty = new(0, 0, 0, 0);

        /// <summary>是否为空</summary>
        public bool IsEmpty => Width <= 0 || Height <= 0;

        /// <summary>
        /// 包含检测（含边界）
        /// </summary>
        public bool Contains(PixelPoint point)
        {
            return point.X >= X && point.X < Right &&
                   point.Y >= Y && point.Y < Bottom;
        }

        /// <summary>
        /// 包含检测（含边界，右下角也包含）
        /// </summary>
        public bool ContainsInclusive(PixelPoint point)
        {
            return point.X >= X && point.X <= Right &&
                   point.Y >= Y && point.Y <= Bottom;
        }

        /// <summary>
        /// 包含另一个矩形
        /// </summary>
        public bool Contains(PixelRect rect)
        {
            return X <= rect.X && Y <= rect.Y &&
                   Right >= rect.Right && Bottom >= rect.Bottom;
        }

        /// <summary>
        /// 相交检测
        /// </summary>
        public bool Intersects(PixelRect rect)
        {
            return X < rect.Right && Right > rect.X &&
                   Y < rect.Bottom && Bottom > rect.Y;
        }

        /// <summary>
        /// 计算相交矩形
        /// </summary>
        public PixelRect Intersect(PixelRect rect)
        {
            int left = Math.Max(X, rect.X);
            int top = Math.Max(Y, rect.Y);
            int right = Math.Min(Right, rect.Right);
            int bottom = Math.Min(Bottom, rect.Bottom);

            if (right <= left || bottom <= top)
                return Empty;

            return FromLTRB(left, top, right, bottom);
        }

        /// <summary>
        /// 合并两个矩形
        /// </summary>
        public PixelRect Union(PixelRect rect)
        {
            if (IsEmpty) return rect;
            if (rect.IsEmpty) return this;

            int left = Math.Min(X, rect.X);
            int top = Math.Min(Y, rect.Y);
            int right = Math.Max(Right, rect.Right);
            int bottom = Math.Max(Bottom, rect.Bottom);

            return FromLTRB(left, top, right, bottom);
        }

        /// <summary>
        /// 将矩形居中到指定尺寸内
        /// </summary>
        public PixelRect CenterRect(PixelSize size)
        {
            var x = X + (Width - size.Width) / 2;
            var y = Y + (Height - size.Height) / 2;
            return new PixelRect(x, y, size.Width, size.Height);
        }

        /// <summary>平移</summary>
        public PixelRect Translate(int dx, int dy) => new(X + dx, Y + dy, Width, Height);

        /// <summary>
        /// 从逻辑矩形转换（向上取整确保右下角不丢失像素）
        /// </summary>
        public static PixelRect FromRectCeiling(Rect rect, double scale)
        {
            var x = (int)Math.Floor(rect.X * scale);
            var y = (int)Math.Floor(rect.Y * scale);
            var right = (int)Math.Ceiling((rect.X + rect.Width) * scale);
            var bottom = (int)Math.Ceiling((rect.Y + rect.Height) * scale);
            return FromLTRB(x, y, right, bottom);
        }

        /// <summary>
        /// 转换为逻辑矩形
        /// </summary>
        public Rect ToRect(double scale)
        {
            return new Rect(X / scale, Y / scale, Width / scale, Height / scale);
        }

        public bool Equals(PixelRect other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
        public override bool Equals(object? obj) => obj is PixelRect other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
        public override string ToString() => $"({X}, {Y}, {Width}, {Height})";

        public static bool operator ==(PixelRect left, PixelRect right) => left.Equals(right);
        public static bool operator !=(PixelRect left, PixelRect right) => !left.Equals(right);
    }
}
