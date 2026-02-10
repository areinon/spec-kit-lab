using DiceEngine.Core.Enums;

namespace DiceEngine.Application.DTOs;

public class RollRequest
{
    public string Expression { get; set; } = string.Empty;
    public RollModifier Modifier { get; set; } = RollModifier.Normal;
}
