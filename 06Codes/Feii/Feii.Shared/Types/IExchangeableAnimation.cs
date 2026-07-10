namespace Feii.Shared.Types
{
    public interface IExchangeableAnimation
    {
        string Name { get; }
        double Duration { get; }
        double FrameRate { get; }
        IEnumerable<IExchangeableAnimationCurve> Curves { get; }
    }

    public interface IExchangeableAnimationCurve
    {
        string TargetProperty { get; }
        double[] KeyTimes { get; }
        double[] KeyValues { get; }
    }
}
