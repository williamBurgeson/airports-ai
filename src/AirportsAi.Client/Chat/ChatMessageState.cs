namespace AirportsAi.Client.Chat;

/// <summary>
/// Where a message is: still being answered, or finished one way or another.
/// </summary>
public enum ChatMessageState
{
    /// <summary>
    /// Being answered: its status says what is happening.
    /// </summary>
    Answering,

    /// <summary>
    /// Complete: a question as asked, or an answer.
    /// </summary>
    Done,

    /// <summary>
    /// No answer came; the text says why.
    /// </summary>
    Failed,

    /// <summary>
    /// The user stopped it before the answer came.
    /// </summary>
    Stopped,
}
