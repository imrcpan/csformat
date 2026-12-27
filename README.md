
# csformat

[![NuGet](https://img.shields.io/nuget/v/csformat.svg)](https://www.nuget.org/packages/csformat)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

A high performance, highly flexible CLI formatter for C#.

GitHub: [https://github.com/imrcpan/csformat](https://github.com/imrcpan/csformat)

NuGet: [https://www.nuget.org/packages/csformat](https://www.nuget.org/packages/csformat)

Docs: [https://imrcpan.com/csformat](https://imrcpan.com/csformat)

## Why csformat

### Highly flexible:

csformat providers a wide range of style settings. It is far more flexible than `dotnet format`, with a great many style customization parameters. You can customize every single detail, much like you can with clang-format.

### High performance:

csformat is designed for high performance. JetBrains cleanupcode cli also flexible, but it is far slower than ours.

For example, in a project with 295 `.cs` files:

| Tool | Time Usage | Command |
|---|---|---|
| cleanupcode | 34.4s | time dotnet jb cleanupcode XXX.slnx --profile='Built-in: Reformat Code' --no-build |
| csformat | 0.234s | time csformat -j1 |
| csformat | 0.135s | time csformat -j4 |

### Clear format conventions

All rules are written clearly in `.csformat`. Suitable for production.

## Usage

Install:

```sh
dotnet tool install -g csformat
```

Run format:

```sh
csformat
```

To apply your own style, place `.csformat` in the root dir of the repo.

Such as:

```
.git
.csformat
YourProject.slnx
YourProject.Example/Example.cs
```

## The rule file

`.csformat` is the rule file. Three formats are supported: `jsonc`, `toml`, `xml`. All of which are treated as first-class citizens.

See examples at `example/`:

| Formet | Example File |
|------|----------|
| jsonc | [`example/.jsonc.csformat`](example/.jsonc.csformat) |
| toml | [`example/.toml.csformat`](example/.toml.csformat) |
| xml | [`example/.xml.csformat`](example/.xml.csformat) |

See docs for all arguments in the rule file: [https://imrcpan.com/csformat](https://imrcpan.com/csformat)

## License

[MIT](LICENSE)
