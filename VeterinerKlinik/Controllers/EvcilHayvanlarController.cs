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
                .Where(h => h.SahipId == userId)
                .ToListAsync();
            return View(hayvanlar);
        }

        //hayvan detayı aşı geçmişi

    }
}
