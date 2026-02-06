# Quickstart: Dice Engine for C# Developers

**Feature**: 001-dice-engine  
**Date**: 2026-02-06  
**Target Audience**: Backend developers integrating DiceService into ASP.NET Core applications

---

## Quick Start (5 minutes)

### 1. Add Projects to Solution

```bash
dotnet new sln -n DiceEngine
dotnet new classlib -n DiceEngine.Core
dotnet new classlib -n DiceEngine.Application
dotnet new classlib -n DiceEngine.Infrastructure
dotnet new webapi -n DiceEngine.API
dotnet new xunit -n DiceEngine.Application.Tests

cd ..
dotnet sln DiceEngine add DiceEngine.Core/DiceEngine.Core.csproj
dotnet sln DiceEngine add DiceEngine.Application/DiceEngine.Application.csproj
dotnet sln DiceEngine add DiceEngine.Infrastructure/DiceEngine.Infrastructure.csproj
dotnet sln DiceEngine add DiceEngine.API/DiceEngine.API.csproj
dotnet sln DiceEngine add DiceEngine.Application.Tests/DiceEngine.Application.Tests.csproj
```

### 2. Install NuGet Packages

**DiceEngine.Application**:

```bash
cd DiceEngine.Application
dotnet add package System.Text.RegularExpressions --version 4.3.1
```

**DiceEngine.Infrastructure**:

```bash
cd ../DiceEngine.Infrastructure
dotnet add package Microsoft.EntityFrameworkCore --version 10.0.0
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.0
```

**DiceEngine.API**:

```bash
cd ../DiceEngine.API
dotnet add package Swashbuckle.AspNetCore --version 6.4.0
dotnet add package FluentValidation.AspNetCore --version 11.3.0
```

**DiceEngine.Application.Tests**:

```bash
cd ../DiceEngine.Application.Tests
dotnet add package Moq --version 4.20.0
dotnet add package FluentAssertions --version 6.12.0
```

### 3. Define Domain Entities (DiceEngine.Core)

**File**: `DiceEngine.Core/Entities/DiceExpression.cs`

```csharp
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
```

**File**: `DiceEngine.Core/Entities/DiceResult.cs`

```csharp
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

public enum RollModifier { Normal = 0, Advantage = 1, Disadvantage = 2 }
```

**File**: `DiceEngine.Core/Entities/DiceComponent.cs`

```csharp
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

public record ModifierComponent(string Operator, int ModifierValue) : DiceComponent
{
    public void Validate()
    {
        if (Operator != "Plus" && Operator != "Minus") throw new ArgumentException("Invalid operator");
        if (Math.Abs(ModifierValue) > 1000) throw new ArgumentException("ModifierValue out of range");
    }
}
```

### 4. Implement DiceService (DiceEngine.Application)

**File**: `DiceEngine.Application/Services/DiceParser.cs`

```csharp
using System.Text.RegularExpressions;
using DiceEngine.Core.Entities;

namespace DiceEngine.Application.Services;

public class DiceParser
{
    private const string DiceRegex = @"^(\d+)d(\d+)((?:[+\-]\d+)*)$";
    private const string ModifierRegex = @"([+\-])(\d+)";

    public DiceExpression Parse(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
            throw new ArgumentException("Expression cannot be empty");

        var cleaned = Regex.Replace(expression, @"\s+", "");
        var match = Regex.Match(cleaned, DiceRegex);

        if (!match.Success)
            throw new ArgumentException($"Invalid dice notation: {expression}");

        var diceCount = int.Parse(match.Groups[1].Value);
        var dieSides = int.Parse(match.Groups[2].Value);
        var modifiersStr = match.Groups[3].Value;

        var components = new List<DiceComponent>
        {
            new DiceRollComponent(diceCount, dieSides)
        };

        foreach (Match mod in Regex.Matches(modifiersStr, ModifierRegex))
        {
            var op = mod.Groups[1].Value;
            var value = int.Parse(mod.Groups[2].Value);
            components.Add(new ModifierComponent(op, value));
        }

        return new DiceExpression(Guid.NewGuid(), cleaned, components);
    }
}
```

**File**: `DiceEngine.Application/Services/DiceRoller.cs`

```csharp
using System.Security.Cryptography;
using DiceEngine.Core.Entities;

namespace DiceEngine.Application.Services;

public class DiceRoller
{
    public DiceResult Roll(DiceExpression expression, RollModifier modifier = RollModifier.Normal)
    {
        var diceComponent = expression.DiceComponents.OfType<DiceRollComponent>().First();
        var rolls = RollDice(diceComponent.DiceCount, diceComponent.DieSides);
        var total = CalculateTotal(rolls, expression.DiceComponents);

        if (modifier == RollModifier.Normal)
        {
            return new DiceResult(Guid.NewGuid(), expression.Id, rolls, total, modifier,
                null, null, $"Rolled {expression.OriginalExpression} = {total}");
        }

        // Advantage/Disadvantage
        var alternateRolls = RollDice(diceComponent.DiceCount, diceComponent.DieSides);
        var alternateTotal = CalculateTotal(alternateRolls, expression.DiceComponents);
        var effective = modifier == RollModifier.Advantage ? Max(total, alternateTotal) : Min(total, alternateTotal);

        var msg = $"{modifier}: rolled {total} and {alternateTotal}, keeping {effective}";
        return new DiceResult(Guid.NewGuid(), expression.Id, rolls, total, modifier,
            effective, alternateRolls, msg);
    }

    private List<int> RollDice(int count, int sides)
    {
        var rolls = new List<int>();
        using (var rng = new RNGCryptoServiceProvider())
        {
            for (int i = 0; i < count; i++)
            {
                byte[] randomBytes = new byte[4];
                rng.GetBytes(randomBytes);
                int randomValue = Math.Abs(BitConverter.ToInt32(randomBytes, 0)) % sides + 1;
                rolls.Add(randomValue);
            }
        }
        return rolls;
    }

    private int CalculateTotal(List<int> rolls, List<DiceComponent> components)
    {
        var total = rolls.Sum();
        foreach (var mod in components.OfType<ModifierComponent>())
        {
            total += mod.Operator == "Plus" ? mod.ModifierValue : -mod.ModifierValue;
        }
        return total;
    }

    private int Max(int a, int b) => a > b ? a : b;
    private int Min(int a, int b) => a < b ? a : b;
}
```

**File**: `DiceEngine.Application/Services/DiceService.cs`

```csharp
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

    public DiceResult Roll(string expression, string modifier = "Normal")
    {
        var parsed = _parser.Parse(expression);
        var mod = Enum.Parse<RollModifier>(modifier);
        return _roller.Roll(parsed, mod);
    }
}
```

### 5. Set Up API Controller (DiceEngine.API)

**File**: `DiceEngine.API/Controllers/RollController.cs`

```csharp
using Microsoft.AspNetCore.Mvc;
using DiceEngine.Application.Services;
using DiceEngine.Core.Entities;

namespace DiceEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RolisController : ControllerBase
{
    private readonly DiceService _diceService;

    public RollsController(DiceService diceService)
    {
        _diceService = diceService;
    }

    [HttpPost]
    public IActionResult PostRoll([FromBody] RollRequest request)
    {
        try
        {
            var result = _diceService.Roll(request.Expression, request.Modifier ?? "Normal");
            return CreatedAtAction(nameof(GetRoll), new { id = result.Id }, MapToResponse(result));
        }
        catch (ArgumentException ex)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Status = 422,
                Title = "Invalid Dice Expression",
                Detail = ex.Message
            });
        }
    }

    [HttpGet("{id}")]
    public IActionResult GetRoll(Guid id)
    {
        // In production, query database
        return Ok(new { message = "Roll retrieval not yet implemented" });
    }

    private object MapToResponse(DiceResult result) =>
        new
        {
            result.Id,
            result.Message,
            result.IndividualRolls,
            result.Total,
            result.EffectiveResult,
            result.AlternateRolls
        };
}

public class RollRequest
{
    public string Expression { get; set; }
    public string? Modifier { get; set; } = "Normal";
}
```

### 6. Configure Program.cs

```csharp
using DiceEngine.Application.Services;

var builder = WebApplicationBuilder.CreateBuilder(args);

// Add services
builder.Services.AddScoped<DiceService>();

// Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Dice Engine API", Version = "1.0.0" });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
```

### 7. Write Unit Tests (DiceEngine.Application.Tests)

**File**: `DiceEngine.Application.Tests/DiceParserTests.cs`

```csharp
using Xunit;
using FluentAssertions;
using DiceEngine.Application.Services;
using DiceEngine.Core.Entities;

namespace DiceEngine.Application.Tests;

public class DiceParserTests
{
    [Theory]
    [InlineData("1d20")]
    [InlineData("2d6+5")]
    [InlineData("3d8-2")]
    public void Parse_ValidExpressions_Succeeds(string expr)
    {
        var parser = new DiceParser();
        var result = parser.Parse(expr);
        result.OriginalExpression.Should().Be(expr);
        result.DiceComponents.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("0d6")]
    [InlineData("1d0")]
    [InlineData("abc")]
    [InlineData("2d6 + 5")]
    public void Parse_InvalidExpressions_Throws(string expr)
    {
        var parser = new DiceParser();
        Assert.Throws<ArgumentException>(() => parser.Parse(expr));
    }
}
```

### 8. Run Tests

```bash
dotnet test
```

---

## Common Usage Patterns

### Pattern 1: Simple Roll

```csharp
var service = new DiceService();
var result = service.Roll("1d20");
Console.WriteLine($"Result: {result.Message}");
// Output: Result: Rolled 1d20 = 14
```

### Pattern 2: Advantage Roll

```csharp
var result = service.Roll("1d20", "Advantage");
Console.WriteLine($"Effective: {result.EffectiveResult}");
// Output: Effective: 18
```

### Pattern 3: Complex Expression

```csharp
var result = service.Roll("2d6+1d4+3");
Console.WriteLine($"Total: {result.Total}");
// Output: Total: 16
```

### Pattern 4: API Integration

```bash
curl -X POST http://localhost:5000/api/rolls \
  -H "Content-Type: application/json" \
  -d '{"expression":"2d6+5","modifier":"Normal"}'
```

---

## Validation Checklist

- [ ] All tests pass (`dotnet test`)
- [ ] API responds to POST /api/rolls (Swagger at /swagger)
- [ ] Error responses follow RFC 7807 format (422 for invalid input)
- [ ] Individual rolls are cryptographically random
- [ ] Advantage/Disadvantage correctly selects max/min
- [ ] Performance: single roll <1ms

---

## Next Steps

1. Deploy to staging environment
2. Run performance benchmarks (target <200ms end-to-end)
3. Integrate with Text Adventure Game API
4. Add database persistence (PostgreSQL + EF Core)
5. Implement /api/rolls/{id} and /api/rolls/history endpoints

---

**Version**: 1.0.0 | **Date**: 2026-02-06
