using VeterinerKlinik.DTOs;

namespace VeterinerKlinik.Services
{
    public interface IRaporService
    {
        Task<List<VeterinerDto>> VeterinerleriFiltreleAsync(string? uzmanlik);
        Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync();
    }
}