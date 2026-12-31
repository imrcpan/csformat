# Use config file

Create one project configuration file in the repository root or in a subdirectory. csformat searches from each source file’s directory toward its parents and applies parent files before child files. A directory may contain only one of `.csformat`, `.csformat.json`, `.csformat.toml`, or `.csformat.xml`. The JSONC, TOML, and XML examples use the same keys: [JSONC](https://github.com/imrcpan/csformat/blob/main/example/.jsonc.csformat), [TOML](https://github.com/imrcpan/csformat/blob/main/example/.toml.csformat), [XML](https://github.com/imrcpan/csformat/blob/main/example/.xml.csformat). csformat also reads a subset of [EditorConfig settings](./editorconfig).

Keys and enum values are case-insensitive. JSONC allows comments and trailing commas. Unknown keys produce warnings; `--strict-config` turns them into errors. Check a file with `csformat --check-config .csformat`.

## Project settings

### `$schema`

Points editor tooling at the JSON schema. csformat itself does not use this value.

Use the exact URL for editor completion and validation. Other URLs may fail schema validation.

```jsonc
"$schema": "https://csformat.dev/schema/v1.json"
```

```csharp
class C { }
```

### `version`

Selects the project configuration format. This key is required.

Only integer `1` is accepted; missing or other versions make the configuration invalid.

```jsonc
"version": 1
```

```csharp
class C { }
```

### `root`

Controls inheritance from parent project configuration files.

`true` stops searching above this directory. `false` (the default) keeps parent settings in the chain.

```jsonc
"root": true
```

```csharp
class C { }
```

### `baseStyle`

Selects the built-in starting style.

Only `default` is currently supported. Omit this key to use the same built-in style. Other names are invalid.

```jsonc
"baseStyle": "default"
```

```csharp
class C { }
```

### `files.include`

Limits project file discovery to matching glob patterns. Patterns are relative to this config file.

An empty or omitted list adds no include restriction. With patterns present, a file must match at least one.

```jsonc
"files": { "include": ["src/**/*.cs"] }
```

```csharp
class C { }
```

### `files.exclude`

Removes matching paths from the selected files.

Omit or use an empty list to exclude nothing. An excluded path stays excluded even if it matches `files.include`.

```jsonc
"files": { "exclude": ["**/obj/**", "**/bin/**"] }
```

```csharp
class C { }
```

### `overrides[].include`

Selects paths for one override entry. Each override needs at least one pattern and a `format.enabled` value.

Patterns are relative to the config file. Entries are checked in order; a later matching entry can change the enabled state again.

```jsonc
"overrides": [{ "include": ["**/*.g.cs"], "format": { "enabled": false } }]
```

```csharp
class Generated { }
```

### `overrides[].format.enabled`

Enables or skips formatting for files matched by its override.

`false` skips formatting for matches; `true` formats them. Put a later `true` override after a broader skip rule to re-enable selected files.

```jsonc
"format": { "enabled": false }
```

```csharp
class Generated { }
```

## Wrapping widths

Set `format.wrapping.widths.<category>` to a positive integer to override the
line width for that wrapping category. Categories without an override use
the global `format.lineWidth`. Parameter checks include the declaration text
and its leading indentation. Tabs use `format.indentation.tabWidth`.

For example, wrap declaration parameters when their line exceeds 50 columns,
while keeping the global width at 80 columns:

```jsonc
{
  "version": 1,
  "format": {
    "lineWidth": 80,
    "wrapping": {
      "parameters": "wrapWhenNeeded",
      "widths": {
        "parameters": 50,
      },
    },
  },
}
```
