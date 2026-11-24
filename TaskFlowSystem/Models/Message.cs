using System;

namespace TaskFlowSystem.Models
{
    public class Message
    {
        public string SenderName { get; set; }
        public string MessageText { get; set; }
        public DateTime SentAt { get; set; }
        public bool IsMine { get; set; }
    }
}
