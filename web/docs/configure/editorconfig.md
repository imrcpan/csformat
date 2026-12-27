# EditorConfig

csformat reads the EditorConfig keys listed here in addition to `.csformat`; other EditorConfig keys are ignored. Values in a more specific `.editorconfig` override parent EditorConfig values. Project `.csformat` files are then applied parent-to-child, followed by supported command-line options. Put C# rules in a section such as `[*.cs]`. Defaults are spaces, indent size and tab width 4, preserved line endings, final newline on, newline before `else`/`catch`/`finally` and between query clauses, and width-based wrapping off. Unset spacing and brace keys use the defaults described in [Spacing](./spacing) and [Braces](./braces).

```ini
[*.cs]
indent_style = space
indent_size = 4
```

## Parameters

### `root`

Controls parent `.editorconfig` lookup. Use this only at the top level.

`true` stops lookup above this file; `false` (default) continues toward parent directories.

```ini
root = true
```

```csharp
class C
{
    void M() { }
}
```

### `indent_style`

Chooses spaces or tabs for indentation.

`space` emits spaces; `tab` emits tabs.

```ini
[*.cs]
indent_style = space
```

```csharp
class C
{
    void M() { }
}
```

### `indent_size`

Sets the indentation step as a positive integer.

`2` uses two spaces per level; `4` uses four.

```ini
[*.cs]
indent_size = 2
```

```csharp
class C
{
  void M() { }
}
```

### `tab_width`

Sets the number of columns represented by a tab.

A positive integer; `8` counts each tab as eight columns.

```ini
[*.cs]
tab_width = 8
```

```csharp
class C
{
	void M() { }
}
```

### `end_of_line`

Sets the newline sequence.

`lf` writes LF; `crlf` writes CRLF. Other values, including `cr`, are ignored.

```ini
[*.cs]
end_of_line = crlf
```

```csharp
class C
{
}
```

### `insert_final_newline`

Controls the final newline at end of file.

`true` adds a final newline; `false` removes trailing newline characters.

```ini
[*.cs]
insert_final_newline = false
```

```csharp
class C { }
```

### `csharp_new_line_before_open_brace`

Controls brace placement across C# constructs.

`all` puts every supported brace on the next line; `none` puts all on the header line. A comma-separated list puts selected groups on the next line and other groups on the header line. `methods` and `local_functions` share one setting; `properties`, `accessors`, `events`, and `indexers` share one; `anonymous_types` and `object_collection_array_initializers` share one. `control_blocks` sets general control blocks, if statements, loops, and switch statements together. Selecting any category selects its whole group. Available names: `types`, `methods`, `local_functions`, `properties`, `accessors`, `events`, `indexers`, `control_blocks`, `lambdas`, `anonymous_methods`, `anonymous_types`, `object_collection_array_initializers`.

```ini
[*.cs]
csharp_new_line_before_open_brace = types, methods
```

```csharp
class C
{
    void M()
    {
    }
}
```

### `csharp_new_line_before_else`

Controls whether `else` starts on a new line.

`true`: `}\nelse`; `false`: `} else`.

```ini
[*.cs]
csharp_new_line_before_else = false
```

```csharp
if (ready) { Start(); } else { Stop(); }
```

### `csharp_new_line_before_catch`

Controls whether `catch` starts on a new line.

`true` puts catch below `}`; `false` keeps `} catch` together.

```ini
[*.cs]
csharp_new_line_before_catch = false
```

```csharp
try { Run(); } catch (Exception) { Recover(); }
```

### `csharp_new_line_before_finally`

Controls whether `finally` starts on a new line.

`true` puts finally below `}`; `false` keeps `} finally` together.

```ini
[*.cs]
csharp_new_line_before_finally = false
```

```csharp
try { Run(); } finally { Close(); }
```

### `csharp_new_line_before_while`

Controls `while` placement in a do/while statement.

`true` starts while on a new line; `false` keeps it after the closing brace.

```ini
[*.cs]
csharp_new_line_before_while = true
```

```csharp
do { Tick(); } while (running);
```

### `csharp_new_line_between_query_expression_clauses`

Controls newlines between LINQ query clauses.

`true` puts each clause on a new line; `false` keeps clauses together when possible.

```ini
[*.cs]
csharp_new_line_between_query_expression_clauses = true
```

```csharp
var names = from user in users where user.Active select user.Name;
```

### `csharp_space_around_binary_operators`

Sets spacing around binary operators.

`before_and_after`: `a + b`; `before`: `a +b`; `after`: `a+ b`; `none`: `a+b`.

```ini
[*.cs]
csharp_space_around_binary_operators = before_and_after
```

```csharp
var total = left+right;
```

### `csharp_space_after_comma`

Controls spaces after commas.

`true`: `M(first, second)`; `false`: `M(first,second)`.

```ini
[*.cs]
csharp_space_after_comma = true
```

```csharp
M(first,second);
```

### `csharp_space_after_cast`

Controls spaces after cast parentheses.

`true`: `(int) value`; `false`: `(int)value`.

```ini
[*.cs]
csharp_space_after_cast = true
```

```csharp
var count = (int)value;
```

### `csharp_space_after_keywords_in_control_flow_statements`

Controls the space before `(` after control-flow keywords.

`true`: `if (ready)`; `false`: `if(ready)`.

```ini
[*.cs]
csharp_space_after_keywords_in_control_flow_statements = false
```

```csharp
if(ready) Run();
```

### `max_line_length`

Sets the width used by `wrapWhenNeeded`.

Default: `off` (`0`). Use a positive integer; a lower number wraps sooner. `off` disables width-triggered wrapping.

```ini
[*.cs]
max_line_length = 100
```

```csharp
var result = Calculate(first, second, third);
```

## See also

Project-level settings live in the [`.csformat` reference](./).
