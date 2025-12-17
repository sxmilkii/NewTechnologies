using System.Windows;

namespace NewTechnologies
{
    public partial class SalesHistoryWindow : Window
    {
        public SalesHistoryWindow(string historyText, string partnerName)
        {
            InitializeComponent();

            Title = $"История продаж - {partnerName}";
            TitleText.Text = $"История продаж партнера: {partnerName}";
            HistoryTextBox.Text = historyText;
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(HistoryTextBox.Text);
            MessageBox.Show("Текст скопирован в буфер обмена", "Успешно",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}