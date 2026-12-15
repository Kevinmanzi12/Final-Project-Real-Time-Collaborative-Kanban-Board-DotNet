namespace RealtimeKanban.Models
{
    public class KanbanBoardViewModel
    {
        public Board Board { get; set; } = new Board();
        public List<BoardColumn> Columns { get; set; } = new List<BoardColumn>();
        public List<BoardMember> Members { get; set; } = new List<BoardMember>();
        public List<ActivityLog> Activities { get; set; } = new List<ActivityLog>();
        public Card NewCard { get; set; } = new Card();
        public string CurrentUserRole { get; set; } = "Viewer";
        public int CurrentUserId { get; set; }
    }
}
