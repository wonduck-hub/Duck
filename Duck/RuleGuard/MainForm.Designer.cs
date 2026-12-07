#nullable enable

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ScintillaNET;

namespace RuleGuard
{
    public partial class MainForm
    {
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            mMainSplitContainer = new SplitContainer();
            mCompareSplitContainer = new SplitContainer();
            mExplorerLayoutPanel = new TableLayoutPanel();
            mContentLayoutPanel = new TableLayoutPanel();
            mPathHeaderPanel = new TableLayoutPanel();
            mIssueHeaderPanel = new Panel();
            mMainMenuStrip = new MenuStrip();
            mMainToolStrip = new ToolStrip();
            mMainStatusStrip = new StatusStrip();
            mStatusLabel = new ToolStripStatusLabel();
            mFileMenuItem = new ToolStripMenuItem();
            mOpenLeftMenuItem = new ToolStripMenuItem();
            mOpenRightMenuItem = new ToolStripMenuItem();
            mOpenGitMenuItem = new ToolStripMenuItem();
            mFileSeparator = new ToolStripSeparator();
            mSaveMenuItem = new ToolStripMenuItem();
            mCompareMenuItem = new ToolStripMenuItem();
            mSwapSidesMenuItem = new ToolStripMenuItem();
            mFileExitSeparator = new ToolStripSeparator();
            mExitMenuItem = new ToolStripMenuItem();
            mEditMenuItem = new ToolStripMenuItem();
            mAddLeftLineMenuItem = new ToolStripMenuItem();
            mRemoveLeftLineMenuItem = new ToolStripMenuItem();
            mAddRightLineMenuItem = new ToolStripMenuItem();
            mRemoveRightLineMenuItem = new ToolStripMenuItem();
            mEditSeparator = new ToolStripSeparator();
            mCopySelectionMenuItem = new ToolStripMenuItem();
            mSelectAllMenuItem = new ToolStripMenuItem();
            mGitMenuItem = new ToolStripMenuItem();
            mRefreshGitMenuItem = new ToolStripMenuItem();
            mStageGitMenuItem = new ToolStripMenuItem();
            mCommitGitMenuItem = new ToolStripMenuItem();
            mViewMenuItem = new ToolStripMenuItem();
            mPreviousDifferenceMenuItem = new ToolStripMenuItem();
            mNextDifferenceMenuItem = new ToolStripMenuItem();
            mQualityMenuItem = new ToolStripMenuItem();
            mAnalyzeMenuItem = new ToolStripMenuItem();
            mCopyPromptMenuItem = new ToolStripMenuItem();
            mOpenLeftButton = new ToolStripButton();
            mOpenRightButton = new ToolStripButton();
            mOpenGitButton = new ToolStripButton();
            mToolStripSeparator1 = new ToolStripSeparator();
            mRefreshButton = new ToolStripButton();
            mCompareButton = new ToolStripButton();
            mSaveButton = new ToolStripButton();
            mToolStripSeparator2 = new ToolStripSeparator();
            mAddLineButton = new ToolStripButton();
            mRemoveLineButton = new ToolStripButton();
            mPreviousButton = new ToolStripButton();
            mNextButton = new ToolStripButton();
            mToolStripSeparator3 = new ToolStripSeparator();
            mStageButton = new ToolStripButton();
            mCommitButton = new ToolStripButton();
            mCopyPromptButton = new ToolStripButton();
            mGitRootLabel = new Label();
            mFileFilterTextBox = new TextBox();
            mChangedFilesTree = new TreeView();
            mChangedFileCountLabel = new Label();
            mLeftPathLabel = new Label();
            mDirectionLabel = new Label();
            mRightPathLabel = new Label();
            mDiffSummaryLabel = new Label();
            mLeftEditor = new Scintilla();
            mRightEditor = new Scintilla();
            mIssueSummaryLabel = new Label();
            mIssuesGrid = new DataGridView();
            mSeverityColumn = new DataGridViewTextBoxColumn();
            mRegionColumn = new DataGridViewTextBoxColumn();
            mRuleIDColumn = new DataGridViewTextBoxColumn();
            mLineNumberColumn = new DataGridViewTextBoxColumn();
            mMessageColumn = new DataGridViewTextBoxColumn();
            SuspendLayout();
            mMainSplitContainer.SuspendLayout();
            mMainSplitContainer.Panel1.SuspendLayout();
            mMainSplitContainer.Panel2.SuspendLayout();
            mExplorerLayoutPanel.SuspendLayout();
            mContentLayoutPanel.SuspendLayout();
            mPathHeaderPanel.SuspendLayout();
            mIssueHeaderPanel.SuspendLayout();
            mCompareSplitContainer.SuspendLayout();
            mCompareSplitContainer.Panel1.SuspendLayout();
            mCompareSplitContainer.Panel2.SuspendLayout();
            ((ISupportInitialize)mIssuesGrid).BeginInit();
            ClientSize = new Size(1420, 860);
            MinimumSize = new Size(1120, 720);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = SystemColors.Control;
            VisualStylesMode = VisualStylesMode.Net11;
            KeyPreview = true;
            Name = "MainForm";
            Text = "RuleGuard  |  Code Quality & Diff";

            mMainSplitContainer.Dock = DockStyle.Fill;
            mMainSplitContainer.Location = new Point(0, 49);
            mMainSplitContainer.Name = "mMainSplitContainer";
            mMainSplitContainer.Orientation = Orientation.Vertical;
            mMainSplitContainer.Size = new Size(1420, 780);
            mMainSplitContainer.Panel1MinSize = 240;
            mMainSplitContainer.Panel2MinSize = 600;
            mMainSplitContainer.SplitterDistance = 320;
            mMainSplitContainer.TabIndex = 0;

            mExplorerLayoutPanel.ColumnCount = 1;
            mExplorerLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            mExplorerLayoutPanel.Dock = DockStyle.Fill;
            mExplorerLayoutPanel.Name = "mExplorerLayoutPanel";
            mExplorerLayoutPanel.Padding = new Padding(8);
            mExplorerLayoutPanel.RowCount = 4;
            mExplorerLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            mExplorerLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            mExplorerLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            mExplorerLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            mExplorerLayoutPanel.Size = new Size(316, 780);

            mGitRootLabel.AutoEllipsis = true;
            mGitRootLabel.Dock = DockStyle.Fill;
            mGitRootLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            mGitRootLabel.Name = "mGitRootLabel";
            mGitRootLabel.Text = "변경 파일";
            mGitRootLabel.TextAlign = ContentAlignment.MiddleLeft;

            mFileFilterTextBox.Dock = DockStyle.Fill;
            mFileFilterTextBox.Margin = new Padding(0, 3, 0, 5);
            mFileFilterTextBox.Name = "mFileFilterTextBox";
            mFileFilterTextBox.PlaceholderText = "변경 파일 필터";

            mChangedFilesTree.Dock = DockStyle.Fill;
            mChangedFilesTree.HideSelection = false;
            mChangedFilesTree.Name = "mChangedFilesTree";
            mChangedFilesTree.ShowNodeToolTips = true;

            mChangedFileCountLabel.Dock = DockStyle.Fill;
            mChangedFileCountLabel.Name = "mChangedFileCountLabel";
            mChangedFileCountLabel.Text = "Git 폴더를 열지 않았습니다.";
            mChangedFileCountLabel.TextAlign = ContentAlignment.MiddleLeft;

            mExplorerLayoutPanel.Controls.Add(mGitRootLabel, 0, 0);
            mExplorerLayoutPanel.Controls.Add(mFileFilterTextBox, 0, 1);
            mExplorerLayoutPanel.Controls.Add(mChangedFilesTree, 0, 2);
            mExplorerLayoutPanel.Controls.Add(mChangedFileCountLabel, 0, 3);
            mMainSplitContainer.Panel1.Controls.Add(mExplorerLayoutPanel);

            mContentLayoutPanel.ColumnCount = 1;
            mContentLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            mContentLayoutPanel.Dock = DockStyle.Fill;
            mContentLayoutPanel.Name = "mContentLayoutPanel";
            mContentLayoutPanel.Padding = new Padding(8);
            mContentLayoutPanel.RowCount = 4;
            mContentLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            mContentLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 70F));
            mContentLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            mContentLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
            mContentLayoutPanel.Size = new Size(1096, 780);

            mPathHeaderPanel.ColumnCount = 4;
            mPathHeaderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            mPathHeaderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
            mPathHeaderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            mPathHeaderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            mPathHeaderPanel.Dock = DockStyle.Fill;
            mPathHeaderPanel.Margin = new Padding(0, 0, 0, 5);
            mPathHeaderPanel.Name = "mPathHeaderPanel";
            mPathHeaderPanel.RowCount = 1;
            mPathHeaderPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            mLeftPathLabel.AutoEllipsis = true;
            mLeftPathLabel.BackColor = SystemColors.Window;
            mLeftPathLabel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            mLeftPathLabel.Dock = DockStyle.Fill;
            mLeftPathLabel.Name = "mLeftPathLabel";
            mLeftPathLabel.Padding = new Padding(9, 0, 9, 0);
            mLeftPathLabel.Text = "BEFORE / LEFT  ·  파일을 선택하세요";
            mLeftPathLabel.TextAlign = ContentAlignment.MiddleLeft;

            mDirectionLabel.Dock = DockStyle.Fill;
            mDirectionLabel.Font = new Font("Segoe UI", 14F, FontStyle.Bold, GraphicsUnit.Point);
            mDirectionLabel.Name = "mDirectionLabel";
            mDirectionLabel.Text = "↔";
            mDirectionLabel.TextAlign = ContentAlignment.MiddleCenter;

            mRightPathLabel.AutoEllipsis = true;
            mRightPathLabel.BackColor = SystemColors.Window;
            mRightPathLabel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            mRightPathLabel.Dock = DockStyle.Fill;
            mRightPathLabel.Name = "mRightPathLabel";
            mRightPathLabel.Padding = new Padding(9, 0, 9, 0);
            mRightPathLabel.Text = "AFTER / WORKING  ·  파일을 선택하세요";
            mRightPathLabel.TextAlign = ContentAlignment.MiddleLeft;

            mDiffSummaryLabel.Dock = DockStyle.Fill;
            mDiffSummaryLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            mDiffSummaryLabel.Name = "mDiffSummaryLabel";
            mDiffSummaryLabel.Text = "+0  −0  ~0";
            mDiffSummaryLabel.TextAlign = ContentAlignment.MiddleCenter;

            mPathHeaderPanel.Controls.Add(mLeftPathLabel, 0, 0);
            mPathHeaderPanel.Controls.Add(mDirectionLabel, 1, 0);
            mPathHeaderPanel.Controls.Add(mRightPathLabel, 2, 0);
            mPathHeaderPanel.Controls.Add(mDiffSummaryLabel, 3, 0);

            mCompareSplitContainer.Dock = DockStyle.Fill;
            mCompareSplitContainer.Name = "mCompareSplitContainer";
            mCompareSplitContainer.Orientation = Orientation.Vertical;
            mCompareSplitContainer.Size = new Size(1080, 520);
            mCompareSplitContainer.Panel1MinSize = 180;
            mCompareSplitContainer.Panel2MinSize = 180;
            mCompareSplitContainer.SplitterDistance = 535;
            mCompareSplitContainer.TabIndex = 1;

            mLeftEditor.BackColor = SystemColors.Window;
            mLeftEditor.BorderStyle = ScintillaNET.BorderStyle.None;
            mLeftEditor.Dock = DockStyle.Fill;
            mLeftEditor.Font = new Font("Cascadia Code", 10F, FontStyle.Regular, GraphicsUnit.Point);
            mLeftEditor.ForeColor = SystemColors.ControlText;
            mLeftEditor.HScrollBar = true;
            mLeftEditor.IndentWidth = 4;
            mLeftEditor.Name = "mLeftEditor";
            mLeftEditor.ScrollWidthTracking = true;
            mLeftEditor.TabWidth = 4;
            mLeftEditor.UseTabs = false;
            mLeftEditor.VScrollBar = true;
            mLeftEditor.WrapMode = WrapMode.None;

            mRightEditor.BackColor = SystemColors.Window;
            mRightEditor.BorderStyle = ScintillaNET.BorderStyle.None;
            mRightEditor.Dock = DockStyle.Fill;
            mRightEditor.Font = new Font("Cascadia Code", 10F, FontStyle.Regular, GraphicsUnit.Point);
            mRightEditor.ForeColor = SystemColors.ControlText;
            mRightEditor.HScrollBar = true;
            mRightEditor.IndentWidth = 4;
            mRightEditor.Name = "mRightEditor";
            mRightEditor.ScrollWidthTracking = true;
            mRightEditor.TabWidth = 4;
            mRightEditor.UseTabs = false;
            mRightEditor.VScrollBar = true;
            mRightEditor.WrapMode = WrapMode.None;

            mCompareSplitContainer.Panel1.Controls.Add(mLeftEditor);
            mCompareSplitContainer.Panel2.Controls.Add(mRightEditor);

            mIssueHeaderPanel.Dock = DockStyle.Fill;
            mIssueHeaderPanel.Name = "mIssueHeaderPanel";
            mIssueHeaderPanel.Padding = new Padding(0, 5, 0, 3);

            mIssueSummaryLabel.Dock = DockStyle.Fill;
            mIssueSummaryLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            mIssueSummaryLabel.Name = "mIssueSummaryLabel";
            mIssueSummaryLabel.Text = "RULEGUARD  ·  Git 변경 C# 파일의 수정 라인만 검사";
            mIssueSummaryLabel.TextAlign = ContentAlignment.MiddleLeft;
            mIssueHeaderPanel.Controls.Add(mIssueSummaryLabel);

            mIssuesGrid.AllowUserToAddRows = false;
            mIssuesGrid.AllowUserToDeleteRows = false;
            mIssuesGrid.AllowUserToResizeRows = false;
            mIssuesGrid.AutoGenerateColumns = false;
            mIssuesGrid.BackgroundColor = SystemColors.Window;
            mIssuesGrid.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            mIssuesGrid.ColumnHeadersHeight = 30;
            mIssuesGrid.Dock = DockStyle.Fill;
            mIssuesGrid.MultiSelect = true;
            mIssuesGrid.Name = "mIssuesGrid";
            mIssuesGrid.ReadOnly = true;
            mIssuesGrid.RowHeadersVisible = false;
            mIssuesGrid.RowTemplate.Height = 25;
            mIssuesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            mSeverityColumn.DataPropertyName = "Severity";
            mSeverityColumn.HeaderText = "수준";
            mSeverityColumn.Name = "mSeverityColumn";
            mSeverityColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            mSeverityColumn.Width = 76;

            mRegionColumn.DataPropertyName = "Region";
            mRegionColumn.HeaderText = "영역";
            mRegionColumn.Name = "mRegionColumn";
            mRegionColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            mRegionColumn.Width = 88;

            mRuleIDColumn.DataPropertyName = "RuleID";
            mRuleIDColumn.HeaderText = "규칙";
            mRuleIDColumn.Name = "mRuleIDColumn";
            mRuleIDColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            mRuleIDColumn.Width = 68;

            mLineNumberColumn.DataPropertyName = "LineNumber";
            mLineNumberColumn.HeaderText = "줄";
            mLineNumberColumn.Name = "mLineNumberColumn";
            mLineNumberColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            mLineNumberColumn.Width = 48;

            mMessageColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            mMessageColumn.DataPropertyName = "Message";
            mMessageColumn.HeaderText = "위반 내용";
            mMessageColumn.Name = "mMessageColumn";
            mMessageColumn.SortMode = DataGridViewColumnSortMode.NotSortable;

            mIssuesGrid.Columns.AddRange(new DataGridViewColumn[]
            {
                mSeverityColumn,
                mRegionColumn,
                mRuleIDColumn,
                mLineNumberColumn,
                mMessageColumn
            });

            mContentLayoutPanel.Controls.Add(mPathHeaderPanel, 0, 0);
            mContentLayoutPanel.Controls.Add(mCompareSplitContainer, 0, 1);
            mContentLayoutPanel.Controls.Add(mIssueHeaderPanel, 0, 2);
            mContentLayoutPanel.Controls.Add(mIssuesGrid, 0, 3);
            mMainSplitContainer.Panel2.Controls.Add(mContentLayoutPanel);

            mFileMenuItem.Name = "mFileMenuItem";
            mFileMenuItem.Text = "파일";
            mOpenLeftMenuItem.Name = "mOpenLeftMenuItem";
            mOpenLeftMenuItem.Text = "왼쪽 파일 열기…";
            mOpenLeftMenuItem.ShortcutKeyDisplayString = "Ctrl+O";
            mOpenLeftMenuItem.ShortcutKeys = Keys.Control | Keys.O;
            mOpenRightMenuItem.Name = "mOpenRightMenuItem";
            mOpenRightMenuItem.Text = "오른쪽 파일 열기…";
            mOpenGitMenuItem.Name = "mOpenGitMenuItem";
            mOpenGitMenuItem.Text = "Git 폴더 열기…";
            mFileSeparator.Name = "mFileSeparator";
            mSaveMenuItem.Name = "mSaveMenuItem";
            mSaveMenuItem.Text = "저장";
            mSaveMenuItem.ShortcutKeyDisplayString = "Ctrl+S";
            mSaveMenuItem.ShortcutKeys = Keys.Control | Keys.S;
            mCompareMenuItem.Name = "mCompareMenuItem";
            mCompareMenuItem.Text = "비교";
            mCompareMenuItem.ShortcutKeyDisplayString = "F5";
            mCompareMenuItem.ShortcutKeys = Keys.F5;
            mSwapSidesMenuItem.Name = "mSwapSidesMenuItem";
            mSwapSidesMenuItem.Text = "좌우 바꾸기";
            mFileExitSeparator.Name = "mFileExitSeparator";
            mExitMenuItem.Name = "mExitMenuItem";
            mExitMenuItem.Text = "종료";
            mFileMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                mOpenLeftMenuItem,
                mOpenRightMenuItem,
                mOpenGitMenuItem,
                mFileSeparator,
                mSaveMenuItem,
                mCompareMenuItem,
                mSwapSidesMenuItem,
                mFileExitSeparator,
                mExitMenuItem
            });

            mEditMenuItem.Name = "mEditMenuItem";
            mEditMenuItem.Text = "편집";
            mAddLeftLineMenuItem.Name = "mAddLeftLineMenuItem";
            mAddLeftLineMenuItem.Text = "줄 추가 (왼쪽)";
            mRemoveLeftLineMenuItem.Name = "mRemoveLeftLineMenuItem";
            mRemoveLeftLineMenuItem.Text = "줄 삭제 (왼쪽)";
            mAddRightLineMenuItem.Name = "mAddRightLineMenuItem";
            mAddRightLineMenuItem.Text = "줄 추가 (오른쪽)";
            mRemoveRightLineMenuItem.Name = "mRemoveRightLineMenuItem";
            mRemoveRightLineMenuItem.Text = "줄 삭제 (오른쪽)";
            mEditSeparator.Name = "mEditSeparator";
            mCopySelectionMenuItem.Name = "mCopySelectionMenuItem";
            mCopySelectionMenuItem.Text = "선택 행 복사";
            mCopySelectionMenuItem.ShortcutKeyDisplayString = "Ctrl+C";
            mCopySelectionMenuItem.ShortcutKeys = Keys.Control | Keys.C;
            mSelectAllMenuItem.Name = "mSelectAllMenuItem";
            mSelectAllMenuItem.Text = "전체 행 선택";
            mSelectAllMenuItem.ShortcutKeyDisplayString = "Ctrl+A";
            mSelectAllMenuItem.ShortcutKeys = Keys.Control | Keys.A;
            mEditMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                mAddLeftLineMenuItem,
                mRemoveLeftLineMenuItem,
                mAddRightLineMenuItem,
                mRemoveRightLineMenuItem,
                mEditSeparator,
                mCopySelectionMenuItem,
                mSelectAllMenuItem
            });

            mGitMenuItem.Name = "mGitMenuItem";
            mGitMenuItem.Text = "Git";
            mRefreshGitMenuItem.Name = "mRefreshGitMenuItem";
            mRefreshGitMenuItem.Text = "변경 파일 새로 고침";
            mStageGitMenuItem.Name = "mStageGitMenuItem";
            mStageGitMenuItem.Text = "선택 파일 스테이징";
            mCommitGitMenuItem.Name = "mCommitGitMenuItem";
            mCommitGitMenuItem.Text = "스테이징 항목 커밋…";
            mGitMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                mRefreshGitMenuItem,
                mStageGitMenuItem,
                mCommitGitMenuItem
            });

            mViewMenuItem.Name = "mViewMenuItem";
            mViewMenuItem.Text = "탐색";
            mPreviousDifferenceMenuItem.Name = "mPreviousDifferenceMenuItem";
            mPreviousDifferenceMenuItem.Text = "이전 차이";
            mPreviousDifferenceMenuItem.ShortcutKeyDisplayString = "Shift+F7";
            mPreviousDifferenceMenuItem.ShortcutKeys = Keys.Shift | Keys.F7;
            mNextDifferenceMenuItem.Name = "mNextDifferenceMenuItem";
            mNextDifferenceMenuItem.Text = "다음 차이";
            mNextDifferenceMenuItem.ShortcutKeyDisplayString = "F7";
            mNextDifferenceMenuItem.ShortcutKeys = Keys.F7;
            mViewMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                mPreviousDifferenceMenuItem,
                mNextDifferenceMenuItem
            });

            mQualityMenuItem.Name = "mQualityMenuItem";
            mQualityMenuItem.Text = "품질";
            mAnalyzeMenuItem.Name = "mAnalyzeMenuItem";
            mAnalyzeMenuItem.Text = "선택 파일 분석";
            mCopyPromptMenuItem.Name = "mCopyPromptMenuItem";
            mCopyPromptMenuItem.Text = "AI 수정 요청문 복사";
            mQualityMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                mAnalyzeMenuItem,
                mCopyPromptMenuItem
            });

            mMainMenuStrip.Dock = DockStyle.Top;
            mMainMenuStrip.Items.AddRange(new ToolStripItem[]
            {
                mFileMenuItem,
                mEditMenuItem,
                mGitMenuItem,
                mViewMenuItem,
                mQualityMenuItem
            });
            mMainMenuStrip.Name = "mMainMenuStrip";
            MainMenuStrip = mMainMenuStrip;

            mMainToolStrip.Dock = DockStyle.Top;
            mMainToolStrip.GripStyle = ToolStripGripStyle.Hidden;
            mMainToolStrip.ImageScalingSize = new Size(16, 16);
            mMainToolStrip.Name = "mMainToolStrip";
            mMainToolStrip.Padding = new Padding(8, 4, 8, 4);

            mOpenLeftButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mOpenLeftButton.Name = "mOpenLeftButton";
            mOpenLeftButton.Text = "왼쪽 열기";
            mOpenLeftButton.ToolTipText = "기준 파일 열기";
            mOpenLeftButton.AutoToolTip = true;
            mOpenLeftButton.Margin = new Padding(2, 0, 2, 0);

            mOpenRightButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mOpenRightButton.Name = "mOpenRightButton";
            mOpenRightButton.Text = "오른쪽 열기";
            mOpenRightButton.ToolTipText = "작업 파일 열기";
            mOpenRightButton.AutoToolTip = true;
            mOpenRightButton.Margin = new Padding(2, 0, 2, 0);

            mOpenGitButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mOpenGitButton.Name = "mOpenGitButton";
            mOpenGitButton.Text = "Git 폴더";
            mOpenGitButton.ToolTipText = "Git 저장소 변경 파일 열기";
            mOpenGitButton.AutoToolTip = true;
            mOpenGitButton.Margin = new Padding(2, 0, 2, 0);

            mToolStripSeparator1.Name = "mToolStripSeparator1";

            mRefreshButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mRefreshButton.Name = "mRefreshButton";
            mRefreshButton.Text = "새로 고침";
            mRefreshButton.ToolTipText = "Git 변경 파일 새로 고침";
            mRefreshButton.AutoToolTip = true;
            mRefreshButton.Margin = new Padding(2, 0, 2, 0);

            mCompareButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mCompareButton.Name = "mCompareButton";
            mCompareButton.Text = "비교  F5";
            mCompareButton.ToolTipText = "두 파일 다시 비교";
            mCompareButton.AutoToolTip = true;
            mCompareButton.Margin = new Padding(2, 0, 2, 0);

            mSaveButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mSaveButton.Name = "mSaveButton";
            mSaveButton.Text = "저장  Ctrl+S";
            mSaveButton.ToolTipText = "편집 내용을 파일에 저장";
            mSaveButton.AutoToolTip = true;
            mSaveButton.Margin = new Padding(2, 0, 2, 0);

            mToolStripSeparator2.Name = "mToolStripSeparator2";

            mAddLineButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mAddLineButton.Name = "mAddLineButton";
            mAddLineButton.Text = "줄 +";
            mAddLineButton.ToolTipText = "오른쪽 파일에 줄 추가";
            mAddLineButton.AutoToolTip = true;
            mAddLineButton.Margin = new Padding(2, 0, 2, 0);

            mRemoveLineButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mRemoveLineButton.Name = "mRemoveLineButton";
            mRemoveLineButton.Text = "줄 −";
            mRemoveLineButton.ToolTipText = "오른쪽 선택 줄 삭제";
            mRemoveLineButton.AutoToolTip = true;
            mRemoveLineButton.Margin = new Padding(2, 0, 2, 0);

            mPreviousButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mPreviousButton.Name = "mPreviousButton";
            mPreviousButton.Text = "이전 차이";
            mPreviousButton.ToolTipText = "Shift+F7";
            mPreviousButton.AutoToolTip = true;
            mPreviousButton.Margin = new Padding(2, 0, 2, 0);

            mNextButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mNextButton.Name = "mNextButton";
            mNextButton.Text = "다음 차이";
            mNextButton.ToolTipText = "F7";
            mNextButton.AutoToolTip = true;
            mNextButton.Margin = new Padding(2, 0, 2, 0);

            mToolStripSeparator3.Name = "mToolStripSeparator3";

            mStageButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mStageButton.Name = "mStageButton";
            mStageButton.Text = "선택 파일 스테이징";
            mStageButton.ToolTipText = "선택한 파일만 Index에 추가";
            mStageButton.AutoToolTip = true;
            mStageButton.Margin = new Padding(2, 0, 2, 0);

            mCommitButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mCommitButton.Name = "mCommitButton";
            mCommitButton.Text = "커밋…";
            mCommitButton.ToolTipText = "스테이징된 변경 사항 커밋";
            mCommitButton.AutoToolTip = true;
            mCommitButton.Margin = new Padding(2, 0, 2, 0);

            mCopyPromptButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            mCopyPromptButton.Name = "mCopyPromptButton";
            mCopyPromptButton.Text = "AI 수정 요청문 복사";
            mCopyPromptButton.ToolTipText = "선택 위반의 수정 프롬프트 복사";
            mCopyPromptButton.AutoToolTip = true;
            mCopyPromptButton.Margin = new Padding(2, 0, 2, 0);

            mMainToolStrip.Items.AddRange(new ToolStripItem[]
            {
                mOpenLeftButton,
                mOpenRightButton,
                mOpenGitButton,
                mToolStripSeparator1,
                mRefreshButton,
                mCompareButton,
                mSaveButton,
                mToolStripSeparator2,
                mAddLineButton,
                mRemoveLineButton,
                mPreviousButton,
                mNextButton,
                mToolStripSeparator3,
                mStageButton,
                mCommitButton,
                mCopyPromptButton
            });

            mMainStatusStrip.Dock = DockStyle.Bottom;
            mMainStatusStrip.Name = "mMainStatusStrip";
            mMainStatusStrip.Padding = new Padding(8, 2, 8, 2);
            mMainStatusStrip.SizingGrip = false;
            mStatusLabel.Name = "mStatusLabel";
            mStatusLabel.Text = "파일 두 개를 열거나 Git 폴더를 선택하세요.";
            mMainStatusStrip.Items.Add(mStatusLabel);

            KeyDown += MainForm_KeyDown;
            FormClosing += MainForm_FormClosing;
            mOpenLeftMenuItem.Click += openLeftCommand_Click;
            mOpenRightMenuItem.Click += openRightCommand_Click;
            mOpenGitMenuItem.Click += openGitCommand_Click;
            mSaveMenuItem.Click += saveCommand_Click;
            mCompareMenuItem.Click += compareCommand_Click;
            mSwapSidesMenuItem.Click += swapSidesCommand_Click;
            mExitMenuItem.Click += closeFormCommand_Click;
            mAddLeftLineMenuItem.Click += addLeftLineCommand_Click;
            mRemoveLeftLineMenuItem.Click += removeLeftLineCommand_Click;
            mAddRightLineMenuItem.Click += addRightLineCommand_Click;
            mRemoveRightLineMenuItem.Click += removeRightLineCommand_Click;
            mCopySelectionMenuItem.Click += copySelectionCommand_Click;
            mSelectAllMenuItem.Click += selectAllCommand_Click;
            mRefreshGitMenuItem.Click += refreshGitCommand_Click;
            mStageGitMenuItem.Click += stageGitCommand_Click;
            mCommitGitMenuItem.Click += commitGitCommand_Click;
            mPreviousDifferenceMenuItem.Click += previousDifferenceCommand_Click;
            mNextDifferenceMenuItem.Click += nextDifferenceCommand_Click;
            mAnalyzeMenuItem.Click += analyzeCommand_Click;
            mCopyPromptMenuItem.Click += copyPromptCommand_Click;
            mOpenLeftButton.Click += openLeftCommand_Click;
            mOpenRightButton.Click += openRightCommand_Click;
            mOpenGitButton.Click += openGitCommand_Click;
            mRefreshButton.Click += refreshGitCommand_Click;
            mCompareButton.Click += compareCommand_Click;
            mSaveButton.Click += saveCommand_Click;
            mAddLineButton.Click += addRightLineCommand_Click;
            mRemoveLineButton.Click += removeRightLineCommand_Click;
            mPreviousButton.Click += previousDifferenceCommand_Click;
            mNextButton.Click += nextDifferenceCommand_Click;
            mStageButton.Click += stageGitCommand_Click;
            mCommitButton.Click += commitGitCommand_Click;
            mCopyPromptButton.Click += copyPromptCommand_Click;
            mFileFilterTextBox.TextChanged += FileFilterTextBox_TextChanged;
            mChangedFilesTree.AfterSelect += ChangedFilesTree_AfterSelect;
            mLeftEditor.TextChanged += Scintilla_TextChanged;
            mRightEditor.TextChanged += Scintilla_TextChanged;
            mLeftEditor.UpdateUI += Scintilla_UpdateUI;
            mRightEditor.UpdateUI += Scintilla_UpdateUI;
            mIssuesGrid.CellDoubleClick += IssuesGrid_CellDoubleClick;
            mIssuesGrid.CellFormatting += IssuesGrid_CellFormatting;

            Controls.Add(mMainSplitContainer);
            Controls.Add(mMainStatusStrip);
            Controls.Add(mMainToolStrip);
            Controls.Add(mMainMenuStrip);
            mCompareSplitContainer.Panel1.ResumeLayout(false);
            mCompareSplitContainer.Panel2.ResumeLayout(false);
            mCompareSplitContainer.ResumeLayout(false);
            mIssueHeaderPanel.ResumeLayout(false);
            mPathHeaderPanel.ResumeLayout(false);
            mContentLayoutPanel.ResumeLayout(false);
            mExplorerLayoutPanel.ResumeLayout(false);
            mMainSplitContainer.Panel1.ResumeLayout(false);
            mMainSplitContainer.Panel2.ResumeLayout(false);
            mMainSplitContainer.ResumeLayout(false);
            ((ISupportInitialize)mIssuesGrid).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        private IContainer? components;
        private SplitContainer mMainSplitContainer = null!;
        private SplitContainer mCompareSplitContainer = null!;
        private TableLayoutPanel mExplorerLayoutPanel = null!;
        private TableLayoutPanel mContentLayoutPanel = null!;
        private TableLayoutPanel mPathHeaderPanel = null!;
        private Panel mIssueHeaderPanel = null!;
        private MenuStrip mMainMenuStrip = null!;
        private ToolStrip mMainToolStrip = null!;
        private StatusStrip mMainStatusStrip = null!;
        private ToolStripStatusLabel mStatusLabel = null!;
        private ToolStripMenuItem mFileMenuItem = null!;
        private ToolStripMenuItem mOpenLeftMenuItem = null!;
        private ToolStripMenuItem mOpenRightMenuItem = null!;
        private ToolStripMenuItem mOpenGitMenuItem = null!;
        private ToolStripSeparator mFileSeparator = null!;
        private ToolStripMenuItem mSaveMenuItem = null!;
        private ToolStripMenuItem mCompareMenuItem = null!;
        private ToolStripMenuItem mSwapSidesMenuItem = null!;
        private ToolStripSeparator mFileExitSeparator = null!;
        private ToolStripMenuItem mExitMenuItem = null!;
        private ToolStripMenuItem mEditMenuItem = null!;
        private ToolStripMenuItem mAddLeftLineMenuItem = null!;
        private ToolStripMenuItem mRemoveLeftLineMenuItem = null!;
        private ToolStripMenuItem mAddRightLineMenuItem = null!;
        private ToolStripMenuItem mRemoveRightLineMenuItem = null!;
        private ToolStripSeparator mEditSeparator = null!;
        private ToolStripMenuItem mCopySelectionMenuItem = null!;
        private ToolStripMenuItem mSelectAllMenuItem = null!;
        private ToolStripMenuItem mGitMenuItem = null!;
        private ToolStripMenuItem mRefreshGitMenuItem = null!;
        private ToolStripMenuItem mStageGitMenuItem = null!;
        private ToolStripMenuItem mCommitGitMenuItem = null!;
        private ToolStripMenuItem mViewMenuItem = null!;
        private ToolStripMenuItem mPreviousDifferenceMenuItem = null!;
        private ToolStripMenuItem mNextDifferenceMenuItem = null!;
        private ToolStripMenuItem mQualityMenuItem = null!;
        private ToolStripMenuItem mAnalyzeMenuItem = null!;
        private ToolStripMenuItem mCopyPromptMenuItem = null!;
        private ToolStripButton mOpenLeftButton = null!;
        private ToolStripButton mOpenRightButton = null!;
        private ToolStripButton mOpenGitButton = null!;
        private ToolStripSeparator mToolStripSeparator1 = null!;
        private ToolStripButton mRefreshButton = null!;
        private ToolStripButton mCompareButton = null!;
        private ToolStripButton mSaveButton = null!;
        private ToolStripSeparator mToolStripSeparator2 = null!;
        private ToolStripButton mAddLineButton = null!;
        private ToolStripButton mRemoveLineButton = null!;
        private ToolStripButton mPreviousButton = null!;
        private ToolStripButton mNextButton = null!;
        private ToolStripSeparator mToolStripSeparator3 = null!;
        private ToolStripButton mStageButton = null!;
        private ToolStripButton mCommitButton = null!;
        private ToolStripButton mCopyPromptButton = null!;
        private Label mGitRootLabel = null!;
        private TextBox mFileFilterTextBox = null!;
        private TreeView mChangedFilesTree = null!;
        private Label mChangedFileCountLabel = null!;
        private Label mLeftPathLabel = null!;
        private Label mDirectionLabel = null!;
        private Label mRightPathLabel = null!;
        private Label mDiffSummaryLabel = null!;
        private Scintilla mLeftEditor = null!;
        private Scintilla mRightEditor = null!;
        private Label mIssueSummaryLabel = null!;
        private DataGridView mIssuesGrid = null!;
        private DataGridViewTextBoxColumn mSeverityColumn = null!;
        private DataGridViewTextBoxColumn mRegionColumn = null!;
        private DataGridViewTextBoxColumn mRuleIDColumn = null!;
        private DataGridViewTextBoxColumn mLineNumberColumn = null!;
        private DataGridViewTextBoxColumn mMessageColumn = null!;
    }
}
