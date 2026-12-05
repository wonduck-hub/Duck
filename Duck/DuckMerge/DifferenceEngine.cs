using System.Diagnostics;

namespace DuckMerge;

public static class DifferenceEngine
{
    private const int MAX_LCS_CELLS = 4_000_000;

    public static List<CompareLine> Compare(string[] leftLines, string[] rightLines)
    {
        Debug.Assert(leftLines != null);
        Debug.Assert(rightLines != null);

        if ((long)leftLines.Length * rightLines.Length > MAX_LCS_CELLS)
        {
            return createFullReplacement(leftLines, rightLines);
        }

        int[,] lengths = new int[leftLines.Length + 1, rightLines.Length + 1];
        for (int leftIndex = leftLines.Length - 1; leftIndex >= 0; leftIndex--)
        {
            for (int rightIndex = rightLines.Length - 1; rightIndex >= 0; rightIndex--)
            {
                if (string.Equals(leftLines[leftIndex], rightLines[rightIndex], StringComparison.Ordinal))
                {
                    lengths[leftIndex, rightIndex] = lengths[leftIndex + 1, rightIndex + 1] + 1;
                }
                else
                {
                    lengths[leftIndex, rightIndex] = Math.Max(lengths[leftIndex + 1, rightIndex], lengths[leftIndex, rightIndex + 1]);
                }
            }
        }

        List<CompareLine> result = new List<CompareLine>();
        List<CompareLine> pendingChanges = new List<CompareLine>();
        int leftLine = 0;
        int rightLine = 0;
        while (leftLine < leftLines.Length || rightLine < rightLines.Length)
        {
            if (leftLine < leftLines.Length && rightLine < rightLines.Length
                && string.Equals(leftLines[leftLine], rightLines[rightLine], StringComparison.Ordinal))
            {
                flushChanges(pendingChanges, result);
                result.Add(new CompareLine
                {
                    LeftLineNumber = leftLine + 1,
                    LeftText = leftLines[leftLine],
                    RightLineNumber = rightLine + 1,
                    RightText = rightLines[rightLine],
                    Change = ELineChange.Same
                });
                leftLine++;
                rightLine++;
            }
            else if (leftLine < leftLines.Length && (rightLine >= rightLines.Length || lengths[leftLine + 1, rightLine] >= lengths[leftLine, rightLine + 1]))
            {
                pendingChanges.Add(new CompareLine
                {
                    LeftLineNumber = leftLine + 1,
                    LeftText = leftLines[leftLine],
                    Change = ELineChange.Removed
                });
                leftLine++;
            }
            else
            {
                pendingChanges.Add(new CompareLine
                {
                    RightLineNumber = rightLine + 1,
                    RightText = rightLines[rightLine],
                    Change = ELineChange.Added
                });
                rightLine++;
            }
        }

        flushChanges(pendingChanges, result);
        return result;
    }

    private static List<CompareLine> createFullReplacement(string[] leftLines, string[] rightLines)
    {
        List<CompareLine> rows = new List<CompareLine>();
        int rowCount = Math.Max(leftLines.Length, rightLines.Length);
        for (int lineIndex = 0; lineIndex < rowCount; lineIndex++)
        {
            bool hasLeft = lineIndex < leftLines.Length;
            bool hasRight = lineIndex < rightLines.Length;
            rows.Add(new CompareLine
            {
                LeftLineNumber = hasLeft ? lineIndex + 1 : 0,
                LeftText = hasLeft ? leftLines[lineIndex] : string.Empty,
                RightLineNumber = hasRight ? lineIndex + 1 : 0,
                RightText = hasRight ? rightLines[lineIndex] : string.Empty,
                Change = hasLeft && hasRight ? ELineChange.Modified : hasLeft ? ELineChange.Removed : ELineChange.Added
            });
        }

        return rows;
    }

    private static void flushChanges(List<CompareLine> pendingChanges, List<CompareLine> result)
    {
        int leftCount = pendingChanges.Count(line => line.Change == ELineChange.Removed);
        int rightCount = pendingChanges.Count(line => line.Change == ELineChange.Added);
        int pairedCount = Math.Min(leftCount, rightCount);
        List<CompareLine> leftChanges = pendingChanges.Where(line => line.Change == ELineChange.Removed).ToList();
        List<CompareLine> rightChanges = pendingChanges.Where(line => line.Change == ELineChange.Added).ToList();

        for (int changeIndex = 0; changeIndex < pairedCount; changeIndex++)
        {
            result.Add(new CompareLine
            {
                LeftLineNumber = leftChanges[changeIndex].LeftLineNumber,
                LeftText = leftChanges[changeIndex].LeftText,
                RightLineNumber = rightChanges[changeIndex].RightLineNumber,
                RightText = rightChanges[changeIndex].RightText,
                Change = ELineChange.Modified
            });
        }

        for (int changeIndex = pairedCount; changeIndex < leftChanges.Count; changeIndex++)
        {
            result.Add(leftChanges[changeIndex]);
        }

        for (int changeIndex = pairedCount; changeIndex < rightChanges.Count; changeIndex++)
        {
            result.Add(rightChanges[changeIndex]);
        }

        pendingChanges.Clear();
    }
}
