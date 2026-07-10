using Feii.Shared.Types;

namespace Feii.Core.Geometry
{
    public interface IMaterial
    {
        Guid Id { get; }
        string Name { get; }
        Color DiffuseColor { get; }
        Color SpecularColor { get; }
        Color EmissiveColor { get; }
        Color AmbientColor { get; }
        double IndexOfRefraction { get; }
        double Shininess { get; }
        double Transparency { get; }
        int MaterialIndex { get; }
    }
}
