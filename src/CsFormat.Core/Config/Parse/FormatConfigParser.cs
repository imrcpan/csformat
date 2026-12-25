using System.Text.Json;
using CsFormat.Core.Format;

namespace CsFormat.Core.Config.Parse;

public sealed record FormatConfigResult(FormatOptions? Options, string? Error)
{
    public bool IsValid => Options != null;
}

public static class FormatConfigParser
{
    public static FormatConfigResult Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(
                text,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                    MaxDepth = 32
                });
        }
        catch (JsonException exception)
        {
            return new FormatConfigResult(null, exception.Message);
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Invalid("The configuration root must be an object.");
            }

            if (!root.TryGetProperty("version", out JsonElement version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out int versionNumber)
                || versionNumber != 1)
            {
                return Invalid("The configuration must specify version 1.");
            }

            string? rootError = CheckProperties(root, "$schema", "version", "baseStyle", "format");
            if (rootError != null)
            {
                return Invalid(rootError);
            }

            if (root.TryGetProperty("baseStyle", out JsonElement baseStyle)
                && (baseStyle.ValueKind != JsonValueKind.String || baseStyle.GetString() != "default"))
            {
                return Invalid("Only the default baseStyle is currently supported.");
            }

            FormatOptions options = new();
            if (!root.TryGetProperty("format", out JsonElement format))
            {
                return new FormatConfigResult(options, null);
            }

            if (format.ValueKind != JsonValueKind.Object)
            {
                return Invalid("The format setting must be an object.");
            }

            string? formatError = CheckProperties(format, "indentation", "lineEnding", "spacing");
            if (formatError != null)
            {
                return Invalid(formatError);
            }

            if (format.TryGetProperty("indentation", out JsonElement indentation))
            {
                if (indentation.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The indentation setting must be an object.");
                }

                string? indentationError = CheckProperties(indentation, "style", "size");
                if (indentationError != null)
                {
                    return Invalid(indentationError);
                }

                bool useTabs = options.UseTabs;
                if (indentation.TryGetProperty("style", out JsonElement style))
                {
                    if (style.ValueKind != JsonValueKind.String)
                    {
                        return Invalid("indentation.style must be a string.");
                    }

                    string? styleName = style.GetString();
                    if (styleName != "space" && styleName != "tab")
                    {
                        return Invalid("indentation.style must be 'space' or 'tab'.");
                    }

                    useTabs = styleName == "tab";
                }

                int indentSize = options.IndentSize;
                if (indentation.TryGetProperty("size", out JsonElement size))
                {
                    if (size.ValueKind != JsonValueKind.Number
                        || !size.TryGetInt32(out indentSize)
                        || indentSize < 1)
                    {
                        return Invalid("indentation.size must be a positive integer.");
                    }
                }

                options = options with { UseTabs = useTabs, IndentSize = indentSize };
            }

            if (format.TryGetProperty("lineEnding", out JsonElement lineEnding))
            {
                if (lineEnding.ValueKind != JsonValueKind.String)
                {
                    return Invalid("lineEnding must be a string.");
                }

                string? value = lineEnding.GetString();
                if (value != "preserve" && value != "lf" && value != "crlf")
                {
                    return Invalid("lineEnding must be 'preserve', 'lf', or 'crlf'.");
                }

                string? newLine = value switch
                {
                    "lf" => "\n",
                    "crlf" => "\r\n",
                    _ => null
                };
                options = options with { NewLine = newLine };
            }

            if (format.TryGetProperty("spacing", out JsonElement spacing))
            {
                if (spacing.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The spacing setting must be an object.");
                }

                string? spacingError = CheckProperties(
                    spacing,
                    "spaceAfterComma",
                    "spaceAroundOperators",
                    "spaceAfterControlKeyword");
                if (spacingError != null)
                {
                    return Invalid(spacingError);
                }

                bool spaceAfterComma = options.SpaceAfterComma;
                bool spaceAroundOperators = options.SpaceAroundOperators;
                bool spaceAfterControlKeyword = options.SpaceAfterControlKeyword;

                if (!ReadBoolean(spacing, "spaceAfterComma", ref spaceAfterComma, out string? error)
                    || !ReadBoolean(spacing, "spaceAroundOperators", ref spaceAroundOperators, out error)
                    || !ReadBoolean(spacing, "spaceAfterControlKeyword", ref spaceAfterControlKeyword, out error))
                {
                    return Invalid(error!);
                }

                options = options with
                {
                    SpaceAfterComma = spaceAfterComma,
                    SpaceAroundOperators = spaceAroundOperators,
                    SpaceAfterControlKeyword = spaceAfterControlKeyword
                };
            }

            return new FormatConfigResult(options, null);
        }
    }

    private static bool ReadBoolean(JsonElement parent, string name, ref bool value, out string? error)
    {
        error = null;
        if (!parent.TryGetProperty(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.True && element.ValueKind != JsonValueKind.False)
        {
            error = $"{name} must be a boolean.";
            return false;
        }

        value = element.GetBoolean();
        return true;
    }

    private static string? CheckProperties(JsonElement element, params string[] supported)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            bool found = false;
            foreach (string name in supported)
            {
                if (property.NameEquals(name))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                return $"Unsupported configuration setting '{property.Name}'.";
            }
        }

        return null;
    }

    private static FormatConfigResult Invalid(string error)
    {
        return new FormatConfigResult(null, error);
    }
}
