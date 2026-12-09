using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Models
{
    public enum RandevuDurumu
    {
        Bekliyor = 0,
        Onaylandi = 1,
        Reddedildi = 2,
        Tamamlandi = 3
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public DateTime RandevuBaslangic { get; set; }

        public DateTime RandevuBitis { get; set; } // RandevuBaslangic + Hizmet.SureDakika

        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        public string? MuayeneNotu { get; set; } //hekim doldurur

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        public int HizmetId { get; set; }
        public Hizmet Hizmet { get; set; } = null!;

        [Required]
        public string VeterinerId { get; set; } = string.Empty;
        public ApplicationUser Veteriner { get; set; } = null!;
    }
}