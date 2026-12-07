using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using RuleGuard;

namespace RuleGuard.Service
{
    internal static class DifferenceEngine
    {
        private const char DIFF_LINE_MARKER = '\u0001';
        private static readonly object DIFF_BUILDER_LOCK = new object();
        private static readonly SideBySideDiffBuilder DIFF_BUILDER = new SideBySideDiffBuilder(new Differ());

        public static List<CompareLine> Compare(IReadOnlyList<string> leftLines, IReadOnlyList<string> rightLines)
        {
            string leftText = createDiffText(leftLines);
            string rightText = createDiffText(rightLines);
            SideBySideDiffModel diffModel;
            lock (DIFF_BUILDER_LOCK)
            {
                diffModel = DIFF_BUILDER.BuildDiffModel(leftText, rightText);
            }
            List<CompareLine> result = new List<CompareLine>();

            if (leftLines.Count == 0 && rightLines.Count == 0)
            {
                return result;
            }

            for (int lineIndex = 0; lineIndex < diffModel.OldText.Lines.Count; lineIndex++)
            {
                DiffPiece leftPiece = diffModel.OldText.Lines[lineIndex];
                DiffPiece rightPiece = diffModel.NewText.Lines[lineIndex];
                bool bHasLeftLine = leftPiece.Type != ChangeType.Imaginary;
                bool bHasRightLine = rightPiece.Type != ChangeType.Imaginary;
                ELineChange change = getChange(leftPiece, rightPiece, bHasLeftLine, bHasRightLine);

                result.Add(new CompareLine
                {
                    LeftLineNumber = bHasLeftLine ? getLineNumber(leftPiece, lineIndex) : 0,
                    LeftText = bHasLeftLine ? removeDiffLineMarker(leftPiece.Text) : string.Empty,
                    RightLineNumber = bHasRightLine ? getLineNumber(rightPiece, lineIndex) : 0,
                    RightText = bHasRightLine ? removeDiffLineMarker(rightPiece.Text) : string.Empty,
                    HasLeftLine = bHasLeftLine,
                    HasRightLine = bHasRightLine,
                    Change = change
                });
            }

            return result;
        }

        public static HashSet<int> GetChangedLineNumbers(IReadOnlyList<string> leftLines, IReadOnlyList<string> rightLines)
        {
            HashSet<int> changedLines = new HashSet<int>();
            SideBySideDiffModel diffModel;
            lock (DIFF_BUILDER_LOCK)
            {
                diffModel = DIFF_BUILDER.BuildDiffModel(createDiffText(leftLines), createDiffText(rightLines));
            }
            for (int lineIndex = 0; lineIndex < diffModel.NewText.Lines.Count; lineIndex++)
            {
                DiffPiece diffPiece = diffModel.NewText.Lines[lineIndex];
                if (diffPiece.Type == ChangeType.Inserted || diffPiece.Type == ChangeType.Modified)
                {
                    int lineNumber = getLineNumber(diffPiece, lineIndex);
                    if (lineNumber <= rightLines.Count)
                    {
                        changedLines.Add(lineNumber);
                    }
                }
            }

            return changedLines;
        }

        private static ELineChange getChange(DiffPiece leftPiece, DiffPiece rightPiece, bool bHasLeftLine, bool bHasRightLine)
        {
            if (!bHasLeftLine)
            {
                return ELineChange.Added;
            }

            if (!bHasRightLine)
            {
                return ELineChange.Removed;
            }

            if (leftPiece.Type == ChangeType.Modified || rightPiece.Type == ChangeType.Modified)
            {
                return ELineChange.Modified;
            }

            if (leftPiece.Type == ChangeType.Deleted)
            {
                return ELineChange.Removed;
            }

            if (rightPiece.Type == ChangeType.Inserted)
            {
                return ELineChange.Added;
            }

            if (leftPiece.Type == ChangeType.Unchanged && rightPiece.Type == ChangeType.Unchanged)
            {
                return ELineChange.Same;
            }

            return ELineChange.Modified;
        }

        private static int getLineNumber(DiffPiece diffPiece, int fallbackLineIndex)
        {
            if (diffPiece.Position.HasValue)
            {
                return diffPiece.Position.Value;
            }

            return fallbackLineIndex + 1;
        }

        private static string createDiffText(IReadOnlyList<string> lines)
        {
            List<string> markedLines = new List<string>();
            foreach (string line in lines)
            {
                markedLines.Add(line + DIFF_LINE_MARKER);
            }

            return string.Join(Environment.NewLine, markedLines);
        }

        private static string removeDiffLineMarker(string line)
        {
            if (line.EndsWith(DIFF_LINE_MARKER))
            {
                return line.Substring(0, line.Length - 1);
            }

            return line;
        }
    }
}
