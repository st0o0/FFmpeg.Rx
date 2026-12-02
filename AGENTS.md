# FFmpeg.Rx

Reactive FFmpeg process wrapper using R3 Observables. Type-safe, composable, testable.

## Conventions reference

Anvil (https://anvil.st0o0.net) is binding for all C# in this repository. It is a requirement, not background reading.

- Index of pages: https://anvil.st0o0.net/llms.txt (full text: https://anvil.st0o0.net/llms-full.txt)
- Look conventions and library docs up with the `snotra` MCP tools (`search_docs`, `read_page`, `list_pages`) before fetching URLs; the sources are listed in `.snotra.json`.
- Read the matching Anvil page before writing or changing code in an area. If the `anvil` Claude Code plugin is installed it hands the page over on the first edit per topic; otherwise read it yourself.
- When delegating C# work to a subagent, state in the prompt that Anvil is binding.

Below are FFmpeg.Rx-specific extensions and overrides. When a rule here conflicts with Anvil, this file wins.

## Hard rules

These rules are binding and repeat the most-violated parts of Anvil. They are not the whole of Anvil: read the matching page (snotra `read_page`) before working in an area.

### Always

- Every new enum starts with `Unknown = 0`; every member of a persistence enum has an explicit `int` value that is never changed, reused or reordered.
- Convert between enum types only with an exhaustive `switch` expression whose `_ => throw new ArgumentOutOfRangeException(...)` arm covers `Unknown`; never `(Target)(int)source`.
- Never use `string` for a value from a known finite set and never call `.ToString()` on an enum in a response.
- Never modify `.editorconfig` (no custom style or naming rules, no severity changes), add `<NoWarn>` or `#pragma warning disable`; fix the code. The build stays at 0 warnings; run `dotnet format` after editing `.cs` files.
- Add and remove packages only with `dotnet add package` / `dotnet remove package`, never by editing `.csproj` or `Directory.Packages.props` by hand.
- No `async void`, `.Result` or `.Wait()`; pass a `CancellationToken` through wherever the signature allows one; inject `TimeProvider`, never read `DateTime.Now` / `DateTime.UtcNow`.
- Tests assert the exact value (never only "not null" or "did not throw"), never use `Thread.Sleep` / `Task.Delay`, and pass `TestContext.Current.CancellationToken`.

Details: `/csharp/coding-standards/`, `/csharp/async-patterns/`, `/csharp/type-design/`, `/csharp/enum-conventions/`, `/testing/philosophy/`, `/testing/assertions/`, `/getting-started/project-scaffolding/`.

## Solution structure

```
src/
  FFmpeg.Rx/              # Main library
    Builder/              # Scoped fluent builders → produce pipeline records
    Codecs/               # Value objects: VideoCodec, AudioCodec, etc.
    Events/               # FfmpegEvent hierarchy (Observable stream)
    FilterGraph/          # Complex filter graph (DAG)
    Filters/              # Simple filter interfaces + implementations
    Internal/             # ArgumentSerializer, ProgressParser, ErrorClassifier, ProbeRunner
    Metadata/             # FFMetadata chapter builder
    Models/               # Pipeline records: PipelineConfig, InputConfig, OutputConfig, etc.
    Probing/              # ffprobe: MediaInfo, stream info records
  FFmpeg.Rx.Tests/        # xUnit v3 unit tests (no ffmpeg binary needed)
  FFmpeg.Rx.IntegrationTests/ # xUnit v3 integration tests (requires ffmpeg)
    Internal/             # FfmpegTestBase, FfmpegAssert, FfmpegFixture
    Transcode/            # Real encoding, remuxing, format conversion
    EventStream/          # Progress events, cancellation, error handling
    Probing/              # ffprobe against known test files
    Filters/              # Scale, crop verified by probing output
    PipeIO/               # Pipe input/output via CliWrap
    Advanced/             # Multi-output, containers, metadata
testdata/                 # Synthetic test media (lavfi-generated, CC0)
```

## Architecture

Three-layer design — each layer is independently testable:

```
Layer 1: Pipeline records   — what the user wants   (PipelineConfig, OutputConfig, CodecConfig...)
Layer 2: Scoped builders    — how the user says it   (PipelineBuilder, OutputBuilder, StreamBuilder...)
Layer 3: Serializer+CliWrap — how it gets done        (ArgumentSerializer, FfmpegSession via CliWrap)
```

### Core types

| Type | Role |
|------|------|
| `PipelineConfig` | Root record: inputs + outputs + global options |
| `InputConfig` | Abstract: FileInput, UrlInput, PipeInput |
| `OutputConfig` | Typed output: destination, streams, container, filters, metadata, time range |
| `StreamConfig` | Stream mapping with disjoint CodecConfig |
| `CodecConfig` | Abstract: StreamCopy, VideoEncode, AudioEncode, SubtitleEncode |
| `IFfmpegSession` | Consumer-facing interface (mockable) |
| `FfmpegSession` | Implementation: CliWrap execution, R3 event bridging |
| `ArgumentSerializer` | Pattern-matches on records → CLI string |

### Value objects (readonly record struct)

`VideoCodec`, `AudioCodec`, `SubtitleCodec`, `Bitrate`, `Framerate`, `Preset`,
`VideoProfile`, `Tune`, `PixelFormat`, `ContainerFormat`, `HWAccel` — all with
static factories and `Custom()` escape hatch.

### Disjoint sum types

- `CodecConfig` → StreamCopy | VideoEncode | AudioEncode | SubtitleEncode
- `QualityConfig` → ConstantQuality(Crf) | ConstantBitrate(Rate)
- `OutputDestination` → FileDestination | PipeDestination | NullDestination
- `FilterConfig` → SimpleFilterConfig | ComplexFilterConfig

### Event stream

`FfmpegEvent` (abstract) → `StartedEvent`, `ProgressEvent`, `LogEvent`,
`CompletedEvent`, `FailedEvent`. Single `Observable<FfmpegEvent>` with typed
convenience projections (`.Progress`, `.Log`).

### One session = one process

Build → Run → Done. No reuse. `FfmpegSession` enforces single-use via `Interlocked.Exchange`.

## Architecture guardrails

- Records are the testable truth — builders are syntactic sugar
- No string bags for domain concepts — every FFmpeg concept has a .NET type
- `readonly record struct` for value objects — zero allocation, value semantics
- `sealed` on all concrete classes — unsealing is a conscious decision
- Internal constructors on session types — creation via builders or factories
- `CustomArg()` escape hatch on every builder for uncovered flags
- Filters keep existing typed record design — no changes needed
- Probing API (`Ffprobe.AnalyseAsync`) stays unchanged

## C# conventions

Base rules: see Anvil C# Conventions. Additional FFmpeg.Rx rules:

- Allman braces, 4-space indent
- No XML docs, no `this.` qualifier
- Enums start with `Unknown = 0`
- `dotnet format` enforced, warnings are errors
- Private constructors + static factories on value objects (WebSocket.Rx pattern)

## Test conventions

Base assertion and test philosophy rules (incl. no vacuous assertions): see Anvil Testing conventions.
FFmpeg.Rx-specific patterns:

- xUnit v3 on Microsoft.Testing.Platform — run the whole solution with `dotnet test --solution FFmpeg.Rx.slnx` from `src/`, a single project with `dotnet run --project <path>`
- **Inline timeouts on async tests**: every `[Fact]` that awaits must have a `CancellationToken` timeout
- **Assert typed values**: test that records contain the right typed data, not that strings look right
- Layer 1 tests: construct records, assert property values
- Layer 2 tests: run builder, assert produced record matches expected
- Layer 3 tests: pass known records to serializer, assert CLI string output

## Public API

- The public API of `src/FFmpeg.Rx` is pinned by `Microsoft.CodeAnalysis.PublicApiAnalyzers` (`PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` next to the csproj); an unrecorded or missing public member fails the build (RS0016 / RS0017).
- A new public member goes into `PublicAPI.Unshipped.txt` (IDE code fix or `dotnet format analyzers src/FFmpeg.Rx/FFmpeg.Rx.csproj --diagnostics RS0016`). A NEW overload with optional parameters next to an existing one triggers RS0026.
- Removing or changing a shipped member is a breaking change: it needs a `*REMOVED*` entry in `PublicAPI.Unshipped.txt` and a `feat!`/`fix!` commit.
- At release the unshipped entries move to `PublicAPI.Shipped.txt`.

## Build & test

```powershell
dotnet build src/FFmpeg.Rx.slnx
dotnet format src/FFmpeg.Rx.slnx --verify-no-changes
dotnet run --project src/FFmpeg.Rx.Tests/FFmpeg.Rx.Tests.csproj
```

## Dependencies

- R3 (Cysharp) — reactive Observable implementation
- CliWrap — process execution, stdin/stdout piping
- xUnit v3 — testing on Microsoft.Testing.Platform
- System.Text.Json — ffprobe JSON parsing (source-generated)
