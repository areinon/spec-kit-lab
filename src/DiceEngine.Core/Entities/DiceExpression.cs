namespace DiceEngine.Core.Entities;

public class DiceExpression
{
    public Guid Id { get; init; }
    public string OriginalExpression { get; init; }
    public List<DiceComponent> DiceComponents { get; init; }
    public DateTime CreatedAt { get; init; }

    public DiceExpression(Guid id, string originalExpression, List<DiceComponent> components)
    {
        Id = id;
        OriginalExpression = originalExpression;
        DiceComponents = components;
        CreatedAt = DateTime.UtcNow;
    }
}
