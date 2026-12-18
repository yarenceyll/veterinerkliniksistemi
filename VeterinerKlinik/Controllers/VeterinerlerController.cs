using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerlerController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public VeterinerlerController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }
        
        //veteriner listesi
        public async Task<IActionResult> Index()
        {
            var veterinerler = await _userManager.GetUsersInRoleAsync("Veteriner");
            return View(veterinerler);
        }

        //veteriner ekleme sayfası
        public IActionResult Create()
        {
            ViewBag.Hizmetler = _context.Hizmetler.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string adSoyad, string email, string sifre, string uzmanlikAlani, int[] seciliHizmetler)
        {
            if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
            {
                ModelState.AddModelError("", "Ad Soyad, E-posta ve Şifre zorunludur.");
                ViewBag.Hizmetler = _context.Hizmetler.ToList();
                return View();
            }

            var yeniVet = new ApplicationUser
            {
                UserName = email,
                Email = email,
                AdSoyad = adSoyad,
                UzmanlikAlani = uzmanlikAlani,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(yeniVet, sifre);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(yeniVet, "Veteriner");

                //seçilen hizmetleri hekime ata
                foreach(var hizmetId in seciliHizmetler)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = yeniVet.Id,
                        HizmetId = hizmetId
                    });
                }

                //hafta içi 9-17 arası müsaitlik tanımı
                DayOfWeek[] haftaIci = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
                foreach(var gun in haftaIci)
                {
                    _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                    {
                        VeterinerId = yeniVet.Id,
                        Gun = gun,
                        BaslangicSaati = new TimeSpan(9, 0, 0),
                        BitisSaati = new TimeSpan(17, 0, 0)
                    });
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            ViewBag.Hizmetler = _context.Hizmetler.ToList();
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var vet = await _userManager.FindByIdAsync(id);
            if (vet == null) return NotFound();

            var seciliHizmetIds = await _context.VeterinerHizmetler
                .Where(vh => vh.VeterinerId == id)
                .Select(vh => vh.HizmetId)
                .ToListAsync();

            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();

            var model = new VeterinerKlinik.DTOs.VeterinerEditViewModel
            {
                Id = vet.Id,
                AdSoyad = vet.AdSoyad,
                UzmanlikAlani = vet.UzmanlikAlani,
                SeciliHizmetIds = seciliHizmetIds
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, VeterinerKlinik.DTOs.VeterinerEditViewModel model)
        {
            if (id != model.Id) return BadRequest();

            if (!ModelState.IsValid)
            {
                ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
                return View(model);
            }

            var vet = await _userManager.FindByIdAsync(id);
            if (vet == null) return NotFound();

            vet.AdSoyad = model.AdSoyad;
            vet.UzmanlikAlani = model.UzmanlikAlani;
            var updateResult = await _userManager.UpdateAsync(vet);

            if (!updateResult.Succeeded)
            {
                foreach (var err in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);
                ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
                return View(model);
            }

            // Verebildiği hizmetleri güncelle
            var mevcutIliskiler = _context.VeterinerHizmetler.Where(vh => vh.VeterinerId == id);
            _context.VeterinerHizmetler.RemoveRange(mevcutIliskiler);

            if (model.SeciliHizmetIds != null && model.SeciliHizmetIds.Any())
            {
                foreach (var hizmetId in model.SeciliHizmetIds.Distinct())
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = id,
                        HizmetId = hizmetId
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Veteriner bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var vet = await _userManager.FindByIdAsync(id);
            if (vet == null)
                return NotFound();

            //hekime ait randevu kaydı varsa silmeyi engelle
            bool randevusuVar = await _context.Randevular.AnyAsync(r => r.VeterinerId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = "Bu veterinere ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            //hekimin ilişkili hizmet ve müsaitlik kayıtlarını temizle
            var hizmetIliskileri = _context.VeterinerHizmetler.Where(vh => vh.VeterinerId == id);
            _context.VeterinerHizmetler.RemoveRange(hizmetIliskileri);

            var musaitlikler = _context.VeterinerMusaitlikler.Where(m => m.VeterinerId == id);
            _context.VeterinerMusaitlikler.RemoveRange(musaitlikler);

            await _context.SaveChangesAsync();

            // kullanıcıyı sistemden sil
            var result = await _userManager.DeleteAsync(vet);
            if (result.Succeeded)
                TempData["Basari"] = "Veteriner hekim başarıyla silindi.";
            else
                TempData["Hata"] = "Silme işlemi sırasında bir hata oluştu.";

            return RedirectToAction(nameof(Index));
        }

    }
}
