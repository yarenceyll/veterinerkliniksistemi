namespace VeterinerKlinik.DTOs
{
    public class AsiBilgiDto
    {
        public string HayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? BirSonrakiDozTarihi { get; set; }
        public bool YaklasiyorMu => BirSonrakiDozTarihi.HasValue && BirSonrakiDozTarihi.Value >= DateTime.Today;
    }
}
