# Implementation Plan: Dice Rolling Engine

**Branch**: `001-dice-engine` | **Date**: 2026-02-06 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/001-dice-engine/spec.md`

**Note**: This plan is filled in by the `/speckit.plan` command.

## Summary

The Dice Rolling Engine is a foundational library component that parses and executes dice expressions in standard RPG notation (e.g., `2d6+5`, `3d8-1`) with support for advantage/disadvantage mechanics. The engine uses cryptographically secure randomization to generate results with individual die rolls and totals. Built with C# and ASP.NET Core, it will be integrated into the Text Adventure Game REST API as a core game mechanic service.

**Primary Requirements**:

- Parse standard dice notation (NdM) and complex expressions (2d6+1d4+3)
- Return individual roll results plus total sum
- Support advantage/disadvantage (roll twice, select higher/lower)
- Use cryptographically secure random number generation
- <1ms computation for expressions up to 100 dice

## Technical Context

**Language/Version**: C# 13 with .NET 10, ASP.NET Core 10  
**Primary Dependencies**:

- ASP.NET Core 10 Web API framework
- Entity Framework Core 10 (for persistence and future integrations)
- xUnit 2.6+ (unit testing framework)
- System.Security.Cryptography (for cryptographic RNG)
- Newtonsoft.Json (JSON serialization)

**Storage**: PostgreSQL database (via Entity Framework Core; optional for dice rolling feature itself, required for game state persistence in larger context)  
**Persistence and API exposure**: The core engine is transport-agnostic and can be used as an in-process library. An optional REST API that exposes the engine behavior is specified in `contracts/dice-roll-api.openapi.yaml` and implemented by the API layer in the plan/tasks. Persistence of `DiceResult` is optional and controlled by the deployment/infra choices; if enabled it will use the documented EF Core/PostgreSQL patterns.
**Testing**: xUnit with Moq for mocking, FluentAssertions for assertions  
**Target Platform**: .NET 10 cross-platform runtime (Windows, Linux, macOS)  
**Project Type**: Web API service (single ASP.NET Core project with Clean Architecture layers)  
**Performance Goals**: <1ms per roll computation; sub-200ms total latency including HTTP round-trip  
**Constraints**: <200ms p95 latency per spec; cryptographic randomness must pass NIST randomness tests  
**Scale/Scope**: MVP supports up to 100 dice per expression; 3 user stories (P1: basic rolling, P2: modifiers, P3: advantage/disadvantage)

## Constitution Check

_GATE: Must pass before Phase 0 research. Re-check after Phase 1 design._

### Compliance Verification

**Principle I - RESTful Design**: ✅ PASS

- Dice rolling will expose REST endpoints (e.g., POST `/api/rolls`, GET `/api/rolls/{id}`)
- HTTP methods semantically correct (POST for new roll, GET for result retrieval)
- Proper HTTP status codes (200, 201, 400, 422 for validation errors)
- Stateless: each roll request is independent, no session coupling

**Principle II - Documentation Clarity**: ✅ PASS

- Will generate OpenAPI 3.0.1 specification via Swagger/Swashbuckle
- All endpoints documented with request/response schemas and examples
- Error responses specify codes and descriptions
- Design phase will produce contracts/ directory with OpenAPI schemas

**Principle III - Testability**: ✅ PASS

- Core logic (DiceService) will have unit tests covering:
  - Expression parsing (regex validation)
  - Roll calculations
  - Advantage/disadvantage selection
  - Error cases (invalid input, edge cases)
- Target coverage: ≥95% (SUCCESS_CRITERIA SC-007)
- xUnit chosen as testing framework per user specification

**Principle IV - Simplicity**: ✅ PASS

- Clean Architecture pattern selected: layers (Entities, Use Cases, Controllers, Gateways)
- DiceService kept simple: single responsibility (parsing and rolling)
- Regex-based parsing is direct and understandable
- No over-engineered abstractions; only necessary components
- YAGNI: advantage/disadvantage (P3) deferred to later if needed

**Principle V - Performance Standards**: ✅ PASS

- C# and .NET 10 compiled language: sub-1ms computation achievable
- Cryptographic RNG (System.Security.Cryptography) available natively
- No distributed computing or I/O needed for roll computation
- Performance tests will validate <1ms requirement in Phase 1

### Gate Status: **PASS - All non-negotiable principles satisfied**

## Project Structure

### Documentation (this feature)

```
specs/001-dice-engine/
├── plan.md              ← This file
├── research.md          ← Phase 0 output (TBD)
├── data-model.md        ← Phase 1 output (TBD)
├── quickstart.md        ← Phase 1 output (TBD)
├── contracts/           ← Phase 1 output (TBD)
│   ├── dice-roll-api.openapi.yaml
│   └── dice-expression.schema.json
└── checklists/
    └── requirements.md
```

### Source Code (Clean Architecture)

```
DiceEngine.sln                          # Solution file (root)
├── src/DiceEngine.Core/                # Domain layer (Entities, Business Rules)
│   ├── Entities/
│   │   ├── DiceExpression.cs
│   │   ├── DiceResult.cs
│   │   └── DiceComponent.cs
│   ├── Enums/
│   │   └── RollModifier.cs             # Advantage, Disadvantage, Normal
│   └── Interfaces/
│       ├── IDiceParser.cs
│       └── IDiceRoller.cs
│
├── src/DiceEngine.Application/         # Use cases layer
│   ├── Services/
│   │   ├── DiceService.cs              # Main business logic
│   │   ├── DiceParser.cs               # Regex-based parser
│   │   └── DiceRoller.cs               # Cryptographic RNG roller
│   └── DTOs/
│       ├── RollRequest.cs
│       └── RollResponse.cs
│
├── src/DiceEngine.Infrastructure/      # External concerns (DB, RNG)
│   ├── Persistence/
│   │   ├── DiceEngineDbContext.cs
│   │   └── RollRepository.cs
│   └── RandomProviders/
│       └── CryptoRandomProvider.cs
│
├── src/DiceEngine.API/                 # Presentation layer (REST API)
│   ├── Controllers/
│   │   └── RollController.cs
│   ├── Middleware/
│   │   └── ErrorHandlingMiddleware.cs
│   ├── appsettings.json
│   └── Program.cs
│
└── tests/
    ├── DiceEngine.Core.Tests/          # Domain logic tests
    │   ├── Entities/
    │   └── Services/
    ├── DiceEngine.Application.Tests/   # Use case tests (xUnit + Moq)
    │   ├── DiceParserTests.cs
    │   ├── DiceRollerTests.cs
    │   └── DiceServiceTests.cs
    └── DiceEngine.API.Tests/           # Integration/API tests
        └── RollControllerTests.cs
```

**Structure Decision**: Clean Architecture with separate layers (Core/Domain, Application/Use Cases, Infrastructure, API/Presentation). This enables:

- Easy testing of business logic independently
- Clear separation of concerns
- Scalability for future integrations with Text Adventure Game API
- Alignment with industry best practices for .NET applications

## Phases

### Phase 0: Research & Clarification

**Status**: ✅ COMPLETE  
**Outputs**: [research.md](research.md) - All 6 research tasks resolved

**Research Tasks Completed**:

1. ✅ Cryptographic RNG in C#: System.Security.Cryptography.RandomNumberGenerator confirmed
2. ✅ Regex patterns for dice notation: Pattern designed and documented
3. ✅ Entity Framework Core 10 with PostgreSQL: Async repository strategy defined
4. ✅ xUnit best practices: Testing patterns for async/cryptographic operations specified
5. ✅ ASP.NET Core 10 middleware: ErrorHandlingMiddleware + ProblemDetails (RFC 7807)
6. ✅ OpenAPI/Swagger integration: Swashbuckle auto-generation strategy documented

### Phase 1: Design & Contracts

**Status**: ✅ COMPLETE  
**Outputs**:

- ✅ [data-model.md](data-model.md) - Entity specifications, validation rules, relationships
- ✅ [contracts/dice-roll-api.openapi.yaml](contracts/dice-roll-api.openapi.yaml) - Full OpenAPI 3.0.1 specification
- ✅ [contracts/dice-expression.schema.json](contracts/dice-expression.schema.json) - JSON Schema for DiceExpression
- ✅ [quickstart.md](quickstart.md) - Complete getting started guide with code examples
- ✅ Agent context updated for Copilot (GitHub Copilot instructions)

**Deliverables Summary**:

- 3 core domain entities (DiceExpression, DiceResult, DiceComponent)
- 4 enums (RollModifier, ComponentType, OperatorType)
- 2 service classes (DiceParser with regex, DiceRoller with crypto RNG)
- REST API design: POST /api/rolls, GET /api/rolls/{id}, GET /api/rolls/history
- Error handling: RFC 7807 ProblemDetails for 400, 422, 500 responses
- Test suite template: xUnit + Moq + FluentAssertions

### Phase 2: Implementation

**Status**: READY  
**Blocking**: None - All gates passed, research complete, design approved  
**Outputs**: tasks.md (generated by `/speckit.tasks` command)

**Implementation Approach**:

- Start with project scaffolding and NuGet packages
- Implement DiceParser (regex validation)
- Implement DiceRoller (cryptographic randomization)
- Write unit tests (≥95% coverage target)
- Implement RollController REST endpoints
- Configure Swagger/OpenAPI documentation
- Performance benchmarking and validation

## Complexity Tracking

No constitution violations detected. No complexity exceptions required.

---

**Next Steps**:

1. Run Phase 0 research (resolve unknowns)
2. Run Phase 1 design (generate data-model.md, contracts/, quickstart.md)
3. Proceed to implementation phase with `/speckit.tasks`
