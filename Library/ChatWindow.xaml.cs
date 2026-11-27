using Library.Models;
using Library.ViewModels;
using System.Collections.Generic;
using System.Windows;

namespace Library
{
    public partial class ChatWindow : Window
    {
        public ChatWindow(IEnumerable<BookModel> books)
        {
            InitializeComponent();
            DataContext = new ChatWindowViewModel(books);
        }
    }
}
