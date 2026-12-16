using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.DTOs
{
    public class RandevuOlusturRequestDto
    {
        [Required]
        public int EvcilHayvanId { get; set; }

        [Required]
        public int HizmetId { get; set; }

        [Required]
        public string VeterinerId { get; set; } = string.Empty;

        [Required]
        public DateTime BaslangicZamani { get; set; }
    }

    public class RandevuSonucDto
    {
        public int RandevuId { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string Mesaj { get; set; } = string.Empty;
    }
}