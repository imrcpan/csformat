# Spacing

Boolean values `true` insert the named space and `false` remove it. Defaults: `spaceAfterComma`, `spaceAroundOperators`, `spaceAfterControlKeyword`, `spaceBeforeLineComment`, and `spaceAroundBlockComments` are `true`; `spaceAfterCast` and the three `spacesWithin...` settings are `false`. `binaryOperatorSpacing` is unset and falls back to `spaceAroundOperators`. When explicitly set, it takes precedence for binary operators.

## Parameters

### `format.spacing.spaceAfterComma`

Controls whitespace after commas.

`true`: `M(first, second)`. `false`: `M(first,second)`.

```jsonc
"spacing": { "spaceAfterComma": true }
```

```csharp
M(first,second);
```

### `format.spacing.spaceAroundOperators`

Sets the fallback spacing around operators.

`true`: `left + right`. `false`: `left+right`. An explicit `binaryOperatorSpacing` overrides this for binary operators.

```jsonc
"spacing": { "spaceAroundOperators": false }
```

```csharp
var total = left+right;
```

### `format.spacing.binaryOperatorSpacing`

Sets spacing around binary operators independently of other operators.

`beforeAndAfter` gives `a + b`; `before` gives `a +b`; `after` gives `a+ b`; `none` gives `a+b`. If omitted, `spaceAroundOperators` applies.

```jsonc
"spacing": { "binaryOperatorSpacing": "beforeAndAfter" }
```

```csharp
var total = left+right;
```

### `format.spacing.spaceAfterControlKeyword`

Controls the space before `(` after control-flow keywords.

`true`: `if (ready)`. `false`: `if(ready)`. Applies to supported control statements such as `if`, `for`, and `while`.

```jsonc
"spacing": { "spaceAfterControlKeyword": false }
```

```csharp
if(ready) Run();
```

### `format.spacing.spaceAfterCast`

Controls the space after a cast.

`true`: `(int) value`. `false`: `(int)value`.

```jsonc
"spacing": { "spaceAfterCast": true }
```

```csharp
var count = (int)value;
```

### `format.spacing.spaceBeforeLineComment`

Controls the space before a same-line `//` comment.

`true`: `Run(); // done`. `false`: `Run();// done`.

```jsonc
"spacing": { "spaceBeforeLineComment": false }
```

```csharp
Run();// done
```

### `format.spacing.spaceAroundBlockComments`

Controls spaces around same-line `/* ... */` comments.

`true`: `left /* note */ right`. `false`: `left/* note */right`.

```jsonc
"spacing": { "spaceAroundBlockComments": false }
```

```csharp
var result = left/* note */right;
```

### `format.spacing.spacesWithinParentheses`

Controls spaces just inside nonempty parentheses.

`true`: `M( value )`. `false`: `M(value)`.

```jsonc
"spacing": { "spacesWithinParentheses": true }
```

```csharp
M(value);
```

### `format.spacing.spacesWithinBrackets`

Controls spaces just inside non-attribute brackets.

`true`: `values[ index ]`. `false`: `values[index]`.

```jsonc
"spacing": { "spacesWithinBrackets": true }
```

```csharp
var value = values[index];
```

### `format.spacing.spacesWithinAttributes`

Controls spaces inside attribute brackets.

`true`: `[ Obsolete ]`. `false`: `[Obsolete]`.

```jsonc
"spacing": { "spacesWithinAttributes": true }
```

```csharp
[Obsolete] class C { }
```

### `format.spacing.spacesWithinGenericDelimiters`

Controls spaces just inside generic type and method delimiters.

`true`: `List< int >`. `false`: `List<int>`.

```jsonc
"spacing": { "spacesWithinGenericDelimiters": true }
```

```csharp
List<int> values = new();
```
