# Braces

Each parameter accepts `preserve`, `sameLine`, or `nextLine`. `preserve` leaves the source brace line unchanged; `sameLine` puts it beside its header; `nextLine` starts it below. The first eight settings default to `nextLine`; the last three inherit `controlBlocks` when omitted.

## Parameters

### `format.braces.types`

Controls brace placement for type declarations.

```jsonc
"braces": { "types": "sameLine" }
```

```csharp
class C { }
```

### `format.braces.methods`

Controls brace placement for methods and local functions.

```jsonc
"braces": { "methods": "sameLine" }
```

```csharp
void M() { }
```

### `format.braces.accessors`

Controls brace placement for property and event accessors.

```jsonc
"braces": { "accessors": "sameLine" }
```

```csharp
int Value { get; set; }
```

### `format.braces.controlBlocks`

Controls brace placement for general control blocks and fallback for the specialized control settings.

```jsonc
"braces": { "controlBlocks": "sameLine" }
```

```csharp
if (ready) { Run(); }
```

### `format.braces.initializers`

Controls brace placement for object, array, collection, and anonymous-type initializers.

```jsonc
"braces": { "initializers": "sameLine" }
```

```csharp
var item = new Item { Value = 1 };
```

### `format.braces.namespaces`

Controls brace placement for namespace declarations.

```jsonc
"braces": { "namespaces": "sameLine" }
```

```csharp
namespace Demo { }
```

### `format.braces.lambdas`

Controls brace placement for block-bodied lambdas.

```jsonc
"braces": { "lambdas": "sameLine" }
```

```csharp
Action run = () => { Work(); };
```

### `format.braces.anonymousMethods`

Controls brace placement for anonymous methods.

```jsonc
"braces": { "anonymousMethods": "sameLine" }
```

```csharp
Action run = delegate { Work(); };
```

### `format.braces.ifStatements`

Controls brace placement for if and else statement braces. Omitted values use `controlBlocks`.

```jsonc
"braces": { "ifStatements": "sameLine" }
```

```csharp
if (ready) { Run(); }
```

### `format.braces.loops`

Controls brace placement for for, foreach, while, and do statement braces. Omitted values use `controlBlocks`.

```jsonc
"braces": { "loops": "sameLine" }
```

```csharp
while (ready) { Run(); }
```

### `format.braces.switchStatements`

Controls brace placement for switch statement braces. Omitted values use `controlBlocks`.

```jsonc
"braces": { "switchStatements": "sameLine" }
```

```csharp
switch (value) { case 1: break; }
```
