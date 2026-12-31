# Wrapping

Wrapping style settings accept `preserve`, `onePerLine`, or `wrapWhenNeeded`. `preserve` keeps source line breaks; `onePerLine` forces breaks at the syntax boundaries named below; `wrapWhenNeeded` breaks only after the expression exceeds its effective width. A category width is capped by `format.lineWidth`. The assignment-specific `assignmentBreakPreference` setting is an enum described below. Set `format.lineWidth` to a positive integer to enable width-based wrapping.

## Control statement headers

Use `format.wrapping.controlHeaders` to configure parenthesized control headers independently. Supported keys are `if`, `for`, `foreach`, `while`, `doWhile`, `switch`, `catch`, `using`, `lock`, and `fixed`. Both foreach statement forms use `foreach`. An unset key preserves the source's wrapping and uses one normal indentation unit for existing line breaks.

Each entry accepts `style`, `alignment`, and `indentation`. `style` uses the standard wrapping values. `onePerLine` breaks after the opening parenthesis and before binary or pattern operators in the condition; `for` also breaks at clause semicolons, and `foreach` breaks before `in`. `wrapWhenNeeded` uses `format.lineWidth`.

`alignment` accepts `indent`, `beforeOpenParen`, or `afterOpenParen`. The parenthesis modes align continuation lines with the opening parenthesis column or the column immediately after it. With `indent`, `indentation` controls extra indentation units from the containing block; it accepts `0`, `1`, or `2` and defaults to `1`.

```jsonc
"wrapping": {
  "controlHeaders": {
    "if": { "style": "wrapWhenNeeded", "alignment": "indent", "indentation": 1 },
    "for": { "style": "onePerLine", "alignment": "afterOpenParen" },
    "foreach": { "style": "onePerLine", "alignment": "beforeOpenParen" }
  }
}
```

TOML and XML use the same setting names:

```toml
[format.wrapping.controlHeaders.if]
style = "wrapWhenNeeded"
alignment = "indent"
indentation = 1

[format.wrapping.controlHeaders.for]
style = "onePerLine"
alignment = "afterOpenParen"
```

```xml
<wrapping>
  <controlHeaders>
    <if><style>wrapWhenNeeded</style><alignment>indent</alignment><indentation>1</indentation></if>
    <for><style>onePerLine</style><alignment>afterOpenParen</alignment></for>
  </controlHeaders>
</wrapping>
```

## Closing delimiters

Use `format.wrapping.closingDelimiters` to place a wrapped list's closing delimiter. Each delimited category can be set independently:

- `nextLine` places the closer on its own line.
- `sameLine` places it after the final item, even when the items span lines.
- `preserve` keeps whether the input closer was on the final item line or a separate line.

When a category has no setting, csformat keeps its existing placement behavior. Empty lists have no final item line to attach to and are not moved by this setting.

`parameters` and `arguments` are independent. For example:

```jsonc
"wrapping": {
  "parameters": "wrapWhenNeeded",
  "arguments": "wrapWhenNeeded",
  "closingDelimiters": {
    "parameters": "nextLine",
    "arguments": "sameLine",
    "collectionExpressions": "preserve"
  }
}
```

An individual list can override its category setting with a zero-based index among lists of that category in the source file. The override wins over `closingDelimiters`:

```jsonc
"closingDelimiterOverrides": [
  { "category": "parameters", "index": 1, "placement": "sameLine" }
]
```

The same override can be written in TOML or XML:

```toml
[format.wrapping]
closingDelimiterOverrides = [{ category = "parameters", index = 1, placement = "sameLine" }]
```

```xml
<wrapping>
  <closingDelimiterOverrides>
    <override>
      <category>parameters</category>
      <index>1</index>
      <placement>sameLine</placement>
    </override>
  </closingDelimiterOverrides>
</wrapping>
```

Supported categories with closing delimiters include arguments, element arguments, parameters, attribute arguments and lists, type arguments and parameters, function pointers, tuples, object and collection initializers, collection expressions, `with` expressions, patterns, and switch expressions.

## Parameters

### `format.wrapping.arguments`

Controls arguments in method and constructor calls. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each argument on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "arguments": "onePerLine" }
```

```csharp
var result = Calculate(first, second, third);
```

### `format.wrapping.elementArguments`

Controls arguments in element access or indexers. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each element argument on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "elementArguments": "onePerLine" }
```

```csharp
var value = matrix[row, column, depth];
```

### `format.wrapping.parameters`

Controls method, constructor, delegate, and lambda parameter lists. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each parameter on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "parameters": "onePerLine" }
```

```csharp
void Map(int first, string second, bool third) { }
```

### `format.wrapping.baseTypes`

Controls base classes and implemented interfaces. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each base type on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "baseTypes": "onePerLine" }
```

```csharp
class Worker : BaseWorker, IDisposable, IAsyncDisposable { }
```

### `format.wrapping.attributeArguments`

Controls arguments inside one attribute. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each attribute argument on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "attributeArguments": "onePerLine" }
```

```csharp
[Range(1, 100, MinimumIsExclusive = true)] class C { }
```

### `format.wrapping.attributeLists`

Controls consecutive attribute lists. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each attribute list on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "attributeLists": "onePerLine" }
```

```csharp
[Serializable][Obsolete] class C { }
```

### `format.wrapping.typeArguments`

Controls generic type and method arguments. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each type argument on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "typeArguments": "onePerLine" }
```

```csharp
Dictionary<string, List<int>> values;
```

### `format.wrapping.functionPointerParameters`

Controls function-pointer parameter and return types. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each function-pointer component on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "functionPointerParameters": "onePerLine" }
```

```csharp
unsafe class C { delegate*<int, string, bool> callback; }
```

### `format.wrapping.typeParameters`

Controls generic type and method parameter lists. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each type parameter on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "typeParameters": "onePerLine" }
```

```csharp
class Cache<TKey, TValue, TStore> { }
```

### `format.wrapping.typeConstraints`

Controls where clauses on generic parameters. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each constraint on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "typeConstraints": "onePerLine" }
```

```csharp
class Cache<T> where T : class, IDisposable, new() { }
```

### `format.wrapping.tupleExpressions`

Controls elements of tuple expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each tuple element on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "tupleExpressions": "onePerLine" }
```

```csharp
var item = (id, name, isActive);
```

### `format.wrapping.tupleTypes`

Controls elements of tuple types. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each tuple type element on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "tupleTypes": "onePerLine" }
```

```csharp
(int Id, string Name, bool Active) item;
```

### `format.wrapping.objectInitializer`

Controls members in object initializers. Built-in default: `onePerLine`.

“preserve” keeps existing line breaks; “onePerLine” places each initializer member on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "objectInitializer": "onePerLine" }
```

```csharp
var item = new Item { Id = id, Name = name, Active = true };
```

### `format.wrapping.anonymousObjectInitializer`

Controls members in anonymous object initializers. Built-in default: `onePerLine`.

“preserve” keeps existing line breaks; “onePerLine” places each initializer member on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "anonymousObjectInitializer": "onePerLine" }
```

```csharp
var item = new { Id = id, Name = name, Active = true };
```

### `format.wrapping.arrayInitializer`

Controls elements in array initializers. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each array element on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "arrayInitializer": "onePerLine" }
```

```csharp
int[] values = new[] { 1, 2, 3, 4 };
```

### `format.wrapping.enumMembers`

Controls members inside enum declarations. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each enum member on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "enumMembers": "onePerLine" }
```

```csharp
enum State { Ready, Running, Stopped }
```

### `format.wrapping.collectionInitializer`

Controls elements in collection initializers. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each collection element on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "collectionInitializer": "onePerLine" }
```

```csharp
var values = new List<int> { 1, 2, 3, 4 };
```

### `format.wrapping.collectionExpressions`

Controls elements in C# collection expressions. Inherits `collectionInitializer`; its built-in default is `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each collection element on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "collectionExpressions": "onePerLine" }
```

```csharp
int[] values = [1, 2, 3, 4];
```

### `format.wrapping.fluentCalls`

Controls calls in a fluent member-access chain. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each chained call on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "fluentCalls": "onePerLine" }
```

```csharp
var result = source.Where(IsValid).Select(Map).ToArray();
```

### `format.wrapping.conditionalAccessCalls`

Controls invocations in a conditional-access chain. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each conditional-access call on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "conditionalAccessCalls": "onePerLine" }
```

```csharp
var name = user?.GetProfile()?.GetDisplayName();
```

### `format.wrapping.binaryExpressions`

Controls binary operators in expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each binary-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "binaryExpressions": "onePerLine" }
```

```csharp
var valid = ready && enabled || overrideAllowed;
```

### `format.wrapping.patterns`

Controls and/or pattern combinators. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each pattern segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "patterns": "onePerLine" }
```

```csharp
if (value is > 0 and < 100 or 999) { }
```

### `format.wrapping.propertyPatterns`

Controls subpatterns inside a property pattern. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each property subpattern on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "propertyPatterns": "onePerLine" }
```

```csharp
if (user is { Name: "Ada", Age: >= 21, Active: true }) { }
```

### `format.wrapping.listPatterns`

Controls elements inside a list pattern. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each list-pattern element on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "listPatterns": "onePerLine" }
```

```csharp
if (values is [1, 2, .., 9]) { }
```

### `format.wrapping.positionalPatterns`

Controls elements inside a positional pattern. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each positional subpattern on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "positionalPatterns": "onePerLine" }
```

```csharp
if (point is (0, var y, > 0)) { }
```

### `format.wrapping.rangeExpressions`

Controls range operators and their operands. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each range boundary on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "rangeExpressions": "onePerLine" }
```

```csharp
var middle = values[1..^1];
```

### `format.wrapping.parenthesizedExpressions`

Controls line breaks just inside the parentheses of a parenthesized expression. Built-in default: `preserve`.

“preserve” keeps existing breaks; “onePerLine” puts the whole inner expression on a continuation line between the parentheses; “wrapWhenNeeded” does this only when the full parenthesized expression exceeds `format.lineWidth`. It does not split operators inside the expression.

```jsonc
"wrapping": { "parenthesizedExpressions": "onePerLine" }
```

```csharp
var result = (first + second + third);
```

### `format.wrapping.lambdaBodies`

Controls expression bodies of lambdas. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each lambda-body segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "lambdaBodies": "onePerLine" }
```

```csharp
Func<int, int> doubleValue = value => value * 2 + offset;
```

### `format.wrapping.expressionBodies`

Controls expression-bodied members after =>. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each expression-body segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "expressionBodies": "onePerLine" }
```

```csharp
int Sum(int first, int second) => first + second + offset;
```

### `format.wrapping.castExpressions`

Controls the operand following a cast. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each cast operand on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "castExpressions": "onePerLine" }
```

```csharp
var item = (TargetType)CreateItem();
```

### `format.wrapping.awaitExpressions`

Controls the operand following await. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each await operand on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "awaitExpressions": "onePerLine" }
```

```csharp
var item = await LoadItemAsync().ConfigureAwait(false);
```

### `format.wrapping.prefixUnaryExpressions`

Controls operands of prefix unary operators. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each unary-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "prefixUnaryExpressions": "onePerLine" }
```

```csharp
var valid = !disabled && -offset < limit;
```

### `format.wrapping.prefixKeywordExpressions`

Controls nameof, typeof, and sizeof expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each prefix-keyword expression on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "prefixKeywordExpressions": "onePerLine" }
```

```csharp
var typeName = nameof(GenericType<,>);
```

### `format.wrapping.throwExpressions`

Controls operands of throw expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each throw operand on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "throwExpressions": "onePerLine" }
```

```csharp
var item = value ?? throw new InvalidOperationException(message);
```

### `format.wrapping.newExpressions`

Controls object-creation expressions beginning with new. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each creation-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "newExpressions": "onePerLine" }
```

```csharp
var item = new Item(first, second, third);
```

### `format.wrapping.stackAllocExpressions`

Controls the break after the `stackalloc` keyword in a stackalloc expression. Built-in default: `preserve`.

“preserve” keeps existing breaks; “onePerLine” puts the continuation after the `stackalloc` keyword on a new line; “wrapWhenNeeded” does this only when the full expression exceeds `format.lineWidth`. For a stackalloc array initializer, its elements use `arrayInitializer`.

```jsonc
"wrapping": { "stackAllocExpressions": "onePerLine" }
```

```csharp
Span<int> values = stackalloc int[] { 1, 2, 3 };
```

### `format.wrapping.defaultExpressions`

Controls default expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each default-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "defaultExpressions": "onePerLine" }
```

```csharp
var value = default(SomeType);
```

### `format.wrapping.checkedExpressions`

Controls checked expressions and their operands. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each checked-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "checkedExpressions": "onePerLine" }
```

```csharp
var total = checked(first + second + offset);
```

### `format.wrapping.withExpressions`

Controls the break after the `with` keyword in a with expression. Built-in default: `preserve`.

“preserve” keeps existing breaks; “onePerLine” puts the expression body on a new line after `with`; “wrapWhenNeeded” does this only when the full expression exceeds `format.lineWidth`. Initializer members are controlled by `objectInitializer`.

```jsonc
"wrapping": { "withExpressions": "onePerLine" }
```

```csharp
var updated = item with { Name = name, Active = true };
```

### `format.wrapping.asExpressions`

Controls as operators and their right-hand type. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each as-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "asExpressions": "onePerLine" }
```

```csharp
var stream = value as FileStream;
```

### `format.wrapping.isExpressions`

Controls is operators and their right-hand pattern. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each is-expression segment on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "isExpressions": "onePerLine" }
```

```csharp
var valid = value is string text;
```

### `format.wrapping.conditionalExpressions`

Controls condition, true branch, and false branch of ?:. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each conditional-expression branch on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "conditionalExpressions": "onePerLine" }
```

```csharp
var label = active ? enabledName : disabledName;
```

### `format.wrapping.switchExpressions`

Controls arms in switch expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each switch arm on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "switchExpressions": "onePerLine" }
```

```csharp
var label = state switch { State.Ready => "ready", State.Stopped => "stopped", _ => "other" };
```

### `format.wrapping.assignments`

Controls assignment operator and right-hand expression. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each assignment segment on its own line; “wrapWhenNeeded” moves the assignment operator only when the assignment exceeds its effective width (`widths.assignments`, capped by `format.lineWidth`).

```jsonc
"wrapping": {
  "assignments": "wrapWhenNeeded",
  "assignmentBreakPreference": "preserveLeft"
}
```

With `assignmentBreakPreference: "default"` (the built-in default), assignment
wrapping keeps its existing behavior. `preserveLeft` applies only to assignment
expressions: when an assignment exceeds its effective width, the formatter
considers nested argument lists, parenthesized expressions, and binary
expressions while keeping `=` with the left-hand side. It chooses a valid
layout with the fewest added lines; ties prefer arguments, then parenthesized
expressions, then binary expressions. Every resulting assignment line,
including a suffix after the nested expression, must fit the smaller of the
assignment width and `format.lineWidth`; nested lines must also fit their own
category width. If no candidate satisfies those limits, the formatter falls
back to the normal assignment break. Inline comments are kept when the
existing comment placement can fit the candidate; a comment that prevents a
safe break causes fallback. A token wider than the applicable width cannot be
split and may remain over width. The setting does not change
`assignmentContinuation`; nested syntax keeps its own continuation rules, and
that option retains its existing assignment-continuation meaning.

```csharp
this.agentId = AgentIdentity.Require(
    agentId,
    nameof(agentId)
);
```

The same setting names and values work in JSONC, TOML, and XML configurations.

### `format.wrapping.queryClauses`

Controls clauses in LINQ query expressions. Built-in default: `preserve`.

“preserve” keeps existing line breaks; “onePerLine” places each query clause on its own line; “wrapWhenNeeded” breaks only when the expression exceeds `format.lineWidth`.

```jsonc
"wrapping": { "queryClauses": "onePerLine" }
```

```csharp
var names = from user in users where user.Active select user.Name;
```
