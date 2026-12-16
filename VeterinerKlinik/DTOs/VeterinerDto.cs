namespace VeterinerKlinik.DTOs
{
    public class VeterinerDto
    {
        public string Id { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? UzmanlikAlani { get; set; }
        public List<string> VerebildigiHizmetler { get; set; } = new();
    }
}