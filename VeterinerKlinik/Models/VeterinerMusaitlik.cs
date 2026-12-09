using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }

        [Required]
        public string? VeterinerId { get; set; }
        public ApplicationUser Veteriner { get; set; } = null;

        [Required]
        public DayOfWeek Gun { get; set; }

        [Required]
        public TimeSpan BaslangicSaati { get; set; }

        [Required]
        public TimeSpan BitisSaati { get; set; }
    }
}
