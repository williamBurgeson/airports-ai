using System.ComponentModel.DataAnnotations;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// A question in plain English, with the user's location when they have shared it so the model
/// can answer questions such as "airports near me".
/// </summary>
public sealed record AskRequest(
    [Required, MaxLength(AskRequest.MaxQuestionLength)] string Question,
    AskLocation? Location = null)
{
    public const int MaxQuestionLength = 500;
}
