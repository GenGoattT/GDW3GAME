namespace Project.Dialogue
{
    // anything that can display dialogue
    public interface IDialogueView
    {
        void Open();
        void ShowLine(DialogueLine line, float revealTime);
        void Close();
        int VisibleCharacters { get; }
    }
}
