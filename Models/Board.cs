using System.ComponentModel.DataAnnotations;

namespace RealtimeKanban.Models
{
    public class Board
    {
        public int BoardId { get; set; }

        [Required(ErrorMessage = "Board title is required.")]
        [StringLength(120, ErrorMessage = "Title is too long.")]
        public string Title { get; set; } = string.Empty;

        public int OwnerId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
