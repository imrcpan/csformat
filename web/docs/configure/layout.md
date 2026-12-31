# Layout and blocks

Omitted settings keep their inherited or built-in value. Numeric sizes must be integers. `format.lineWidth` must be greater than zero when written; the internal default `0` means width-based wrapping is off.

## Indentation and lines

### `format.indentation.style`

Chooses the indentation character. Default: `space`.

`space` emits spaces; `tab` emits tabs.

```jsonc
"indentation": { "style": "space" }
```

```csharp
class C
{
    void M()
    {
    }
}
```

### `format.indentation.size`

Sets the number of spaces in one indentation step. Default: `4`.

Use a positive integer. `2` indents each nested block by two spaces; `4` uses four. This value does not change emitted tab characters when style is `tab`.

```jsonc
"indentation": { "style": "space", "size": 2 }
```

```csharp
class C
{
  void M()
  {
  }
}
```

### `format.indentation.tabWidth`

Sets the number of columns represented by one tab, including line-width measurement. Default: `4`.

Use a positive integer. A tab counts as 8 columns here; `4` counts it as 4.

```jsonc
"indentation": { "style": "tab", "tabWidth": 8 }
```

```csharp
class C
{
	void M()
	{
	}
}
```

### `format.indentation.assignmentContinuation`

Sets the continuation indentation for a right-hand side that starts on a new line and for an assignment operator moved to a continuation line. When omitted, the formatter keeps its existing layout; an explicit `0` adds no indentation level. With a four-space indent, `1` adds four spaces and `2` adds eight. `format.wrapping.assignmentBreakPreference: "preserveLeft"` changes only the preferred break location; it does not change this indentation amount. If no valid nested wrapping can keep `=` with the left-hand side, the normal assignment continuation remains unchanged.

```jsonc
"indentation": { "assignmentContinuation": 1 }
```

```csharp
string json =
    JsonSerializer.Serialize(request, JsonSerializerOptions.Web);
```

Structural continuations such as a wrapped declaration name, field identifier,
or list item after a line-broken separator use one additional indentation level.
They do not use `assignmentContinuation`; that setting remains specific to
assignment right-hand sides and moved assignment operators.

### `format.lineEnding`

Chooses the newline sequence. Default: `preserve`.

`preserve` follows the source file’s line endings; `lf` writes `\n`; `crlf` writes `\r\n`.

```jsonc
"lineEnding": "crlf"
```

```csharp
class C
{
}
```

### `format.lineWidth`

Sets the target width used by `wrapWhenNeeded`. Default: `0` (width-triggered wrapping is disabled).

Write a positive integer such as `80` or `120`. A lower width wraps sooner; a higher width wraps later. Without an inherited value, omitting it leaves width-triggered wrapping off; set `max_line_length = off` in EditorConfig to disable it explicitly. Explicit `0` is invalid in `.csformat`.

```jsonc
"lineWidth": 80
```

```csharp
var result = Calculate(first, second, third);
```

### `format.blankLinePolicy`

Controls authored blank lines between sibling statements, switch sections, and declarations. Set it to `preserveAtMostOne` to preserve one blank line when the input contains one or more, collapse repeated blank lines to one, and leave adjacent lines without an authored blank line adjacent. The same boundary rules apply when comments occur between the siblings. XML documentation comments stay attached to their declaration, so member spacing remains before the documentation rather than between it and the declaration. Default: unset (existing whitespace behavior).

A positive `format.blankLinesBetweenMembers` value takes precedence at member boundaries and inserts exactly that many blank lines, regardless of input spacing. A value of `0` does not override this policy.

```jsonc
"blankLinePolicy": "preserveAtMostOne"
```

### `format.blankLinesBetweenMembers`

Sets the number of blank lines inserted between members at a member boundary. Default: `0`.

`1` inserts one blank line; `2` inserts two. `0` disables this extra boundary rule and leaves spacing to normal whitespace formatting.

```jsonc
"blankLinesBetweenMembers": 2
```

```csharp
class C
{
    void First() { }


    void Second() { }
}
```

### `format.finalNewline`

Controls whether the file ends with a newline. Default: `true`.

`true` adds one when missing; `false` removes trailing newline characters.

```jsonc
"finalNewline": false
```

```csharp
class C { }
```

### `format.newLines.beforeElse`

Controls whether `else` starts on a new line. Default: `true`.

`true`: `}\nelse`. `false`: `} else` for braced `if` bodies. An unbraced `if` body always puts `else` on the next line, regardless of this setting. These placement settings still apply when an inline block comment appears before `else`, `catch`, `finally`, or the `while` in a `do`/`while` statement.

```jsonc
"newLines": { "beforeElse": false }
```

```csharp
if (ready)
{
    Start();
} else
{
    Stop();
}
```

### `format.newLines.beforeCatch`

Controls whether `catch` starts on a new line after a try block. Default: `true`.

`true` puts `catch` below `}`; `false` keeps it after `} catch`.

```jsonc
"newLines": { "beforeCatch": false }
```

```csharp
try { Run(); } catch (Exception) { Recover(); }
```

### `format.newLines.beforeFinally`

Controls whether `finally` starts on a new line. Default: `true`.

`true` puts `finally` below `}`; `false` keeps it after `} finally`.

```jsonc
"newLines": { "beforeFinally": false }
```

```csharp
try { Run(); } finally { Close(); }
```

### `format.newLines.beforeWhile`

Controls `while` placement in a `do`/`while` statement. Default: unset (preserve existing placement).

`true` starts `while` on the next line; `false` keeps it after the closing brace. Omitted values leave the existing placement to normal formatting.

```jsonc
"newLines": { "beforeWhile": true }
```

```csharp
do { Tick(); } while (running);
```

### `format.newLines.betweenQueryClauses`

Controls line breaks between LINQ query clauses. Default: `true`.

`true` places each clause on a new line; `false` keeps clauses together when possible.

```jsonc
"newLines": { "betweenQueryClauses": true }
```

```csharp
var names = from user in users where user.Active select user.Name;
```

## Blocks

### `format.blocks.simpleBlocks`

Controls blocks with no more than one simple statement. Default: `preserve`.

`singleLine` places a simple block on one line; `multiLine` expands it; `preserve` leaves its existing single-line or multi-line layout unchanged.

```jsonc
"blocks": { "simpleBlocks": "multiLine" }
```

```csharp
void M() { return; }
```

### `format.blocks.simpleEmbeddedStatements`

Controls placement of a single statement without braces. Default: `preserve`.

`preserve` keeps the existing placement; `sameLine` puts the statement after the condition; `nextLine` moves it below.

```jsonc
"blocks": { "simpleEmbeddedStatements": "nextLine" }
```

```csharp
if (ready) Start();
```
