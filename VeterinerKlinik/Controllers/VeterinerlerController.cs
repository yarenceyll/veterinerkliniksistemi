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
    }
}
