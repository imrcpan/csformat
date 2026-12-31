
# CHANGELOG

## 1.6.0

Added an opt-in `preserveLeft` setting for assignment wrapping, attempting layouts for nested arguments, parenthesized expressions, or binary expressions when exceeding effective width and falling back when assignment, category, or global limits cannot be satisfied.

## 1.5.0

Added per-statement line wrapping settings for control flow statements (`if`, `for`, `foreach`, etc.), supporting custom indentation levels (0, 1, or 2, defaulting to 1) as well as optional alignment to either the start or right after the opening parenthesis.

## 1.4.0

- New rules of blank line between statements. Now you can config whether preserve blank line between statements and whether reduce multiple blank lines to one.
- Add configurable indentation for wrapped assignment right-hand sides. The setting applies consistently to variable initializers and assignment expressions.

## 1.3.0

- Keep semicolon only auto properties (`{ get; set; }`, `{ get; init; }`) on one line, while expanding expression bodied accessors, ordinary blocks, and block bodied lambdas.
- Keep `[]` on one line in all wrapping modes; non empty collections still wrap one item per line in `OnePerLine` mode.
- Keep singleton attributes like `[Fact]` on one line in `OnePerLine` mode, while multi attribute lists continue wrapping.
- Keep the lambda body indented one level beyond the arrow line when it wraps.
- Each supported delimited syntax category can select `NextLine`, `SameLine`, or `Preserve` independently.

## 1.2.0

Support per-rule line width overrides: Added optional configuration to set independent line widths for specific WrapWhenNeeded wrapping categories (including declaration parameters), overriding the global format.lineWidth. Existing behavior remains unchanged when unset.
