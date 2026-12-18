using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.DTOs
{
    public class VeterinerEditViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Display(Name = "Uzmanlık Alanı")]
        [StringLength(150)]
        public string? UzmanlikAlani { get; set; }

        public List<int> SeciliHizmetIds { get; set; } = new();
    }
}