using DiceEngine.Core.Enums;

namespace DiceEngine.Core.Entities;

public class DiceResult
{
    public Guid Id { get; init; }
    public Guid ExpressionId { get; init; }
    public List<int> IndividualRolls { get; init; }
    public int Total { get; init; }
    public RollModifier Modifier { get; init; }
    public int? EffectiveResult { get; init; }
    public List<int>? AlternateRolls { get; init; }
    public DateTime CreatedAt { get; init; }
    public string Message { get; init; }

    public DiceResult(Guid id, Guid expressionId, List<int> rolls, int total,
        RollModifier modifier, int? effectiveResult, List<int>? alternates, string message)
    {
        Id = id;
        ExpressionId = expressionId;
        IndividualRolls = rolls;
        Total = total;
        Modifier = modifier;
        EffectiveResult = effectiveResult;
        AlternateRolls = alternates;
        CreatedAt = DateTime.UtcNow;
        Message = message;
    }
}
