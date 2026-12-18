using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevularController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        //role göre randevu listeleme
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            IQueryable<Randevu> sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner);

            if (User.IsInRole("Admin")) 
            {
                //admin tüm randevuları görür
            }
            else if (User.IsInRole("Veteriner"))
            {
                //veteriner sadeece kendi randevyularını görür
                sorgu = sorgu.Where(r => r.VeterinerId == userId);
            }
            else
            {
                //üye sadece kendi hayvanlarının randevularını gçörür
                sorgu = sorgu.Where(r => r.EvcilHayvan.SahipId == userId);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuBaslangic)
                .ToListAsync();

            return View(randevular);
        }

        //randevu alma sayfası GET
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId)
                .ToListAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();

            return View();
        }

        //seçilen hizmet ve tarih için boş hekim ve saatleri json döner
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
        {
            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId,tarih);
            return Json(saatler);
        }

        //randveu kaydetme POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int evcilHayvanId, int hizmetId,string veterinerId, DateTime baslangicZamani)
        {
            var userId = _userManager.GetUserId(User)!;

            if(string.IsNullOrEmpty(veterinerId) || baslangicZamani == default)
            {
                TempData["Hata"] = "Lütfen uygun bir hekim ve saat aralığı seçiniz.";
            }

            var sonuc = await _randevuService.RandevuOlusturAsync(userId, evcilHayvanId, hizmetId, veterinerId, baslangicZamani);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Create));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        //randevu pnaylama (sadece admin ve ilgili veteriner)
        [HttpPost]
        [Authorize(Roles ="Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.VeterinerId != _userManager.GetUserId(User))
                return Forbid();

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        //randevu reddetme
        [HttpPost]
        [Authorize(Roles = "Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.VeterinerId != _userManager.GetUserId(User))
                return Forbid();

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Index));
        }

        //muayene notu girme ve tamamlama GET
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.VeterinerId != _userManager.GetUserId(User))
                return Forbid();

            return View(randevu);
        }

        //muayene notu kaydetme POST
        [HttpPost]
        [Authorize(Roles = "Admin,Veteriner")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (!User.IsInRole("Admin") && randevu.VeterinerId != _userManager.GetUserId(User))
                return Forbid();

            randevu.MuayeneNotu = muayeneNotu;
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }

        //randevu iptal / silme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = _userManager.GetUserId(User);
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && (r.EvcilHayvan.SahipId == userId || User.IsInRole("Admin")));

            if (randevu == null) return NotFound();

            //üye yalnızca Bekliyor durumundaki randevusunu silebilsin
            if (!User.IsInRole("Admin") && randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Yalnızca beklemede olan randevular iptal edilebilir.";
                return RedirectToAction(nameof(Index));
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu başarıyla iptal edildi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
