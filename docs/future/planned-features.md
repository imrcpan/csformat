# Planned Features

CsFormat is intended to be a fast, highly configurable formatter for C#. Its purpose is to format source layout, not to perform code cleanup or semantic refactoring. This document is a plan; it does not claim that the features below are implemented.

## Goals

- Format large C# codebases substantially faster than project-oriented cleanup workflows.
- Offer granular, predictable layout rules comparable in spirit to clang-format.
- Support current C# syntax and evolve with the language.
- Preserve program structure, comments, directives, disabled text, and generated source unless configured otherwise.
- Keep Debug development on the JIT while allowing the CLI to publish with Native AOT.

## Non-goals for the initial formatter

Formatting must not silently become code cleanup. The initial scope excludes sorting or removing using directives, converting namespace styles, simplifying expressions, applying analyzer fixes, or changing naming. Such operations may be considered later as separate, explicit modes.

## Architecture

- **CsFormat.Core** owns configuration, C# parsing, layout decisions, formatting results, and diagnostics.
- **CsFormat.Cli** owns command-line arguments, file discovery, bounded parallel execution, output, diffs, and exit codes.
- **CsFormat.Core.Tests** owns behavioral, configuration, compatibility, idempotence, and performance-regression tests.

The intended pipeline is:

1. Discover input files and apply include/exclude filters.
2. Resolve configuration for each input path.
3. Parse C# with a syntax-aware parser.
4. Apply layout rules and line-breaking decisions.
5. Produce text edits or formatted text.
6. Write changes, print a diff, or report whether changes are needed.

The default path should work file-by-file and should not require loading a complete MSBuild solution or performing semantic compilation. Configuration and immutable rule data should be cached. Files can be processed in parallel with a bounded worker count; output and diagnostics must remain deterministic.

### Static analysis convention

CsFormat must analyze source and configuration statically. It must not dynamically compile user code, build projects or solutions, or load project dependencies to format source. Formatting decisions must not require executing the target program or resolving its runtime dependencies. This keeps the tool predictable, safe to run on untrusted repositories, and independent of project build side effects.

Roslyn is the leading candidate for parsing because it understands C# syntax, trivia, directives, and language versions. CsFormat should own its layout decisions rather than merely wrap dotnet format or CleanupCode. Before choosing Roslyn package boundaries, verify Native AOT and trimming behavior in a small spike. Prefer the narrowest viable parser dependency; avoid Workspaces or MSBuild services in the default CLI path unless measurements prove they are needed.

## Planned capabilities

### Initial formatting rules

- Spaces or tabs, indentation width, tab width, final newline, and line-ending behavior (preserve, LF, or CRLF).
- Spacing around operators, commas, casts, parentheses, brackets, attributes, and other syntax-specific token pairs.
- Newline placement for declarations, control flow, else, catch, and finally.
- Brace placement independently for types, methods, accessors, control-flow blocks, lambdas, anonymous methods, and initializers.
- Blank-line and simple-block arrangement rules.
- Comment and documentation-comment preservation and layout.
- Exclusion or preservation of generated files, preprocessor directives, and disabled code.
- A configurable line-width target and deterministic wrapping rules.

### Advanced layout rules

- Wrapping strategies for method and constructor arguments, parameters, object and collection initializers, fluent call chains, binary expressions, switch expressions, and other long constructs.
- Per-construct policies to preserve existing breaks, wrap only when required, or put elements on separate lines.
- Syntax-aware indentation for continuation lines and nested expressions.
- Clear precedence between a line-width target and explicit per-construct rules.

These rules are the main opportunity to go beyond a small set of whitespace options. Each rule must have examples, a precise definition, and golden tests.

### CLI behavior

The planned CLI should support formatting files and recursively discovered directories, include/exclude globs, generated-file filtering, check-only mode, diff output, standard input/output, bounded worker count, and quiet or verbose diagnostics. Exit codes should distinguish success, changes needed in check mode, invalid configuration, and I/O or parse failures. Exact command names should be documented in the README before implementation is considered complete.

## Configuration design

The proposed project-level configuration file is .csformat. The initial format should be JSON with comments (JSONC), with a published JSON Schema for editor completion and configuration checks. JSONC is familiar, supports nested rules and path overrides, and can be parsed with strict, statically analyzable code. The format must be versioned from its first release.

An illustrative shape is:

~~~jsonc
{
  "$schema": "https://csformat.dev/schema/v1.json",
  "version": 1,
  "baseStyle": "default",
  "files": {
    "include": ["**/*.cs"],
    "exclude": ["**/bin/**", "**/obj/**", "**/*.g.cs", "**/*.Designer.cs"]
  },
  "format": {
    "indentation": { "style": "space", "size": 4 },
    "lineEnding": "preserve",
    "finalNewline": true,
    "lineWidth": 100,
    "braces": {
      "types": "sameLine",
      "methods": "nextLine",
      "accessors": "sameLine",
      "controlBlocks": "sameLine",
      "initializers": "sameLine"
    },
    "wrapping": {
      "objectInitializer": "oneElementPerLine",
      "collectionInitializer": "oneElementPerLine",
      "fluentCalls": "preserveWhenPossible",
      "binaryExpressions": "wrapWhenNeeded"
    },
    "blocks": {
      "simpleBlocks": "multiLine",
      "simpleEmbeddedStatements": "neverSameLine"
    }
  },
  "overrides": [
    {
      "include": ["src/Generated/**/*.cs"],
      "format": { "enabled": false }
    }
  ]
}
~~~

This is illustrative; names and exact value sets must be finalized alongside the first implementation and schema.

### Discovery and precedence

Recommended precedence, from lowest to highest:

1. Built-in defaults.
2. Supported .editorconfig options applicable to the source path.
3. .csformat base settings and matching path overrides.
4. Explicit CLI options.

A .csformat file in a parent directory should apply to descendants. Nested configuration discovery and override ordering must be deterministic and tested. Document whether nested configuration extends or replaces parent settings; explicit inheritance with an opt-in root/stop marker is recommended over silent replacement.

EditorConfig compatibility should be deliberate, not a claim to support every key. Map common C# formatting options and publish a compatibility table. Enumerate support for ReSharper-specific resharper_* options individually. Analyzer severities such as dotnet_diagnostic.*.severity are not layout rules and should not be treated as code fixes.

Real-world configurations may combine line-width targets, brace behavior by declaration kind, initializer wrapping, simple-block arrangement, generated-code exclusion, and formatter-specific extensions. These cases should guide compatibility planning without implying support for every third-party option.

### Configuration diagnostics

- Report malformed JSONC and unsupported versions with a location-aware error.
- Check value types and enum values before formatting files; report invalid values.
- Warn on unknown keys by default; provide strict mode to treat them as errors.
- Explain which configuration file and override supplied an effective value in a future explain-config command.

## Correctness and testing

The formatter should satisfy these invariants:

- Formatting already formatted input produces no further changes.
- Formatting does not alter syntax structure, except trivia/layout owned by the formatter.
- Directives, disabled text, comments, and string contents remain intact.
- Invalid or incomplete source is handled safely and reported without corrupting the file.
- Output is deterministic across worker counts and repeated runs.

Tests should include golden cases for each rule, configuration precedence, malformed configuration, generated-file and glob handling, parser-version cases, and property-based or fuzz tests for idempotence and syntax preservation. The corpus should include large files, nested expressions, directives, raw strings, collection expressions, and new C# constructs.

## Performance and release gates

Do not publish speed claims before measuring. Maintain a reproducible corpus including representative C# repositories with varied sizes, syntax, and formatting configurations. Record cold and warm elapsed time, files per second, peak memory, and tool versions. Compare the default path with dotnet format whitespace; include CleanupCode when its version and invocation are available.

Release gates should include correctness and idempotence tests, Debug JIT and Release Native AOT CLI publish, no unaddressed AOT/trimming warnings, no unexpected MSBuild loading in the default path, and benchmark regressions reviewed against recorded baselines.

## References

- [clang-format style options](https://clang.llvm.org/docs/ClangFormatStyleOptions.html)
- [Microsoft dotnet format command](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-format)
- [Microsoft code-analysis configuration files](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/configuration-files)
