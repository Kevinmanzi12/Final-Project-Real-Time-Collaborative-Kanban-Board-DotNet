namespace RealtimeKanban.Models
{
    public class BoardMember
    {
        public int MemberId { get; set; }
        public int BoardId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "Viewer"; // Owner, Editor, Viewer
    }
}
