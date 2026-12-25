using CsFormat.Core.Format;

if (args.Length == 0)
{
    Console.Error.WriteLine("Usage: csformat <file.cs> [...]");
    return 2;
}

int failures = 0;

foreach (string path in args)
{
    try
    {
        string source = File.ReadAllText(path);
        FormatResult result = CSharpFormatter.Format(source);

        if (result.HasChanges)
        {
            File.WriteAllText(path, result.Text);
        }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{path}: {exception.Message}");
        failures++;
    }
}

return failures == 0 ? 0 : 1;
