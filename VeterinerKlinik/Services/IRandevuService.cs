using VeterinerKlinik.DTOs;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public interface IRandevuService
    {
        Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            string uyeId, int evcilHayvanId, int hizmetId, string veterinerId, DateTime baslangicZamani);
    }
}
