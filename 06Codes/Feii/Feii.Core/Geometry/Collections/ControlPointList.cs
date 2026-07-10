namespace Feii.Core.Geometry.Collections
{
    public class ControlPointList : List<ControlPoint>
    {
        public ControlPointList() { }
        public ControlPointList(int capacity) : base(capacity) { }

        public bool HasWeights => this.Any(cp => Math.Abs(cp.Weight - 1.0) > 1e-10);

        public void SetLocation(int index, Point3d location)
        {
            if (index >= 0 && index < Count)
                this[index] = new ControlPoint(location, this[index].Weight);
        }

        public void SetWeight(int index, double weight)
        {
            if (index >= 0 && index < Count)
                this[index] = new ControlPoint(this[index].Location, weight);
        }
    }
}
