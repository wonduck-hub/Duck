using System.Windows;

namespace DuckTrace
{
    public partial class SuppressDialog : Window
    {
        private const int DEFAULT_EXPIRE_DAYS = 90;

        public string Reason { get; private set; } = string.Empty;
        public string OwnerName { get; private set; } = string.Empty;
        public string Expires { get; private set; } = string.Empty;

        public SuppressDialog(string target)
        {
            InitializeComponent();
            TargetText.Text = target;
            OwnerText.Text = Environment.UserName;
            ExpiresText.Text = DateTime.Today.AddDays(DEFAULT_EXPIRE_DAYS).ToString(SuppressionStore.DATE_FORMAT);
            Loaded += (sender, args) => ReasonText.Focus();
        }

        private void confirm(object sender, RoutedEventArgs args)
        {
            string reason = ReasonText.Text.Trim();
            string expires = ExpiresText.Text.Trim();
            if (reason.Length == 0)
            {
                ErrorText.Text = "사유를 입력하세요.";
                return;
            }
            if (!SuppressionStore.IsValidExpires(expires))
            {
                ErrorText.Text = $"만료일은 {SuppressionStore.DATE_FORMAT} 형식이어야 합니다.";
                return;
            }

            Reason = reason;
            OwnerName = OwnerText.Text.Trim();
            Expires = expires;
            DialogResult = true;
        }
    }
}
