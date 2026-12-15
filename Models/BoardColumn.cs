using System.ComponentModel.DataAnnotations;

namespace RealtimeKanban.Models
{
    public class BoardColumn
    {
        public int ColumnId { get; set; }
        public int BoardId { get; set; }

        [Required(ErrorMessage = "Column title is required.")]
        [StringLength(80, ErrorMessage = "Title is too long.")]
        public string Title { get; set; } = string.Empty;

        public int OrderIndex { get; set; }

        public List<Card> Cards { get; set; } = new List<Card>();
    }
}
