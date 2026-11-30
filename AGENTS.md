# Instructions for the coding agent

These rules apply to every agent that changes this repository.
They use Simplified Technical English: one idea in each sentence.

## What you can change

- You can change `src/`.
- You can change the protocol driver in `tests/TokenGateway.AcceptanceTests/Drivers/`.
- You can add unit tests.

## What you must not change

- Do not change `specs/`. The human writes and approves the scenarios.
- Do not change `tests/TokenGateway.AcceptanceTests/Scenarios/`.
- Do not change `tests/TokenGateway.AcceptanceTests/Dsl/`.
- Do not change `ste/` or `.github/`.
- If a scenario is wrong, stop. Write the problem in the pull request. Ask the human.

The CI rejects a pull request that changes these files without the `spec-approved` label.

## Definition of done

1. All the acceptance tests pass: `dotnet test`.
2. The STE linter passes: `dotnet run --project tools/SteLint -- specs`.
3. The SATD scanner passes: `dotnet run --project tools/SatdScan -- --specs specs src tests tools`.

## Technical debt

If you leave debt in the code, declare it with this marker, just above the code:

```csharp
// SATD(type=design, spec=AC-13):
// The token store keeps the tokens in memory. Use a shared store.
```

- `type` is one of: `design`, `defect`, `test`, `requirement`, `documentation`.
- `spec` is the id of the acceptance criterion. It is mandatory.
- Do not declare debt on a critical criterion (tag `@critical`). Complete the code.
- For an empty `catch`, put the marker inside the `catch` block.
- Do not use a free `TODO`, `FIXME` or `HACK`.
- Do not skip a test, disable a warning or throw `NotImplementedException` without a marker.
