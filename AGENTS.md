
# AGENTS.md

Rules for anyone who changes this repository.

## 0. Top Rules

You MUST follow the rules in this file. Make sure again before commit and push.

Explicit user instructions take precedence over this file. If you believe a
conflict is significant, you may ask the user to confirm. However, the user's
explicit instructions should ultimately be treated as an exception that
overrides the contents of this file.

## 1. Commits

### One commit, one thing

- A commit does one thing, and its subject says it without "and" or a list of
  features. If the subject needs a comma or an "and" to be true, split it.
- Keep the kinds of change apart. These are never in one commit:
  - a mechanical change (a reformat, a rename, moving files, removing unused
    code) and a change of behavior;
  - a refactor, a new feature and a bug fix;
  - a change of a rule or a tool and the files that change because of it.
- When a new rule makes old code fail, the order is: first the commit that
  fixes the old code (it passes the checks of the old rule), then the commit
  that adds the rule (it passes its own check). Each commit passes the checks
  by itself.
- A change goes in with its tests and its documentation, in the same commit.
  A test or a note for something committed before is a commit of its own.
- Do not mix in what was not asked for: no drive-by fixes, no unrelated
  formatting. Note it and make a separate commit.
- Stage by path (`git add <paths>`), never `git add -A` or `git add .`, and
  read `git status` and `git diff --cached` before committing. Files that are
  made by tools or machines (build output, logs, scratch) are not committed.

### The message

The style is the GNU one: a short subject, a blank line, and a body that tells
what changed and why.

- Subject: `<area>: <summary>`.
  - `<area>` is the part of the repository that changes, in lower case
    (`core`, `web`, `docs`, `i18n`, ...).
  - The summary starts with a lower-case letter, has no full stop at the end,
    and says what the commit does, in 72 characters or fewer in all.
  - Say the thing itself ("copy the pixels of a video frame outside the lock"),
    not the activity ("fix bug", "update code", "changes").
- Body: after a blank line, wrapped at 72 characters. Say
  - what was wrong or missing, and what the commit does about it;
  - why it is done this way, when another way looks as likely;
  - what is left out or not known, when that matters (a limit, something not
    measured, something not run on a real device).
    Say only what is true: what was measured, run or read. Do not describe how
    the code works line by line; the diff does that.
- NOTICE: MUST wrapped at 72 characters, make sure your commit message
  follows the rules in AGENTS.md before push.
- A commit that only repeats its subject in the body may leave the body out.
- DO NOT add Co-Authored-By to commits.
- English only. No emoji, no issue numbers or tickets in the subject, no
  "WIP", "misc" or "fix review comments".

Example:

```
avalonia: copy the pixels of a video frame outside the lock

VideoOutput held its lock while the screen copied a whole frame, so
libvlc waited to draw the next one. It now has three buffers (the one
being drawn, the last drawn, the one being copied) and only swaps them
under the lock; the copy is outside it.
```

### Before and after committing

You MUST follow this rules unless get user's explicitly authorized
exceptions in "0. Top Rules".

- MUST ALWATS run code style format before commit. 
- Commit when you are asked to, or when the task you are running says to. A
  new convention or rule document is shown to its owner before it is
  committed.
- MUST run full tests before commit. Make sure all the tests can pass.

## 2. Language

Everything written in the repository is in English: code, identifiers,
comments, documentation, test names, commit messages and the texts of errors
and logs.

The one exception is the translations themselves: the values in i18n
are in the language of the file. The keys are English.

## 3. C# Syntax

This rule applies to the C# part.

Do not use `is {}` or `is not {}`; use `some == null` and `some != null`
instead. Explicit is better than implicit. You should use `==` to compare
equality. If you need to compare reference equality, you should also use
`==` to express it clearly instead of using `is`.

Avoid overuse of pattern matching; however, well-applied pattern matching
is encouraged. For instance, using it in a construct like `return some
switch {}` is explicitly encouraged, as it enhances readability
in such scenarios.

## 4. Naming

Use semantic yet as simple as possible naming.

For example:

- You should always use "init" instead of "initialize".
- You should always use "connString" instead of "connectionString".
- You should always use "cancel" instead of "cancellation".
- You should always use "valid" instead of "validate".
- You can usually use "conn" instead of "connection".
- You can usually use "cancel" instead of "cancellationToken".

These are just examples, the scope is not limited to these specific
cases. This style should be applied to the entire project.

## 5. AOT Compliance

This project is fully AOT-compiled. The following are strictly prohibited:

- Any method that bypasses AOT compilation
- Runtime reflection of any kind
- Namespace-based reflection symbol preservation directives
- Dynamic code generation at runtime

All code must be statically analyzable and AOT-compatible.

## 6. Project File Structure

All `.csproj` files must explicitly include the following properties in the
first `<PropertyGroup>`, in this exact order:

```xml
<Project Sdk="Microsoft.NET.Sdk">

    <PropertyGroup>
        <RootNamespace></RootNamespace>
        <TargetFramework></TargetFramework>
        <LangVersion></LangVersion>
        <OutputType></OutputType>
        <Nullable></Nullable>
        <IsAotCompatible></IsAotCompatible>
        <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
        <!-- other properties below -->
    </PropertyGroup>

    <!-- other elements -->

</Project>
```

Additional properties may follow after `EnableTrimAnalyzer`.

`PublishAot` is set only for the `Release` configuration
(`<PropertyGroup Condition="'$(Configuration)' == 'Release'">`).
Debug builds and runs use the JIT, so that development stays fast.
Code still has to be AOT-compatible: `IsAotCompatible` and `EnableTrimAnalyzer`
report any violation in every configuration.
