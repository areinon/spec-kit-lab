---
description: "Task list for implementing the Dice Rolling Engine feature"
---

# Tasks: Dice Rolling Engine

**Input**: Design documents from `/specs/001-dice-engine/`  
**Prerequisites**: plan.md ✅, spec.md ✅, research.md ✅, data-model.md ✅, contracts/ ✅

**Testing**: All tasks include unit tests (test-first TDD approach)

**Organization**: Tasks organized by user story to enable independent implementation, testing, and deployment of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

Single ASP.NET Core project (Clean Architecture):

- `src/DiceEngine.Core/` - Domain layer
- `src/DiceEngine.Application/` - Use cases layer
- `src/DiceEngine.Infrastructure/` - External concerns (DB, RNG)
- `src/DiceEngine.API/` - REST API presentation layer
- `tests/` - All test projects (Core.Tests, Application.Tests, API.Tests)

---

## Phase 1: Setup (Project Scaffolding & NuGet)

**Purpose**: Initialize project structure and install dependencies

- [ ] T001 Create solution file `DiceEngine.sln` at repository root
- [ ] T002 [P] Create `DiceEngine.Core` class library project
- [ ] T002b [P] Create `DiceEngine.Application` class library project
- [ ] T002c [P] Create `DiceEngine.Infrastructure` class library project
- [ ] T002d [P] Create `DiceEngine.API` Web API project with ASP.NET Core 10
- [ ] T003 [P] Create `DiceEngine.Core.Tests` xUnit test project
- [ ] T003b [P] Create `DiceEngine.Application.Tests` xUnit test project
- [ ] T003c [P] Create `DiceEngine.API.Tests` xUnit test project
- [ ] T004 [P] Add NuGet packages to DiceEngine.Application: `System.Text.RegularExpressions`
- [ ] T005 [P] Add NuGet packages to DiceEngine.Infrastructure: `Microsoft.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`
- [ ] T006 [P] Add NuGet packages to DiceEngine.API: `Swashbuckle.AspNetCore`, `FluentValidation.AspNetCore`
- [ ] T007 [P] Add NuGet packages to test projects: `Moq`, `FluentAssertions`, `xunit`, `xunit.runner.visualstudio`
- [ ] T008 Configure project references (Core → Application → Infrastructure → API; tests reference respective layers)
- [ ] T009 Create `.gitignore` and `README.md` at project root

---

## Phase 2: Foundational (Core Domain & Interfaces)

**Purpose**: Implement domain entities and core interfaces that all user stories depend on

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T010 [P] Create `src/DiceEngine.Core/Enums/RollModifier.cs` with values: Normal, Advantage, Disadvantage
- [ ] T010b [P] Create `src/DiceEngine.Core/Enums/ComponentType.cs` with values: DiceRoll, Modifier
- [ ] T010c [P] Create `src/DiceEngine.Core/Enums/OperatorType.cs` with values: Plus, Minus
- [ ] T011 [P] Create `src/DiceEngine.Core/Entities/DiceComponent.cs` as abstract record base with DiceRollComponent and ModifierComponent subtypes
- [ ] T011b [P] Create `src/DiceEngine.Core/Entities/DiceExpression.cs` (immutable, stores parsed expression)
- [ ] T011c [P] Create `src/DiceEngine.Core/Entities/DiceResult.cs` (stores roll outcome)
- [ ] T012 [P] Create `src/DiceEngine.Core/Interfaces/IDiceParser.cs` interface
- [ ] T012b [P] Create `src/DiceEngine.Core/Interfaces/IDiceRoller.cs` interface
- [ ] T012c [P] Create parser whitespace normalization requirement and tests: ensure parser trims/ignores whitespace and accepts inputs like `2d6 + 5` and `2d6+5` (tests in `tests/DiceEngine.Application.Tests/DiceParserWhitespaceTests.cs`)
- [ ] T013 Create unit tests for domain entities in `tests/DiceEngine.Core.Tests/Entities/DiceComponentTests.cs`
- [ ] T013b Create unit tests for DiceExpression validation in `tests/DiceEngine.Core.Tests/Entities/DiceExpressionTests.cs`
- [ ] T014 Create DTOs in `src/DiceEngine.Application/DTOs/RollRequest.cs` and `RollResponse.cs`

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - Basic Dice Rolling (Priority: P1) 🎯 MVP

**Goal**: Implement basic NdM dice rolling with individual results and totals

**Independent Test**: Rolling `1d20` returns one value 1-20; rolling `2d6` 100 times produces uniform distribution

### Contract Tests (Write these FIRST - TDD)

- [ ] T015 [P] [US1] Create contract test `tests/DiceEngine.Application.Tests/DiceParserTests.cs` validating regex for `1d20`, `2d6`, `3d8`
- [ ] T015b [P] [US1] Create contract test validating parser rejects invalid notation (`0d6`, `1d0`, `d20`)
- [ ] T015c [P] [US1] Create contract test validating whitespace handling in expressions (`2d6 + 5`, `2d6+5`)
- [ ] T016 [P] [US1] Create contract test `tests/DiceEngine.Application.Tests/DiceRollerTests.cs` for single die roll bounds
- [ ] T016b [P] [US1] Create contract test validating distribution across 1000+ rolls of `2d6` (bell curve)

### Implementation

- [ ] T017 [P] [US1] Implement `src/DiceEngine.Application/Services/DiceParser.cs` with regex `^(\d+)d(\d+)$`
- [ ] T017b [P] [US1] Add validation: dice count 1-100, die sides 2-1000
- [ ] T018 [P] [US1] Implement `src/DiceEngine.Application/Services/DiceRoller.cs` using `System.Security.Cryptography.RandomNumberGenerator`
- [ ] T018b [P] [US1] Implement single roll method returning List<int> and total
- [ ] T019 [US1] Integrate DiceParser and DiceRoller into `src/DiceEngine.Application/Services/DiceService.cs` (basic roll method)
- [ ] T020 [US1] Create unit tests in `tests/DiceEngine.Application.Tests/Services/DiceRollerTests.cs` for randomness and bounds
- [ ] T020b [US1] Create unit tests in `tests/DiceEngine.Application.Tests/Services/DiceServiceTests.cs` for P1 user story flows
- [ ] T021 [US1] Create basic HTTP endpoint `POST /api/rolls` in `src/DiceEngine.API/Controllers/RollController.cs`
- [ ] T022 [US1] Implement error handling middleware in `src/DiceEngine.API/Middleware/ErrorHandlingMiddleware.cs` with RFC 7807

### Documentation & Validation

- [ ] T023 [US1] Create README section documenting basic usage patterns
- [ ] T024 [US1] Configure Swagger/OpenAPI in `src/DiceEngine.API/Program.cs` for /api/rolls endpoint
- [ ] T025 [US1] Run performance benchmark: verify <1ms latency for `1d20` (10,000 iterations)

**Checkpoint**: User Story 1 fully functional and independently testable - MVP complete

---

## Phase 4: User Story 2 - Modifiers & Complex Expressions (Priority: P2)

**Goal**: Parse and execute complex expressions like `2d6+5`, `1d4+1d6+3`

**Independent Test**: Parse `1d20+5`, `2d6-1`, `1d4+1d6+3` and verify correct totals

### Contract Tests (Write these FIRST - TDD)

- [ ] T026 [P] [US2] Create contract test `tests/DiceEngine.Application.Tests/DiceParserTests.cs` for modifier notation: `1d20+5`, `2d6-1`, `1d4+1d6+3`
- [ ] T026b [P] [US2] Create contract test validating parser handles 10-component expressions (max complexity)
- [ ] T026c [P] [US2] Create contract test validating parser rejects invalid modifiers (`1d6++5`, `2d6x5`)

### Implementation

- [ ] T027 [US2] Extend `src/DiceEngine.Application/Services/DiceParser.cs` regex to support modifiers: `^(\d+)d(\d+)((?:[+\-]\d+)*)$`
- [ ] T027b [US2] Implement iterative parsing for complex expressions using secondary regex `([+\-])(\d+d\d+|\d+)`
- [ ] T028 [US2] Add validation for expression complexity (max 10 components, total dice ≤100)
- [ ] T028b [US2] Implement modifier calculation in `src/DiceEngine.Application/Services/DiceRoller.cs` CalculateTotal method
- [ ] T029 [US2] Create unit tests in `tests/DiceEngine.Application.Tests/Services/DiceParserTests.cs` for complex expressions
- [ ] T030 [US2] Create unit tests in `tests/DiceEngine.Application.Tests/Services/DiceRollerTests.cs` for modifier arithmetic
- [ ] T031 [US2] Update `src/DiceEngine.Application/Services/DiceService.cs` to support complex expressions
- [ ] T032 [US2] Update `src/DiceEngine.API/Controllers/RollController.cs` validation to reject malformed expressions (422 Unprocessable Entity)
- [ ] T033 [US2] Update error response in middleware to include validation details

### Documentation & Validation

- [ ] T034 [US2] Update OpenAPI spec in `src/DiceEngine.API/Program.cs` with complex expression examples
- [ ] T035 [US2] Run performance benchmark: verify <1ms for `10d6+1d4+15` (complex expression)
- [ ] T036 [US2] Update README with complex expression usage examples

**Checkpoint**: User Story 2 complete - complex expressions working with modifiers

---

## Phase 5: User Story 3 - Advantage & Disadvantage (Priority: P3)

**Goal**: Support rolling twice and selecting higher (advantage) or lower (disadvantage)

**Independent Test**: Roll `1d20` with advantage 100 times, verify average > normal roll average

### Contract Tests (Write these FIRST - TDD)

- [ ] T037 [P] [US3] Create contract test `tests/DiceEngine.Application.Tests/DiceRollerTests.cs` for advantage roll selection
- [ ] T037b [P] [US3] Create contract test for disadvantage roll selection
- [ ] T038 [P] [US3] Create contract test validating advantage/disadvantage returns both roll sets
- [ ] T038b [P] [US3] Create statistical test: advantage average > normal average (1000 rolls)

### Implementation

- [ ] T039 [US3] Extend `src/DiceEngine.Application/Services/DiceRoller.cs` Roll method to support RollModifier parameter
- [ ] T039b [US3] Implement advantage logic: roll twice, return max total
- [ ] T039c [US3] Implement disadvantage logic: roll twice, return min total
- [ ] T040 [US3] Add EffectiveResult and AlternateRolls fields to DiceResult entity
- [ ] T041 [US3] Create unit tests in `tests/DiceEngine.Application.Tests/Services/DiceRollerTests.cs` for advantage/disadvantage
- [ ] T042 [US3] Create unit tests for statistical properties (distribution, selection correctness)
- [ ] T043 [US3] Update `src/DiceEngine.Application/Services/DiceService.cs` Roll method to accept modifier parameter
- [ ] T044 [US3] Update `src/DiceEngine.API/Controllers/RollController.cs` RollRequest DTO to accept modifier field
- [ ] T045 [US3] Update RollResponse DTO to include effectiveResult and alternateRolls fields
- [ ] T046 [US3] Implement response message generation for advantage/disadvantage (e.g., "Advantage: rolled 8 and 11, keeping 11")

### Documentation & Validation

- [ ] T047 [US3] Update OpenAPI spec with Advantage/Disadvantage examples
- [ ] T048 [US3] Update README with advantage/disadvantage usage patterns
- [ ] T049 [US3] Run performance benchmark: verify <1ms for `2d6` with advantage (10,000 iterations)

**Checkpoint**: User Story 3 complete - all three user stories implemented

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: API endpoints, persistence, documentation, performance validation

### Database & Persistence

- [ ] T050 [P] Create `src/DiceEngine.Infrastructure/Persistence/DiceEngineDbContext.cs` with DbSet for DiceExpression, DiceResult
- [ ] T050b [P] Configure Entity Framework mappings for JSON serialization of IndividualRolls, AlternateRolls
- [ ] T051 Create `src/DiceEngine.Infrastructure/Persistence/RollRepository.cs` async repository implementation
- [ ] T052 Create EF Core migration: `dotnet ef migrations add InitialCreate`
- [ ] T053 Create migration script for deployment documentation

### Additional API Endpoints

- [ ] T054 [P] Implement `GET /api/rolls/{id}` endpoint in RollController
- [ ] T054b [P] Implement `GET /api/rolls/history` endpoint with pagination (limit, offset)
- [ ] T055 Add integration tests in `tests/DiceEngine.API.Tests/RollControllerTests.cs` for all endpoints
- [ ] T056 Add repository tests in `tests/DiceEngine.Infrastructure.Tests/RollRepositoryTests.cs`

### Testing & Coverage

- [ ] T057 Run full test suite: `dotnet test` (all projects)
- [ ] T058 Generate code coverage report: `dotnet test /p:CollectCoverage=true`
- [ ] T059 Verify minimum 95% coverage for DiceService, DiceParser, DiceRoller classes
- [ ] T060 Create performance benchmark test suite in `tests/` for latency validation

### Documentation

- [ ] T061 [P] Generate OpenAPI spec: `dotnet build` (Swagger generates during build)
- [ ] T061b [P] Export spec to `specs/001-dice-engine/contracts/dice-roll-api-generated.openapi.yaml`
- [ ] T062 Create inline XML documentation for all public classes/methods
- [ ] T063 Write deployment guide: configuration, database setup, running locally
- [ ] T064 Update `quickstart.md` with all implemented features and test results

### Configuration & Hardening

- [ ] T065 Create `src/DiceEngine.API/appsettings.json` with PostgreSQL connection string template
- [ ] T066 Create `src/DiceEngine.API/appsettings.Development.json` for local testing
- [ ] T067 Add input validation attributes to RollRequest (regex, range checks)
- [ ] T068 Configure CORS policy in Program.cs
- [ ] T069 Add request/response logging middleware
- [ ] T070 Create security headers middleware (X-Content-Type-Options, X-Frame-Options, etc.)

### Build & Deployment

- [ ] T071 [P] Create `Dockerfile` for containerized deployment
- [ ] T071b [P] Create `docker-compose.yml` with DiceEngine.API and PostgreSQL services
- [ ] T072 Create `.github/workflows/build.yml` CI/CD pipeline (build, test, coverage)
- [ ] T073 Test local deployment: `docker-compose up`
- [ ] T074 Document deployment procedures in README

### Final Validation

- [ ] T075 Performance test: Execute 10,000 rolls of `1d20`, verify all <1ms
- [ ] T076 Performance test: Execute 1,000 rolls of `10d6+1d8+5`, verify all <1ms
- [ ] T077 Acceptance test: Execute full user story flows end-to-end via HTTP
- [ ] T078 Security audit: Validate input sanitization, error response safety
- [ ] T079 Load test: Simulate 100 concurrent roll requests, verify <200ms p95 latency
- [ ] T080 Documentation audit: Verify all code examples are correct and runnable

---

## Summary by User Story

### US1: Basic Dice Rolling (P1 - MVP)

- Tasks: T015-T025
- Tests: Contract + unit tests
- Deliverables: DiceParser (regex), DiceRoller (crypto RNG), basic endpoint, <1ms performance

### US2: Modifiers & Complex Expressions (P2 - High-Value)

- Tasks: T026-T036
- Tests: Contract + unit tests for complex parsing
- Deliverables: Extended parser, modifier arithmetic, validation, 422 errors

### US3: Advantage/Disadvantage (P3 - Enhancement)

- Tasks: T037-T049
- Tests: Contract + statistical tests
- Deliverables: Dual-roll mechanism, selection logic, response messages

### Polish & Infrastructure (Cross-Cutting)

- Tasks: T050-T080
- Tests: Integration, performance, security
- Deliverables: Persistence, additional endpoints, CI/CD, documentation

---

## Parallel Execution Opportunities

### Can run in parallel:

**Phase 1 (Setup)**:

- T002, T002b, T002c, T002d (all projects at same time)
- T003, T003b, T003c (all test projects at same time)
- T004-T007 (all NuGet additions at same time)

**Phase 2 (Foundational)**:

- T010-T012c (all domain entities and enums independently)

**Phase 3 (US1)**:

- T015, T015b, T016, T016b (all contract tests)
- T017, T017b, T018, T018b (parser and roller implementations)

**Phase 6 (Polish)**:

- T050, T050b (database setup)
- T054, T054b (additional endpoints)
- T061, T061b (documentation generation)
- T071, T071b (containerization)

---

## Dependencies

```
Setup (Phase 1)
    ↓
Foundational (Phase 2)
    ↓
US1 (Phase 3) ←→ US2 (Phase 4) ←→ US3 (Phase 5)
    ↓
Polish (Phase 6)
```

**Important**: Each user story is independent after Phase 2. US2 and US3 can start as soon as Phase 2 is complete, but depend on separate implementation files (no file conflicts).

---

## Implementation Strategy

### MVP Scope (Minimum Viable Product)

- Implement Phase 1, Phase 2, Phase 3 (US1 only)
- Stop after T025
- Result: Basic dice rolling works, <1ms performance met, all tests pass
- **Time estimate**: 3-4 days

### Version 1.0 (Full Feature)

- Implement Phase 1-5 (all user stories)
- Stop after T049
- Result: Complete dice engine with advantage/disadvantage, all tests pass
- **Time estimate**: 5-7 days

### Production Ready

- Implement all phases (Phase 1-6)
- Complete all 80 tasks
- Result: Fully deployed, documented, tested, with CI/CD and database persistence
- **Time estimate**: 10-12 days

---

## Testing Strategy

**Test-First (TDD)**:

- Write contract tests first (T015-T016b, T026-T026c, T037-T038b)
- Tests FAIL initially (no implementation)
- Implement code to make tests PASS
- Refactor for readability

**Coverage Targets**:

- DiceParser: 100% (all branches tested)
- DiceRoller: 100% (randomization validated)
- DiceService: ≥95%
- Controllers: ≥90% (integration focus)

**Test Levels**:

- Unit: DiceParser, DiceRoller, DiceService (fast, no I/O)
- Integration: RollController, RollRepository (database, HTTP)
- Performance: Latency benchmarks (throughput validation)
- Statistical: Advantage/Disadvantage distribution verification

---

**Version**: 1.0.0 | **Created**: 2026-02-06 | **Status**: Ready for Implementation
