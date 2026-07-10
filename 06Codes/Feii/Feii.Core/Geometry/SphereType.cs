namespace Feii.Core.Geometry
{
    /// <summary>
    /// 球体创建方式
    /// <para>不同创建方式适用于不同场景：UV球简单但有极点，Icosphere分布均匀，CubeSphere适合纹理映射，BRep为精确NURBS表达。</para>
    /// </summary>
    public enum SphereType
    {
        /// <summary>UV球（经纬度细分，有极点，适合简单场景）</summary>
        UV = 0,

        /// <summary>二十面体球（均匀细分，无极点，适合渲染和模拟）</summary>
        Icosphere = 1,

        /// <summary>立方体球（六面投影，无极点，适合纹理映射）</summary>
        CubeSphere = 2,

        /// <summary>BRep精确球（NURBS曲面，适合CAD精确建模）</summary>
        BRep = 3
    }
}
