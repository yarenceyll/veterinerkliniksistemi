using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.DTOs;

namespace VeterinerKlinik.Services
{
    public class AsiService : IAsiService
    {
        private readonly ApplicationDbContext _context;
        public AsiService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<AsiBilgiDto>> HayvanAsiTakvimiGetirAsync(string uyeId, string hayvanAdi)
        {

        }
    }
}
