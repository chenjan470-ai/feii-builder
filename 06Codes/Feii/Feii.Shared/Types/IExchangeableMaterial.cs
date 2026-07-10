namespace Feii.Shared.Types
{
    public interface IExchangeableMaterial
    {
        string Name { get; }
        double[] DiffuseColor { get; }
        double[] SpecularColor { get; }
        double Shininess { get; }
        double Opacity { get; }
        double MetallicFactor { get; }
        double RoughnessFactor { get; }
        double[]? EmissiveColor { get; }
        bool DoubleSided { get; }
    }
}
