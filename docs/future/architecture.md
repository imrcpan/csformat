# Architecture

This document defines the proposed architecture for CsFormat as a long-lived production formatter. It is a design, not a demo implementation. The initial solution remains intentionally small: one formatting library, one CLI, and one test project. Internal organization follows responsibilities rather than one project per concept.

## Architectural goals

- Keep formatting behavior deterministic, explainable, and testable.
- Make the common path fast for many independent source files.
- Provide granular configuration without coupling formatting to a specific editor or build system.
- Preserve syntax and non-formatting source text.
- Keep the executable Native-AOT-compatible and statically analyzable.
- Keep public API surface small; use internal types for implementation details.
- Permit future language and configuration growth without premature plugin, service-container, or multi-assembly infrastructure.

## System boundary and invariants

CsFormat is a source formatter. Its input is source text plus explicit formatting configuration; its output is formatted text, edits, diagnostics, and process status. The formatter does not need a project's semantic model.

The tool must analyze source and configuration statically. It must not dynamically compile user source, build projects or solutions, load project assemblies or dependencies, execute target code, or resolve runtime references as part of formatting. SDK/compiler components may be used as static parsing libraries, subject to AOT and trimming checks. Their use must not turn the formatter into a project host.

Core invariants:

- Formatting changes layout only; it does not silently apply code fixes or semantic transformations.
- Reformatting output with the same effective configuration is idempotent.
- Comments, directives, disabled regions, and token contents are preserved unless a setting explicitly governs their layout.
- One file's result does not depend on processing order or worker count.
- Configuration errors are reported before affected files are modified.
- File writes are atomic where the platform permits; failed formatting must not leave a partially written source file.

## Project and dependency structure

There are exactly three project roles in the initial solution:

~~~text
src/
  CsFormat.Core/
    CsFormat.Core.csproj
  CsFormat.Cli/
    CsFormat.Cli.csproj
  CsFormat.Core.Tests/
    CsFormat.Core.Tests.csproj
  CsFormat.slnx
~~~

Dependency direction:

~~~text
CsFormat.Cli ───────▶ CsFormat.Core
CsFormat.Core.Tests ▶ CsFormat.Core
~~~

CsFormat.Core must not reference the CLI, test framework, MSBuild, or a project system. CsFormat.Cli is the composition root and is the only production executable. Tests reference Core. If black-box CLI tests are needed, the test harness may launch the already-built CLI as a child process; that is test orchestration, not a production dependency from Core.

Do not add a project merely to represent each folder. Split assemblies only when a stable independent deployment or ownership boundary appears and measurements justify the cost.

## CsFormat.Core

### Responsibilities

Core owns all formatting semantics and reusable, host-independent behavior:

- Strongly typed configuration values and checks.
- Configuration resolution from provided sources and per-file paths.
- C# parsing and syntax-aware classification.
- Whitespace and line-break decisions.
- Preservation of trivia and source text outside owned formatting spans.
- Minimal text edits, formatted output, and diagnostics.
- Cancel support and immutable per-run context.

Core does not discover an entire repository, print terminal output, select exit codes, mutate files, load solution/project models, or inspect assembly references. Its API accepts explicit source text, a logical path, and resolved configuration. It returns a result and performs no hidden I/O.

### Internal folder and namespace layout

Folders should match namespaces, with a small number of files per cohesive responsibility. This is a target organization; create folders when their responsibilities have real code, not as empty scaffolding.

~~~text
CsFormat.Core/
  Config/
    Parse/                   CsFormat.Core.Config.Parse
    Resolve/                 CsFormat.Core.Config.Resolve
    Check/                   CsFormat.Core.Config.Check
  Format/
    CSharp/                  CsFormat.Core.Format.CSharp
    Layout/                  CsFormat.Core.Format.Layout
    Rules/                   CsFormat.Core.Format.Rules
    Text/                    CsFormat.Core.Format.Text
  Diagnostics/               CsFormat.Core.Diagnostics
  Public API files           CsFormat.Core
~~~

Responsibilities:

- Config/Parse reads .csformat and supported EditorConfig inputs into typed configuration; it does not traverse the filesystem.
- Config/Resolve merges already-discovered configuration layers for one source path according to documented precedence.
- Config/Check ensures setting values and format versions are supported, reports incompatible combinations, and includes source locations.
- Format/CSharp contains the parser adapter and syntax-specific classification. Keep parser-specific types behind this boundary where practical.
- Format/Layout makes local spacing, indentation, and line-break decisions from syntax and effective settings.
- Format/Rules contains immutable settings and rule dispatch. Avoid a class or interface for every boolean option; use cohesive typed rule groups.
- Format/Text contains source spans, text changes, newline/encoding metadata, and safe application of edits.
- Diagnostics defines diagnostic codes, severity, location, and stable messages.

The public API should be a small facade and a few immutable data types, such as a formatter entry point, options/configuration types, and a formatting result. Names and exact signatures should be finalized with the first real use case. Do not expose Roslyn syntax nodes, internal layout machinery, or mutable global options as the long-term public contract.

### Format pipeline

For each file, Core performs these conceptual stages:

1. Receive source text, a logical path, and effective immutable settings.
2. Parse using the configured C# language version, without compilation or semantic binding.
3. Identify syntax and trivia boundaries that the formatter owns.
4. Compute whitespace/layout decisions, including line-break choices.
5. Emit a deterministic set of text changes or a complete formatted string.
6. Return diagnostics and whether output differs from input.

The first implementation should favor a straightforward, measurable rule pipeline over a generalized layout DSL. A separate solver or document-layout engine is justified only if real C# constructs and benchmarks show local rules cannot meet line-wrapping requirements.

## CsFormat.Cli

### Responsibilities

CLI owns operating-system and process concerns:

- Parse arguments and render help/version output.
- Discover files from explicit paths and supported glob patterns.
- Apply path filters and locate configuration files.
- Read/write files and honor encoding and line-ending settings.
- Run independent files with bounded parallelism.
- Present diagnostics, diffs, progress, and stable exit codes.
- Compose Core services once at startup and pass explicit inputs to Core.

CLI must not contain formatting rules, parse C# itself, or use MSBuild to inspect projects. Filesystem traversal should be isolated from Core and should avoid following directory symlinks by default unless an explicit option and cycle-safe policy are designed.

### Internal folder and namespace layout

~~~text
CsFormat.Cli/
  Args/                       CsFormat.Cli.Args
  Files/                      CsFormat.Cli.Files
  Config/                     CsFormat.Cli.Config
  Run/                        CsFormat.Cli.Run
  Output/                     CsFormat.Cli.Output
  Program.cs                  CsFormat.Cli
~~~

- Args parses commands and options; it contains no formatting behavior.
- Files handles deterministic file enumeration, glob matching, and filters.
- Config discovers configuration files and passes their contents to Core; I/O stays here, interpretation stays in Core.
- Run handles orchestration, bounded concurrency, cancel support, write safety, and per-file outcome aggregation.
- Output handles terminal formatting, unified diff rendering, and exit-code mapping.

Use direct construction and explicit dependencies. Do not add a DI container for this application-sized object graph.

## CsFormat.Core.Tests

### Responsibilities and organization

The test project references Core and contains tests organized by behavior:

~~~text
CsFormat.Core.Tests/
  Config/
    Parse/
    Resolve/
    Check/
  Format/
    CSharp/
    Layout/
    Text/
  Properties/
  TestData/
~~~

Names should identify observable behavior, not implementation details. Golden tests are appropriate for exact formatting output. Add invariant tests for idempotence, syntax preservation, deterministic output, and cancel behavior. Property-based or fuzz testing should be introduced where it provides reproducible minimized failures, not as an unbounded test dependency.

Test categories:

- Unit tests for config parsing, precedence, and rule decisions.
- Golden tests for each syntax/layout rule and interactions between rules.
- Regression tests for every fixed bug, with compact source fixtures.
- Property/invariant tests for idempotence and preservation.
- Performance benchmarks separate from ordinary unit-test timing where practical; benchmark output is not a correctness assertion on shared CI.
- CLI black-box tests only for command behavior that cannot be tested through Core. Do not add a fourth production project solely for tests.

## Configuration flow

CLI discovers configuration files and provides their text and paths to Core. Core parses and checks each supported format, resolves applicable layers, and produces immutable effective settings for a file. Parsed configuration may be cached for many files. Cache keys must include all inputs that affect interpretation, such as normalized path, config identity, and format version. Cache lifetime is one CLI run initially; cross-process caches are not required.

Configuration resolution must be pure after input text and paths are provided. It must not read arbitrary files, load assemblies, or evaluate expressions from configuration. Unknown keys and unsupported values produce deterministic diagnostics.

## Error and result model

Expected failures should be represented as typed results/diagnostics rather than exceptions for ordinary invalid input. Exceptions are reserved for unexpected faults and programming errors. Diagnostics should have stable codes, severity, source path, optional span, and a user-facing message.

Core returns outcomes; CLI decides whether a diagnostic is printed, whether a file is written, and which process exit code applies. A failure on one file must not silently suppress results for unrelated files; the policy for continue-on-error versus fail-fast belongs to explicit CLI options.

## Performance and concurrency

The unit of parallel work is a file. Core's per-file operation should be reentrant and should not depend on mutable static state. Share immutable configuration and parser-independent rule data; do not share mutable parser state between workers. Use bounded concurrency to cap memory and avoid oversubscribing machines.

Measure parsing, configuration, layout, and writing separately before optimizing. Optimize allocations and repeated configuration work based on profiles. Avoid premature object pools, custom schedulers, and caches whose invalidation rules are harder to maintain than their measured benefit.

## Engineering conventions

- Keep public types few, immutable where practical, and documented.
- Use explicit names and direct control flow; avoid generic frameworks for one implementation.
- Make configuration defaults and precedence visible in one place.
- Keep parser-specific APIs, filesystem I/O, and terminal output out of formatting rule code.
- Make diagnostics stable and testable; never use console output in Core.
- Support cancel requests at file and major pipeline boundaries.
- Keep all code statically analyzable, reflection-free, and Native-AOT-safe.
- Treat a new project, abstraction layer, or dependency as a design decision that must solve a demonstrated problem.

## Decisions requiring implementation spikes

These are open decisions, not permission to bypass the invariants:

1. Which Roslyn package/API provides required parser and language-version coverage with the smallest dependency and acceptable AOT/trimming results?
2. Should Core expose a facade over Roslyn or keep Roslyn in one internal adapter while exposing source text and spans?
3. Which JSONC parser provides strict diagnostics, low overhead, and AOT compatibility without runtime reflection?
4. Which wrapping rules need global lookahead, and can local decisions meet those cases before introducing a more general layout engine?
5. What are the exact public API and configuration compatibility boundaries?

Each spike should have a written question, a small testable prototype, measured outcomes, and a recorded decision before implementation expands around it.
