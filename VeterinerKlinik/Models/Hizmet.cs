using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinik.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Display(Name = "Hizmet Adı")]
        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [Display(Name = "Açıklama")]
        [StringLength(500)]
        public string Aciklama { get; set; } = string.Empty;

        [Display(Name = "Süre (Dakika)")]
        [Required(ErrorMessage = "Doldurulması zorunlu alan.")]
        [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
        public int SureDakika { get; set; }

        [Display(Name = "Ücret (₺)")]
        [Required(ErrorMessage = "Doldurulması zorunlu alan.")]
        [Column(TypeName = "decimal(18, 2)")]
        [Range(0, 100000)]
        public decimal Ucret { get; set; }

        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    }
}
