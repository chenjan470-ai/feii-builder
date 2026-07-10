namespace Feii.Shared.Commands
{
    public class InteractivePreviewEventArgs : EventArgs
    {
        public object? PreviewData { get; }

        public InteractivePreviewEventArgs(object? previewData)
        {
            PreviewData = previewData;
        }
    }
}
