namespace Feii.Shared.Types
{
    public interface IExchangeableMesh
    {
        string Name { get; }
        IReadOnlyList<IExchangeableVertex> Vertices { get; }
        IReadOnlyList<IExchangeableFace> Faces { get; }
    }

    public interface IExchangeableVertex
    {
        double X { get; }
        double Y { get; }
        double Z { get; }
    }

    public interface IExchangeableFace
    {
        IReadOnlyList<int> VertexIndices { get; }
    }

    public interface IExchangeableDrawingElement
    {
        DrawingElementType ElementType { get; }
    }

    public interface IExchangeableLine : IExchangeableDrawingElement
    {
        double X1 { get; }
        double Y1 { get; }
        double X2 { get; }
        double Y2 { get; }
        double LineWidth { get; }
    }

    public interface IExchangeableText : IExchangeableDrawingElement
    {
        double X { get; }
        double Y { get; }
        string Text { get; }
        double FontSize { get; }
    }

    public interface IExchangeableRect : IExchangeableDrawingElement
    {
        double X { get; }
        double Y { get; }
        double Width { get; }
        double Height { get; }
        double LineWidth { get; }
    }

    public enum DrawingElementType
    {
        Line,
        Text,
        Rectangle
    }
}
