using Library.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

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

        private async void BooksListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var item = ItemsControl.ContainerFromElement(
                BooksListView,
                e.OriginalSource as DependencyObject) as ListViewItem;

            if (item?.DataContext is Library.Models.BookModel book &&
                DataContext is MainWindowViewModel viewModel)
            {
                await viewModel.OpenBookSummaryAsync(book);
            }
        }
    }
}