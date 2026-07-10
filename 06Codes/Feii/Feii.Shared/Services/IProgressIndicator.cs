namespace Feii.Shared.Services
{
    /// <summary>
    /// 进度指示器接口，统一命令执行进度反馈机制
    /// <para>参考Rhino ProgressBar和Blender WM_progress_bar实现</para>
    /// </summary>
    public interface IProgressIndicator
    {
        /// <summary>显示进度指示器</summary>
        /// <param name="value">进度值（0.0~1.0）</param>
        /// <param name="text">进度文本</param>
        void ShowProgress(double value, string text);

        /// <summary>更新进度值</summary>
        /// <param name="value">进度值（0.0~1.0）</param>
        void UpdateProgress(double value);

        /// <summary>更新进度文本</summary>
        /// <param name="text">进度文本</param>
        void UpdateProgressText(string text);

        /// <summary>隐藏进度指示器</summary>
        void HideProgress();

        /// <summary>是否正在显示进度</summary>
        bool IsProgressVisible { get; }

        /// <summary>进度值</summary>
        double ProgressValue { get; }

        /// <summary>进度文本</summary>
        string ProgressText { get; }
    }
}