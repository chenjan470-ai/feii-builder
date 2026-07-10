namespace Feii.Shared.Commands
{
    [Flags]
    public enum CommandChangeType
    {
        AlterDoc = 1,
        AlterView = 2,
        AlterSelection = 4,
        ForEdit = 8,
        NoTransaction = 16
    }
}
