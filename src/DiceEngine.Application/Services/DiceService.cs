using DiceEngine.Application.Services;
using DiceEngine.Core.Enums;

namespace DiceEngine.Application.Services;

public class DiceService
{
    private readonly DiceParser _parser;
    private readonly DiceRoller _roller;

    public DiceService()
    {
        _parser = new DiceParser();
        _roller = new DiceRoller();
    }

    public DiceEngine.Core.Entities.DiceResult Roll(string expression, RollModifier modifier = RollModifier.Normal)
    {
        var parsed = _parser.Parse(expression);
        return _roller.Roll(parsed, modifier);
    }
}
