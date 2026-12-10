namespace VeterinerKlinik.DTOs
{
    public class UygunSaatDto
    {
        public string VeterinerId { get; set; } = string.Empty;
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string? UzmanlikAlani { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public string SaatAraligi => $"{Baslangic:HH:mm} - {Bitis:HH:mm}";
    }
}
