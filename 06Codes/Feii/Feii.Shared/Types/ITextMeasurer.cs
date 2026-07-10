using Feii.Shared.Types;

namespace Feii.Shared.Types
{

    public interface ITextMeasurer
    {
        Size MeasureText(string text, double fontSize, string fontFamily);
    }
}
