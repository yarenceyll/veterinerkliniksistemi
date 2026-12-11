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
            //sadece giriş yapan üyeye ait hayvanın aşı kayıtlarını getir
            return await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan.SahipId == uyeId &&
                            a.EvcilHayvan.Ad.ToLower() == hayvanAdi.ToLower())
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiBilgiDto
                {
                    HayvanAdi = a.EvcilHayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    BirSonrakiDozTarihi = a.BirSonrakiDozTarihi
                })
                .ToListAsync();
        }
    }
}
