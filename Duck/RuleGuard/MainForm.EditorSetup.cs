using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ScintillaNET;

namespace RuleGuard
{
    public partial class MainForm
    {
        private const int MARKER_ADDED = 20;
        private const int MARKER_REMOVED = 21;
        private const int MARKER_MODIFIED = 22;
        private const string CSHARP_LEXER_NAME = "cpp";
        private const string DEFAULT_LEXER_NAME = "null";

        private void configureEditors()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            configureEditor(mLeftEditor);
            configureEditor(mRightEditor);
        }

        private void configureEditor(Scintilla editor)
        {
            editor.LexerName = CSHARP_LEXER_NAME;
            editor.CaretLineBackColor = SystemColors.Info;
            editor.Styles[Style.Default].Font = "Cascadia Code";
            editor.Styles[Style.Default].Size = 10;
            editor.Styles[Style.Default].BackColor = SystemColors.Window;
            editor.Styles[Style.Default].ForeColor = SystemColors.ControlText;
            editor.StyleClearAll();
            editor.Styles[Style.Cpp.Comment].ForeColor = Color.FromArgb(0, 128, 0);
            editor.Styles[Style.Cpp.CommentLine].ForeColor = Color.FromArgb(0, 128, 0);
            editor.Styles[Style.Cpp.CommentDoc].ForeColor = Color.FromArgb(0, 128, 0);
            editor.Styles[Style.Cpp.Number].ForeColor = Color.FromArgb(9, 134, 88);
            editor.Styles[Style.Cpp.Word].ForeColor = Color.FromArgb(0, 55, 170);
            editor.Styles[Style.Cpp.Word].Bold = true;
            editor.Styles[Style.Cpp.String].ForeColor = Color.FromArgb(163, 21, 21);
            editor.Styles[Style.Cpp.Character].ForeColor = Color.FromArgb(163, 21, 21);
            editor.Styles[Style.Cpp.Preprocessor].ForeColor = Color.FromArgb(128, 64, 0);
            editor.Styles[Style.Cpp.Operator].ForeColor = Color.FromArgb(60, 60, 60);
            editor.Styles[Style.LineNumber].Font = "Cascadia Code";
            editor.Styles[Style.LineNumber].Size = 9;
            editor.Styles[Style.LineNumber].BackColor = SystemColors.Control;
            editor.Styles[Style.LineNumber].ForeColor = SystemColors.GrayText;
            editor.Margins[0].Type = MarginType.Number;
            editor.Margins[0].Width = editor.TextWidth(Style.LineNumber, "_99999");
            editor.Margins[1].Type = MarginType.Symbol;
            editor.Margins[1].Mask = (1U << MARKER_ADDED) | (1U << MARKER_REMOVED) | (1U << MARKER_MODIFIED);
            editor.Margins[1].Width = 12;
            editor.Markers[MARKER_ADDED].Symbol = MarkerSymbol.Background;
            editor.Markers[MARKER_ADDED].SetBackColor(Color.FromArgb(226, 244, 226));
            editor.Markers[MARKER_ADDED].SetForeColor(Color.DarkGreen);
            editor.Markers[MARKER_REMOVED].Symbol = MarkerSymbol.Background;
            editor.Markers[MARKER_REMOVED].SetBackColor(Color.FromArgb(255, 229, 229));
            editor.Markers[MARKER_REMOVED].SetForeColor(Color.Firebrick);
            editor.Markers[MARKER_MODIFIED].Symbol = MarkerSymbol.Background;
            editor.Markers[MARKER_MODIFIED].SetBackColor(Color.FromArgb(255, 244, 214));
            editor.Markers[MARKER_MODIFIED].SetForeColor(Color.DarkGoldenrod);
            editor.SetKeywords(0, "abstract as async await base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while add alias ascending by descending equals from get global group into join let on orderby partial remove select set un managed var where yield");
            editor.SetKeywords(1, "Console Debug ArgumentException ArgumentNullException Array DateTime Exception File IO Path Task ValueTask List Dictionary CancellationToken FileStream StreamReader StreamWriter BinaryReader BinaryWriter");
        }

    }
}
