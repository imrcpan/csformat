using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Linq;
using CsFormat.Core.Format;

namespace CsFormat.Core.Config.Parse;

public static class FormatConfigFileParser
{
    public static FormatConfigResult Parse(
        string path,
        string text,
        bool strict = false,
        FormatOptions? defaults = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(text);

        string extension = Path.GetExtension(path);
        string format = extension.ToLowerInvariant() switch
        {
            ".json" => "jsonc",
            ".toml" => "toml",
            ".xml" => "xml",
            _ => DetectFormat(text)
        };

        if (format == "jsonc")
        {
            return FormatConfigParser.Parse(text, strict, defaults);
        }

        try
        {
            string json = format switch
            {
                "toml" => ParseToml(text).ToJsonString(),
                "xml" => ParseXml(text).ToJsonString(),
                _ => throw new InvalidDataException($"Could not detect the configuration format for '{path}'.")
            };
            return FormatConfigParser.Parse(json, strict, defaults);
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or XmlException or JsonException)
        {
            return new FormatConfigResult(null, $"Invalid {format.ToUpperInvariant()}: {exception.Message}");
        }
    }

    public static bool HasRootMarker(string path, string text)
    {
        FormatConfigResult result = Parse(path, text);
        return result.IsValid && result.StopsInheritance;
    }

    private static string DetectFormat(string text)
    {
        int index = 0;
        while (index < text.Length)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
            {
                index++;
            }

            if (text.AsSpan(index).StartsWith("//", StringComparison.Ordinal)
                || text.AsSpan(index).StartsWith("#", StringComparison.Ordinal))
            {
                while (index < text.Length && text[index] != '\n')
                {
                    index++;
                }

                continue;
            }

            if (text.AsSpan(index).StartsWith("/*", StringComparison.Ordinal))
            {
                int end = text.IndexOf("*/", index + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    return "jsonc";
                }

                index = end + 2;
                continue;
            }

            if (text.AsSpan(index).StartsWith("<!--", StringComparison.Ordinal))
            {
                int end = text.IndexOf("-->", index + 4, StringComparison.Ordinal);
                if (end < 0)
                {
                    return "xml";
                }

                index = end + 3;
                continue;
            }

            return text[index] switch
            {
                '{' or '/' => "jsonc",
                '<' => "xml",
                _ => "toml"
            };
        }

        return "jsonc";
    }

    private static JsonObject ParseToml(string text)
    {
        var root = new JsonObject();
        JsonObject current = root;
        foreach (string rawLine in text.Split('\n'))
        {
            string line = StripTomlComment(rawLine).Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("[[", StringComparison.Ordinal) && line.EndsWith("]]", StringComparison.Ordinal))
            {
                string[] path = SplitDottedKey(line[2..^2]);
                if (path.Length == 0)
                {
                    throw new FormatException("An array table must have a name.");
                }

                JsonObject parent = GetOrCreateObject(root, path[..^1]);
                string name = path[^1];
                if (parent[name] == null)
                {
                    parent[name] = new JsonArray();
                }

                if (parent[name] is not JsonArray array)
                {
                    throw new FormatException($"The table '{name}' is already defined as a non-array.");
                }

                var item = new JsonObject();
                array.Add((JsonNode)item);
                current = item;
                continue;
            }

            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
            {
                current = GetOrCreateObject(root, SplitDottedKey(line[1..^1]));
                continue;
            }

            int separator = FindUnquoted(line, '=');
            if (separator < 1)
            {
                throw new FormatException($"Expected a key and value in '{line}'.");
            }

            string[] keyPath = SplitDottedKey(line[..separator]);
            if (keyPath.Length == 0)
            {
                throw new FormatException("A TOML setting key cannot be empty.");
            }

            JsonObject target = keyPath.Length == 1 ? current : GetOrCreateObject(current, keyPath[..^1]);
            string key = keyPath[^1];
            if (target.ContainsKey(key))
            {
                throw new FormatException($"The TOML setting '{key}' is defined more than once.");
            }

            target[key] = ParseTomlValue(line[(separator + 1)..].Trim());
        }

        return root;
    }

    private static JsonNode? ParseTomlValue(string text)
    {
        if (text.Length == 0)
        {
            throw new FormatException("A TOML setting value cannot be empty.");
        }

        if (text.StartsWith("[", StringComparison.Ordinal) && text.EndsWith(']'))
        {
            var values = new JsonArray();
            foreach (string item in SplitTomlArray(text[1..^1]))
            {
                if (item.Length > 0)
                {
                    values.Add(ParseTomlValue(item));
                }
            }

            return values;
        }

        if (text.StartsWith("{", StringComparison.Ordinal) && text.EndsWith('}'))
        {
            var values = new JsonObject();
            foreach (string assignment in SplitTomlArray(text[1..^1]))
            {
                int separator = FindUnquoted(assignment, '=');
                if (separator < 1)
                {
                    throw new FormatException("Invalid TOML inline table entry.");
                }

                values[UnquoteKey(assignment[..separator].Trim())] = ParseTomlValue(assignment[(separator + 1)..].Trim());
            }

            return values;
        }

        if (text[0] == '"')
        {
            using JsonDocument value = JsonDocument.Parse(text);
            return JsonValue.Create(value.RootElement.GetString());
        }

        if (text[0] == (char)39)
        {
            if (text.Length < 2 || text[^1] != (char)39)
            {
                throw new FormatException("Unterminated TOML string.");
            }

            return JsonValue.Create(text[1..^1]);
        }

        if (bool.TryParse(text, out bool boolean))
        {
            return JsonValue.Create(boolean);
        }

        if (long.TryParse(text.Replace("_", string.Empty, StringComparison.Ordinal), NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
        {
            return JsonValue.Create(integer);
        }

        if (decimal.TryParse(text.Replace("_", string.Empty, StringComparison.Ordinal), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal number))
        {
            return JsonValue.Create(number);
        }

        return JsonValue.Create(text);
    }

    private static JsonObject ParseXml(string text)
    {
        XDocument document = XDocument.Parse(text, LoadOptions.SetLineInfo);
        if (document.Root == null)
        {
            throw new FormatException("The XML document has no root element.");
        }

        JsonNode? node = XmlElementToJson(document.Root);
        if (node is not JsonObject root)
        {
            throw new FormatException("The XML configuration root must contain settings.");
        }

        if (root["version"] == null && document.Root.Attribute("version") != null)
        {
            root["version"] = ParseXmlScalar(document.Root.Attribute("version")!.Value);
        }

        return root;
    }

    private static JsonNode XmlElementToJson(XElement element)
    {
        if (!element.HasElements)
        {
            return ParseXmlScalar(element.Value.Trim());
        }

        var result = new JsonObject();
        foreach (IGrouping<string, XElement> group in element.Elements().GroupBy(child => child.Name.LocalName, StringComparer.Ordinal))
        {
            if (group.Key == "closingDelimiterOverrides" && group.Count() == 1)
            {
                XElement collection = group.First();
                result[group.Key] = new JsonArray(collection.Elements().Select(child => (JsonNode?)XmlElementToJson(child)).ToArray());
            }
            else if (group.Key is "include" or "exclude" && group.Count() == 1 && group.First().HasElements)
            {
                XElement collection = group.First();
                result[group.Key] = new JsonArray(collection.Elements().Select(child => (JsonNode?)JsonValue.Create(child.Value.Trim())).ToArray());
            }
            else if (group.Count() == 1)
            {
                result[group.Key] = XmlElementToJson(group.First());
            }
            else
            {
                result[group.Key] = new JsonArray(group.Select(child => XmlElementToJson(child)).ToArray());
            }
        }

        foreach (XAttribute attribute in element.Attributes())
        {
            result[attribute.Name.LocalName] = ParseXmlScalar(attribute.Value);
        }

        return result;
    }

    private static JsonNode ParseXmlScalar(string text)
    {
        if (bool.TryParse(text, out bool boolean))
        {
            return JsonValue.Create(boolean)!;
        }

        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
        {
            return JsonValue.Create(integer)!;
        }

        return JsonValue.Create(text)!;
    }

    private static JsonObject GetOrCreateObject(JsonObject root, IReadOnlyList<string> path)
    {
        JsonObject current = root;
        foreach (string segment in path)
        {
            if (current[segment] == null)
            {
                current[segment] = new JsonObject();
            }

            if (current[segment] is not JsonObject child)
            {
                throw new FormatException($"The TOML table '{segment}' conflicts with a setting value.");
            }

            current = child;
        }

        return current;
    }

    private static string[] SplitDottedKey(string text)
    {
        return text.Split('.', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(UnquoteKey)
            .ToArray();
    }

    private static string UnquoteKey(string text)
    {
        text = text.Trim();
        if (text.Length >= 2 && (text[0] == '"' && text[^1] == '"' || text[0] == (char)39 && text[^1] == (char)39))
        {
            return text[1..^1];
        }

        return text;
    }

    private static string StripTomlComment(string text)
    {
        bool quoted = false;
        char quote = '\0';
        for (int index = 0; index < text.Length; index++)
        {
            char value = text[index];
            if (quoted)
            {
                if (value == quote && (index == 0 || text[index - 1] != '\\'))
                {
                    quoted = false;
                }
            }
            else if (value == '"' || value == (char)39)
            {
                quoted = true;
                quote = value;
            }
            else if (value == '#')
            {
                return text[..index];
            }
        }

        return text;
    }

    private static int FindUnquoted(string text, char target)
    {
        bool quoted = false;
        char quote = '\0';
        for (int index = 0; index < text.Length; index++)
        {
            char value = text[index];
            if (quoted)
            {
                if (value == quote && (index == 0 || text[index - 1] != '\\'))
                {
                    quoted = false;
                }
            }
            else if (value == '"' || value == (char)39)
            {
                quoted = true;
                quote = value;
            }
            else if (value == target)
            {
                return index;
            }
        }

        return -1;
    }

    private static List<string> SplitTomlArray(string text)
    {
        var values = new List<string>();
        bool quoted = false;
        char quote = '\0';
        int depth = 0;
        int start = 0;
        for (int index = 0; index < text.Length; index++)
        {
            char value = text[index];
            if (quoted)
            {
                if (value == quote && (index == 0 || text[index - 1] != '\\'))
                {
                    quoted = false;
                }
            }
            else if (value == '"' || value == (char)39)
            {
                quoted = true;
                quote = value;
            }
            else if (value is '[' or '{')
            {
                depth++;
            }
            else if (value is ']' or '}')
            {
                depth--;
            }
            else if (value == ',' && depth == 0)
            {
                values.Add(text[start..index].Trim());
                start = index + 1;
            }
        }

        if (text[start..].Trim().Length > 0)
        {
            values.Add(text[start..].Trim());
        }

        return values;
    }
}
