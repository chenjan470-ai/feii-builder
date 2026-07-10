namespace Feii.Core.Geometry.IO
{
    public interface IExchangeBridge
    {
        bool IsFormatSupported(string extension);

        IFormatReader? CreateReader(string extension);
    }
}
