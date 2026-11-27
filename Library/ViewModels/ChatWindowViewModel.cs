using Library.Helper;
using Library.Models;
using Library.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace Library.ViewModels
{
    public class ChatWindowViewModel : INotifyPropertyChanged
    {
        private readonly List<BookModel> _books;
        private readonly OpenAiChatService _chatService = new OpenAiChatService();
        private readonly List<ChatMessage> _conversation = new List<ChatMessage>();
        private string _userInput = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isSending;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<ChatMessage> Messages { get; } = new ObservableCollection<ChatMessage>();
        public ICommand SendMessageCommand { get; }

        public string UserInput
        {
            get => _userInput;
            set
            {
                if (_userInput != value)
                {
                    _userInput = value;
                    OnPropertyChanged(nameof(UserInput));
                }
            }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            private set
            {
                if (_errorMessage != value)
                {
                    _errorMessage = value;
                    OnPropertyChanged(nameof(ErrorMessage));
                }
            }
        }

        public string StatusMessage => _isSending ? "AI răspunde..." : "Răspunsurile sunt generate pe baza catalogului.";

        public ChatWindowViewModel(IEnumerable<BookModel> books)
        {
            _books = books.ToList();
            SendMessageCommand = new RelayCommand(async () => await SendMessageAsync(), () => !_isSending);
            Messages.Add(new ChatMessage(
                "Asistent AI",
                "assistant",
                "Bună! Întreabă-mă despre titlurile, autorii, genurile, prețurile sau disponibilitatea cărților din catalog."));
        }

        private async Task SendMessageAsync()
        {
            var question = UserInput.Trim();
            if (string.IsNullOrWhiteSpace(question) || _isSending)
            {
                return;
            }

            UserInput = string.Empty;
            ErrorMessage = string.Empty;
            _isSending = true;
            OnPropertyChanged(nameof(StatusMessage));
            CommandManager.InvalidateRequerySuggested();

            var userMessage = new ChatMessage("Tu", "user", question);
            Messages.Add(userMessage);
            _conversation.Add(userMessage);

            try
            {
                var reply = await _chatService.GetReplyAsync(_books, _conversation);
                var assistantMessage = new ChatMessage("Asistent AI", "assistant", reply);
                Messages.Add(assistantMessage);
                _conversation.Add(assistantMessage);
            }
            catch (Exception exception) when (
                exception is InvalidOperationException ||
                exception is HttpRequestException ||
                exception is TaskCanceledException ||
                exception is System.Text.Json.JsonException)
            {
                ErrorMessage = exception.Message;
            }
            finally
            {
                _isSending = false;
                OnPropertyChanged(nameof(StatusMessage));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
