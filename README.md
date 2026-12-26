
# csformat

csformat is a high-performance, highly flexible CLI tool for formatting C# code.

## Why csformat

### Highly flexible:

csformat providers a wide range of style settings. You can customize every single detail, much like you can with clang-format.

### High performance:

### Clear format conventions

All rules are written clearly in `.csformat`. Suitable for production.

## Usage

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

## License

[MIT](LICENSE)
