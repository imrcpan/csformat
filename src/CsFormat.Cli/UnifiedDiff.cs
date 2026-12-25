using System.Text;

namespace CsFormat.Cli;

internal static class UnifiedDiff
{
    private const int ContextLines = 3;
    private const long MaxTraceEntries = 8_000_000;

    public static string Create(string path, string original, string formatted)
    {
        DiffLine[] oldLines = SplitLines(original);
        DiffLine[] newLines = SplitLines(formatted);
        List<DiffOperation> operations;
        if (!TryCreateOperations(oldLines, newLines, out operations))
        {
            operations = CreateWholeFileOperations(oldLines, newLines);
        }

        List<(int Start, int End)> hunks = CreateHunks(operations);
        if (hunks.Count == 0)
        {
            return string.Empty;
        }

        var output = new StringBuilder();
        output.Append("--- a/").Append(path).Append('\n');
        output.Append("+++ b/").Append(path).Append('\n');

        int oldLinesBefore = 0;
        int newLinesBefore = 0;
        int position = 0;
        foreach ((int start, int end) in hunks)
        {
            while (position < start)
            {
                CountLines(operations[position], ref oldLinesBefore, ref newLinesBefore);
                position++;
            }

            int oldCount = 0;
            int newCount = 0;
            for (int index = start; index < end; index++)
            {
                CountLines(operations[index], ref oldCount, ref newCount);
            }

            output.Append("@@ -")
                .Append(GetRange(oldLinesBefore, oldCount))
                .Append(" +")
                .Append(GetRange(newLinesBefore, newCount))
                .Append(" @@\n");

            for (int index = start; index < end; index++)
            {
                AppendOperation(output, operations[index]);
                CountLines(operations[index], ref oldLinesBefore, ref newLinesBefore);
            }

            position = end;
        }

        return output.ToString();
    }

    private static DiffLine[] SplitLines(string text)
    {
        if (text.Length == 0)
        {
            return [];
        }

        var lines = new List<DiffLine>();
        int lineStart = 0;
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] != '\r' && text[index] != '\n')
            {
                continue;
            }

            int lineEnd = index;
            string ending;
            if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
            {
                ending = "\r\n";
                index++;
            }
            else
            {
                ending = text[index].ToString();
            }

            lines.Add(new DiffLine(text[lineStart..lineEnd], ending));
            lineStart = index + 1;
        }

        if (lineStart < text.Length)
        {
            lines.Add(new DiffLine(text[lineStart..], string.Empty));
        }

        return lines.ToArray();
    }

    private static bool TryCreateOperations(
        DiffLine[] oldLines,
        DiffLine[] newLines,
        out List<DiffOperation> operations)
    {
        operations = [];
        int oldCount = oldLines.Length;
        int newCount = newLines.Length;
        if (oldCount > (int.MaxValue - 3) / 2 - newCount)
        {
            return false;
        }

        int maxDistance = oldCount + newCount;
        int frontierLength = (maxDistance * 2) + 3;
        if (frontierLength > MaxTraceEntries)
        {
            return false;
        }

        int offset = maxDistance + 1;
        int[] frontier = new int[frontierLength];
        frontier[offset + 1] = 0;
        var trace = new List<int[]>();
        bool found = false;

        for (int distance = 0; distance <= maxDistance; distance++)
        {
            if ((long)(distance + 1) * frontier.Length > MaxTraceEntries)
            {
                return false;
            }

            for (int diagonal = -distance; diagonal <= distance; diagonal += 2)
            {
                int frontierIndex = offset + diagonal;
                int x;
                if (diagonal == -distance
                    || diagonal != distance && frontier[frontierIndex - 1] < frontier[frontierIndex + 1])
                {
                    x = frontier[frontierIndex + 1];
                }
                else
                {
                    x = frontier[frontierIndex - 1] + 1;
                }

                int y = x - diagonal;
                while (x < oldCount && y < newCount && oldLines[x] == newLines[y])
                {
                    x++;
                    y++;
                }

                frontier[frontierIndex] = x;
                if (x >= oldCount && y >= newCount)
                {
                    found = true;
                    break;
                }
            }

            trace.Add((int[])frontier.Clone());
            if (found)
            {
                break;
            }
        }

        if (!found)
        {
            return false;
        }

        operations = Backtrack(oldLines, newLines, trace, offset);
        return true;
    }

    private static List<DiffOperation> Backtrack(
        DiffLine[] oldLines,
        DiffLine[] newLines,
        List<int[]> trace,
        int offset)
    {
        var operations = new List<DiffOperation>();
        int x = oldLines.Length;
        int y = newLines.Length;

        for (int distance = trace.Count - 1; distance > 0; distance--)
        {
            int[] previous = trace[distance - 1];
            int diagonal = x - y;
            int previousDiagonal;
            if (diagonal == -distance
                || diagonal != distance && previous[offset + diagonal - 1] < previous[offset + diagonal + 1])
            {
                previousDiagonal = diagonal + 1;
            }
            else
            {
                previousDiagonal = diagonal - 1;
            }

            int previousX = previous[offset + previousDiagonal];
            int previousY = previousX - previousDiagonal;
            while (x > previousX && y > previousY)
            {
                operations.Add(new DiffOperation(DiffKind.Equal, oldLines[x - 1]));
                x--;
                y--;
            }

            if (x == previousX)
            {
                operations.Add(new DiffOperation(DiffKind.Insert, newLines[y - 1]));
                y--;
            }
            else
            {
                operations.Add(new DiffOperation(DiffKind.Delete, oldLines[x - 1]));
                x--;
            }
        }

        while (x > 0 && y > 0)
        {
            operations.Add(new DiffOperation(DiffKind.Equal, oldLines[x - 1]));
            x--;
            y--;
        }

        while (x > 0)
        {
            operations.Add(new DiffOperation(DiffKind.Delete, oldLines[--x]));
        }

        while (y > 0)
        {
            operations.Add(new DiffOperation(DiffKind.Insert, newLines[--y]));
        }

        operations.Reverse();
        return operations;
    }

    private static List<DiffOperation> CreateWholeFileOperations(DiffLine[] oldLines, DiffLine[] newLines)
    {
        var operations = new List<DiffOperation>();
        foreach (DiffLine line in oldLines)
        {
            operations.Add(new DiffOperation(DiffKind.Delete, line));
        }

        foreach (DiffLine line in newLines)
        {
            operations.Add(new DiffOperation(DiffKind.Insert, line));
        }

        return operations;
    }

    private static List<(int Start, int End)> CreateHunks(List<DiffOperation> operations)
    {
        var hunks = new List<(int Start, int End)>();
        for (int index = 0; index < operations.Count; index++)
        {
            if (operations[index].Kind == DiffKind.Equal)
            {
                continue;
            }

            int start = Math.Max(0, index - ContextLines);
            int end = Math.Min(operations.Count, index + ContextLines + 1);
            if (hunks.Count > 0 && start <= hunks[^1].End)
            {
                (int previousStart, int previousEnd) = hunks[^1];
                hunks[^1] = (previousStart, Math.Max(previousEnd, end));
            }
            else
            {
                hunks.Add((start, end));
            }
        }

        return hunks;
    }

    private static void CountLines(DiffOperation operation, ref int oldCount, ref int newCount)
    {
        if (operation.Kind != DiffKind.Insert)
        {
            oldCount++;
        }

        if (operation.Kind != DiffKind.Delete)
        {
            newCount++;
        }
    }

    private static void AppendOperation(StringBuilder output, DiffOperation operation)
    {
        char prefix = operation.Kind switch
        {
            DiffKind.Equal => ' ',
            DiffKind.Delete => '-',
            DiffKind.Insert => '+',
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        output.Append(prefix).Append(operation.Line.Text);
        if (operation.Line.Ending.Contains('\r'))
        {
            output.Append('\r');
        }

        output.Append('\n');
        if (operation.Line.Ending.Length == 0)
        {
            output.Append("\\ No newline at end of file\n");
        }
    }

    private static string GetRange(int linesBefore, int count)
    {
        return count == 0 ? $"{linesBefore},0" : $"{linesBefore + 1},{count}";
    }

    private readonly record struct DiffLine(string Text, string Ending);

    private readonly record struct DiffOperation(DiffKind Kind, DiffLine Line);

    private enum DiffKind
    {
        Equal,
        Delete,
        Insert
    }
}
