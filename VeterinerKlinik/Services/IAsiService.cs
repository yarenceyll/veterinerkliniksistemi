using VeterinerKlinik.DTOs;

namespace VeterinerKlinik.Services
{
    public interface IAsiService
    {
        Task<List<AsiBilgiDto>> HayvanAsiTakvimiGetirAsync(string uyeId, string hayvanAdi);
    }
}
