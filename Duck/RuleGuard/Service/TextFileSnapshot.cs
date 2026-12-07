using System.IO;
using System.Text;

namespace RuleGuard.Service
{
    public sealed class TextFileSnapshot
    {
        private readonly byte[] mOriginalBytes;
        private readonly Encoding mEncoding;

        public IReadOnlyList<string> Lines { get; }

        public string NewLine { get; }

        public bool HasTrailingNewLine { get; }

        private TextFileSnapshot(byte[] originalBytes, List<string> lines, string newLine, bool hasTrailingNewLine, Encoding encoding)
        {
            mOriginalBytes = originalBytes;
            Lines = lines.AsReadOnly();
            NewLine = newLine;
            HasTrailingNewLine = hasTrailingNewLine;
            mEncoding = encoding;
        }

        public static TextFileSnapshot Read(string path)
        {
            return FromBytes(File.ReadAllBytes(path));
        }

        public static TextFileSnapshot FromBytes(byte[] fileBytes)
        {
            Encoding encoding = getEncoding(fileBytes, out int preambleLength);
            if (encoding.CodePage == Encoding.UTF8.CodePage && fileBytes.Skip(preambleLength).Contains((byte)0))
            {
                throw new InvalidDataException("바이너리 파일은 텍스트 비교 화면에서 열 수 없습니다.");
            }

            string fileText = encoding.GetString(fileBytes, preambleLength, fileBytes.Length - preambleLength);
            bool bHasTrailingNewLine = fileText.EndsWith("\n", StringComparison.Ordinal) || fileText.EndsWith("\r", StringComparison.Ordinal);
            string newLine = getNewLine(fileText);
            List<string> lines = splitLines(fileText, bHasTrailingNewLine);
            return new TextFileSnapshot(fileBytes, lines, newLine, bHasTrailingNewLine, encoding);
        }

        public bool HasSameContent(TextFileSnapshot other)
        {
            return mOriginalBytes.SequenceEqual(other.mOriginalBytes);
        }

        public void Write(string path, IReadOnlyList<string> lines, bool bHasTrailingNewLine)
        {
            string fileText = string.Join(NewLine, lines);
            if (bHasTrailingNewLine && lines.Count > 0)
            {
                fileText += NewLine;
            }

            byte[] preamble = mEncoding.GetPreamble();
            byte[] contentBytes = mEncoding.GetBytes(fileText);
            byte[] fileBytes = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, fileBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, fileBytes, preamble.Length, contentBytes.Length);
            File.WriteAllBytes(path, fileBytes);
        }

        private static Encoding getEncoding(byte[] fileBytes, out int preambleLength)
        {
            preambleLength = 0;
            if (fileBytes.Length >= 4 && fileBytes[0] == 0x00 && fileBytes[1] == 0x00 && fileBytes[2] == 0xFE && fileBytes[3] == 0xFF)
            {
                preambleLength = 4;
                return new UTF32Encoding(true, true);
            }

            if (fileBytes.Length >= 4 && fileBytes[0] == 0xFF && fileBytes[1] == 0xFE && fileBytes[2] == 0x00 && fileBytes[3] == 0x00)
            {
                preambleLength = 4;
                return new UTF32Encoding(false, true);
            }

            if (fileBytes.Length >= 3 && fileBytes[0] == 0xEF && fileBytes[1] == 0xBB && fileBytes[2] == 0xBF)
            {
                preambleLength = 3;
                return new UTF8Encoding(true);
            }

            if (fileBytes.Length >= 2 && fileBytes[0] == 0xFE && fileBytes[1] == 0xFF)
            {
                preambleLength = 2;
                return Encoding.BigEndianUnicode;
            }

            if (fileBytes.Length >= 2 && fileBytes[0] == 0xFF && fileBytes[1] == 0xFE)
            {
                preambleLength = 2;
                return Encoding.Unicode;
            }

            return new UTF8Encoding(false);
        }

        private static string getNewLine(string fileText)
        {
            int windowsNewLineIndex = fileText.IndexOf("\r\n", StringComparison.Ordinal);
            if (windowsNewLineIndex >= 0)
            {
                return "\r\n";
            }

            int unixNewLineIndex = fileText.IndexOf('\n');
            if (unixNewLineIndex >= 0)
            {
                return "\n";
            }

            int classicMacNewLineIndex = fileText.IndexOf('\r');
            if (classicMacNewLineIndex >= 0)
            {
                return "\r";
            }

            return Environment.NewLine;
        }

        private static List<string> splitLines(string fileText, bool bHasTrailingNewLine)
        {
            if (fileText.Length == 0)
            {
                return new List<string>();
            }

            List<string> lines = fileText.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None).ToList();
            if (bHasTrailingNewLine)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return lines;
        }
    }
}
