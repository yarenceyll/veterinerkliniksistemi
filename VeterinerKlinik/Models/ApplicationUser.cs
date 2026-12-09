using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        //sadece veteriner rolündeki userlar için doldurulacak  alanlar
        [StringLength(150)]
        public string? UzmanlikAlani { get; set; }

        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
        public ICollection<VeterinerHizmet> VerebildigiHizmetler { get; set; } = new List<VeterinerHizmet>();
        public ICollection<VeterinerMusaitlik> MusaitlikSaatleri { get; set; } = new List<VeterinerMusaitlik>();
        public ICollection<Randevu> VeterinerRandevulari { get; set; } = new List<Randevu>();
    }
}
