
# CHANGELOG

## 1.3.0

1. **Separate auto property accessors from simple blocks**: Keep semicolon only auto properties (`{ get; set; }`, `{ get; init; }`) on one line, while expanding expression bodied accessors, ordinary blocks, and block bodied lambdas.
2. **Compact empty collection expressions**: Keep `[]` on one line in all wrapping modes; non empty collections still wrap one item per line in `OnePerLine` mode.
3. **Inline single attribute lists**: Keep singleton attributes like `[Fact]` on one line in `OnePerLine` mode, while multi attribute lists continue wrapping.

## 1.2.0

Support per-rule line width overrides: Added optional configuration to set independent line widths for specific WrapWhenNeeded wrapping categories (including declaration parameters), overriding the global format.lineWidth. Existing behavior remains unchanged when unset.
