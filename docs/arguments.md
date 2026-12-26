# Command-line arguments

After installing the NuGet tool, run the `csformat` command:

```sh
csformat [options] [file-or-directory ...]
```

With no paths, csformat formats the current directory recursively. Use `-f` to process only the listed files. Options that take values require a space before the value, except compact worker counts such as `-j8`.

| Argument | Description |
| --- | --- |
| `-h`, `--help` | Show usage. |
| `-v`, `--version` | Show the version. |
| `-f`, `--file <path> [...]` | Format only the listed files. |
| `--stdin` | Read C# from standard input and write the result to standard output. |
| `--stdin-filename <path>` | Set the file path used for stdin config lookup. |
| `--check` | Check files without writing changes; exit 2 if formatting is needed. |
| `--check-only` | Check files without writing changes. |
| `--check-pass` | With `--check-only`, exit 1 when changes are needed. |
| `--diff` | Print a unified diff without writing changes. |
| `-q`, `--quiet` | Hide per-file `Pass` lines. |
| `--verbose` | Print a processing summary to standard error. |
| `-j <count>`, `-j<count>`, `--jobs <count>` | Set worker count (default: 4). |
| `-c`, `--config <path>` | Use this config file. |
| `--no-config` | Disable config file loading. |
| `--strict-config` | Treat config warnings as errors. |
| `--check-config [<path>]` | Check the selected config file, or discover the workspace config. |
| `--validate-config` | Validate config files used by the selected source files. |
| `--explain-config` | Show the effective config for selected files. |
| `--list-files` | List selected files without formatting them. |
| `--include <glob>`, `--exclude <glob>` | Filter workspace files. May be repeated. |
| `--include-generated` | Include generated C# files in workspace mode. |
| `--line-width <columns>` | Override the maximum line width. |
| `--indent-size <columns>` | Override indentation size. |
| `--indent-style <space\|tab>` | Override indentation style. |
| `--final-newline`, `--no-final-newline` | Require or remove the final newline. |
| `--line-ending <preserve\|lf\|crlf>` | Set the output line ending. |

Examples:

```sh
csformat
csformat -f src/Program.cs src/Other.cs
csformat --check src
csformat -j8 --quiet
```
