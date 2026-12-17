using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.DTOs;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class RaporService : IRaporService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RaporService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // LINQ ile tüm veterinerleri DTO olarak döner
        public async Task<List<VeterinerDto>> VeterinerleriFiltreleAsync(string? uzmanlik)
        {
            var vetUsers = await _userManager.GetUsersInRoleAsync("Veteriner");
            var vetIds = vetUsers.Select(v => v.Id).ToList();

            var sorgu = _context.Users
                .Include(u => u.VerebildigiHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Where(u => vetIds.Contains(u.Id));

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                sorgu = sorgu.Where(u => u.UzmanlikAlani != null &&
                                         u.UzmanlikAlani.ToLower().Contains(uzmanlik.ToLower()));
            }

            return await sorgu
                .Select(u => new VeterinerDto
                {
                    Id = u.Id,
                    AdSoyad = u.AdSoyad,
                    Email = u.Email ?? string.Empty,
                    UzmanlikAlani = u.UzmanlikAlani,
                    VerebildigiHizmetler = u.VerebildigiHizmetler.Select(vh => vh.Hizmet.Ad).ToList()
                })
                .ToListAsync();
        }

        // LINQ GroupBy ile hizmet türüne göre randevu sayısı ve ciro raporu
        public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync()
        {
            return await _context.Randevular
                .Include(r => r.Hizmet)
                .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
                .Select(g => new HizmetCiroRaporDto
                {
                    HizmetId = g.Key.HizmetId,
                    HizmetAdi = g.Key.Ad,
                    ToplamRandevuSayisi = g.Count(),
                    OnayliVeyaTamamlananSayisi = g.Count(r =>
                        r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi),
                    ToplamCiro = g
                        .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                        .Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ToListAsync();
        }
    }
}
