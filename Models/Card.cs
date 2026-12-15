using System.ComponentModel.DataAnnotations;

namespace RealtimeKanban.Models
{
    public class Card
    {
        public int CardId { get; set; }
        public int ColumnId { get; set; }
        public int BoardId { get; set; }

        [Required(ErrorMessage = "Card title is required.")]
        [StringLength(150, ErrorMessage = "Title is too long.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Description is too long.")]
        public string Description { get; set; } = string.Empty;

        public int Position { get; set; }
        public int? AssigneeId { get; set; }
        public string AssigneeName { get; set; } = string.Empty;

        // Used for optimistic concurrency check
        public int Version { get; set; } = 1;

        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
