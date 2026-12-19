---
paths:
  - "src/FFmpeg.Rx.Tests/**"
  - "src/FFmpeg.Rx.IntegrationTests/**"
---

# FFmpeg.Rx test conventions

## Test conventions

Base assertion and test philosophy rules (incl. no vacuous assertions): see Anvil Testing conventions.
FFmpeg.Rx-specific patterns:

- xUnit v3 on Microsoft.Testing.Platform — run the whole solution with `dotnet test --solution FFmpeg.Rx.slnx` from `src/`, a single project with `dotnet run --project <path>`
- **Inline timeouts on async tests**: every `[Fact]` that awaits must have a `CancellationToken` timeout
- **Assert typed values**: test that records contain the right typed data, not that strings look right
- Layer 1 tests: construct records, assert property values
- Layer 2 tests: run builder, assert produced record matches expected
- Layer 3 tests: pass known records to serializer, assert CLI string output
