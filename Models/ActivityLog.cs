namespace RealtimeKanban.Models
{
    public class ActivityLog
    {
        public int LogId { get; set; }
        public int BoardId { get; set; }
        public int? CardId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
