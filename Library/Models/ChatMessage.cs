namespace Library.Models
{
    public class ChatMessage
    {
        public string Speaker { get; set; }
        public string Role { get; set; }
        public string Content { get; set; }

        public ChatMessage(string speaker, string role, string content)
        {
            Speaker = speaker;
            Role = role;
            Content = content;
        }
    }
}
