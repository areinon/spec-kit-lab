using Microsoft.AspNetCore.Mvc;
using DiceEngine.Application.Services;
using DiceEngine.Application.DTOs;

namespace DiceEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RollsController : ControllerBase
{
    private readonly DiceService _diceService;

    public RollsController(DiceService diceService)
    {
        _diceService = diceService;
    }

    [HttpPost]
    public IActionResult PostRoll([FromBody] RollRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Expression))
            return BadRequest(new ProblemDetails { Title = "Invalid request", Detail = "Expression is required" });

        try
        {
            var result = _diceService.Roll(request.Expression, request.Modifier);

            var response = new RollResponse
            {
                Id = result.Id,
                Expression = request.Expression,
                IndividualRolls = result.IndividualRolls,
                Total = result.Total,
                Modifier = result.Modifier.ToString(),
                EffectiveResult = result.EffectiveResult,
                AlternateRolls = result.AlternateRolls,
                CreatedAt = result.CreatedAt,
                Message = result.Message
            };

            return CreatedAtAction(nameof(GetRoll), new { id = response.Id }, response);
        }
        catch (ArgumentException ex)
        {
            return UnprocessableEntity(new ProblemDetails { Title = "Invalid Dice Expression", Detail = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public IActionResult GetRoll(Guid id)
    {
        // Persistence not implemented yet
        return NotFound(new ProblemDetails { Title = "Not Found", Detail = $"Roll {id} not found" });
    }
}
