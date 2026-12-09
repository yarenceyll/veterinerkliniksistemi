using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty; 

        [StringLength(50)]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Range(0.01, 200, ErrorMessage = "Geçerli bir kilo giriniz.")]
        public double Kilo { get; set; }

        public string? FotografYolu { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser Sahip { get; set; } = null!;

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}