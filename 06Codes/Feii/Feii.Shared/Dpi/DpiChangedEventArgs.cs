namespace Feii.Shared.Dpi
{
    /// <summary>
    /// DPI变更事件参数
    /// </summary>
    public class DpiChangedEventArgs : EventArgs
    {
        /// <summary>变更前的DPI值</summary>
        public float OldDpi { get; init; }

        /// <summary>变更后的DPI值</summary>
        public float NewDpi { get; init; }

        /// <summary>变更前的缩放因子</summary>
        public float OldScaleFactor => OldDpi / 96.0f;

        /// <summary>变更后的缩放因子</summary>
        public float NewScaleFactor => NewDpi / 96.0f;

        public DpiChangedEventArgs(float oldDpi, float newDpi)
        {
            OldDpi = oldDpi;
            NewDpi = newDpi;
        }
    }
}
