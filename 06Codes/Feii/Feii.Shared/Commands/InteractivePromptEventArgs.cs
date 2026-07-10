namespace Feii.Shared.Commands
{
    public class InteractivePromptEventArgs : EventArgs
    {
        public string Prompt { get; }
        public InputMode InputMode { get; }

        public InteractivePromptEventArgs(string prompt, InputMode inputMode = InputMode.None)
        {
            Prompt = prompt;
            InputMode = inputMode;
        }
    }
}
