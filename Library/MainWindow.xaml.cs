using Library.ViewModels;
using System.Windows;

namespace Library
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            DataContext = new MainWindowViewModel();
        }

        private void OpenAiChat_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                var chatWindow = new ChatWindow(viewModel.Books)
                {
                    Owner = this
                };
                chatWindow.ShowDialog();
            }
        }
    }
}