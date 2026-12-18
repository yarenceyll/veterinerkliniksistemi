using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Data.Migrations;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize]
    public class EvcilHayvanlarController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EvcilHayvanlarController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        //sadece giriş yapan üyenin evcil hayvanlarını listele
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId || User.IsInRole("Admin"))
                .ToListAsync();
            return View(hayvanlar);
        }

        //hayvan detayı ile aşı geçmişi
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId || User.IsInRole("Admin"));

            if (hayvan == null) return NotFound();

            return View(hayvan);
        }

        //yeni hayvan ekleme (GET)
        public IActionResult Create()
        {
            return View();
        }

        //(POST) yeni hayvan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EvcilHayvan model)
        {
            var userId = _userManager.GetUserId(User)!;
            model.SahipId = userId;

            // SahipId ve Sahip navigation property formdan gelmediği için validationdan çıkaıryoruz
            ModelState.Remove("SahipId");
            ModelState.Remove("Sahip");

            if (ModelState.IsValid)
            {
                _context.EvcilHayvanlar.Add(model);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        //hayvan dğzenleme (GET)
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId || User.IsInRole("Admin"));

            if (hayvan == null) return NotFound();

            return View(hayvan);
        }

        //POST hayvan düzenleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EvcilHayvan model)
        {
            if (id != model.Id) return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var mevcutHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId || User.IsInRole("Admin"));

            if (mevcutHayvan == null) return NotFound();

            ModelState.Remove("SahipId");
            ModelState.Remove("Sahip");

            if (ModelState.IsValid)
            {
                mevcutHayvan.Ad = model.Ad;
                mevcutHayvan.Tur = model.Tur;
                mevcutHayvan.Irk = model.Irk;
                mevcutHayvan.DogumTarihi = model.DogumTarihi;
                mevcutHayvan.Kilo = model.Kilo;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        //hayvan silme POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId || User.IsInRole("Admin"));

            if (hayvan == null) return NotFound();

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // AŞI KAYDI İŞELMLERİ

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(int evcilHayvanId, string asiAdi, DateTime yapildigiTarih, DateTime? birSonrakiDozTarihi)
        {
            var userId = _userManager.GetUserId(User);
            // hayvan egrçetken bu kullanıcıya mı ait?
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == userId || User.IsInRole("Admin"));

            if (hayvan == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(asiAdi))
            {
                var yeniAsi = new AsiKaydi
                {
                    EvcilHayvanId = evcilHayvanId,
                    AsiAdi = asiAdi,
                    YapildigiTarih = yapildigiTarih,
                    BirSonrakiDozTarihi = birSonrakiDozTarihi
                };
                _context.AsiKayitlari.Add(yeniAsi);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = evcilHayvanId });
        }

        [HttpGet]
        public async Task<IActionResult> AsiDuzenle(int id)
        {
            var userId = _userManager.GetUserId(User);
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && (a.EvcilHayvan.SahipId == userId || User.IsInRole("Admin")));

            if (asi == null) return NotFound();
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(int id, AsiKaydi model)
        {
            if (id != model.Id) return BadRequest();

            var userId = _userManager.GetUserId(User);
            var mevcutAsi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && (a.EvcilHayvan.SahipId == userId || User.IsInRole("Admin")));

            if (mevcutAsi == null) return NotFound();

            // Navigasyon özelliği doğrulama hatasına yol açmasın
            ModelState.Remove(nameof(AsiKaydi.EvcilHayvan));
            if (!ModelState.IsValid)
                return View(model);

            mevcutAsi.AsiAdi = model.AsiAdi;
            mevcutAsi.YapildigiTarih = model.YapildigiTarih;
            mevcutAsi.BirSonrakiDozTarihi = model.BirSonrakiDozTarihi;

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Details), new { id = mevcutAsi.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int asiId, int evcilHayvanId)
        {
            var userId = _userManager.GetUserId(User);
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvan.SahipId == userId || User.IsInRole("Admin"));

            if (asi == null) return NotFound();

            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = evcilHayvanId });
        }
    }
}
