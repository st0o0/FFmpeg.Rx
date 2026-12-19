---
paths:
  - "src/FFmpeg.Rx/PublicAPI.*.txt"
  - "src/FFmpeg.Rx/**"
---

# FFmpeg.Rx public API

## Public API

- The public API of `src/FFmpeg.Rx` is pinned by `Microsoft.CodeAnalysis.PublicApiAnalyzers` (`PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` next to the csproj); an unrecorded or missing public member fails the build (RS0016 / RS0017).
- A new public member goes into `PublicAPI.Unshipped.txt` (IDE code fix or `dotnet format analyzers src/FFmpeg.Rx/FFmpeg.Rx.csproj --diagnostics RS0016`). A NEW overload with optional parameters next to an existing one triggers RS0026.
- Removing or changing a shipped member is a breaking change: it needs a `*REMOVED*` entry in `PublicAPI.Unshipped.txt` and a `feat!`/`fix!` commit.
- At release the unshipped entries move to `PublicAPI.Shipped.txt`.
