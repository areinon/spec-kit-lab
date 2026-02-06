using DiceEngine.Core.Enums;

namespace DiceEngine.Core.Entities;

public abstract record DiceComponent;

public record DiceRollComponent(int DiceCount, int DieSides) : DiceComponent
{
    public void Validate()
    {
        if (DiceCount < 1 || DiceCount > 100) throw new ArgumentException("DiceCount must be 1-100");
        if (DieSides < 2 || DieSides > 1000) throw new ArgumentException("DieSides must be 2-1000");
    }
}

public record ModifierComponent(OperatorType Operator, int ModifierValue) : DiceComponent
{
    public void Validate()
    {
        if (Math.Abs(ModifierValue) > 1000) throw new ArgumentException("ModifierValue out of range");
    }
}
