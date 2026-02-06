namespace DiceEngine.Application.DTOs;

public class RollResponse
{
    public Guid Id { get; set; }
    public string Expression { get; set; } = string.Empty;
    public List<int> IndividualRolls { get; set; } = new();
    public int Total { get; set; }
    public string Modifier { get; set; } = "Normal";
    public int? EffectiveResult { get; set; }
    public List<int>? AlternateRolls { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Message { get; set; } = string.Empty;
}
