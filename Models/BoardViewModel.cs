namespace RealtimeKanban.Models
{
    public class BoardViewModel
    {
        public Board Board { get; set; } = new Board();
        public List<Board> Boards { get; set; } = new List<Board>();
        public bool IsEdit { get; set; }
    }
}
