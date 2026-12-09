namespace VeterinerKlinik.Models
{
    public class VeterinerHizmet
    {
        public string VeterinerId { get; set; } = string.Empty;
        public ApplicationUser Veteriner { get; set; } = null;

        public int HizmetId { get; set; }
        public Hizmet Hizmet { get; set; } = null;
    }
}
