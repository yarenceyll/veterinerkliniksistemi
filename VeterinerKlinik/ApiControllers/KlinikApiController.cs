using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.DTOs;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.ApiControllers
{
    [Route("api/klinik")]
    [ApiController]
    public class KlinikApiController : ControllerBase
    {
        private readonly IRaporService _raporService;
        private readonly IRandevuService _randevuService;
        private readonly IAsiService _asiService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public KlinikApiController(
            IRaporService raporService,
            IRandevuService randevuService,
            IAsiService asiService,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _raporService = raporService;
            _randevuService = randevuService;
            _asiService = asiService;
            _context = context;
            _userManager = userManager;
        }

        // GET /api/klinik/veterinerler?uzmanlik=cerrahi
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> GetVeterinerler([FromQuery] string? uzmanlik)
        {
            var liste = await _raporService.VeterinerleriFiltreleAsync(uzmanlik);
            return Ok(liste); // 200 OK
        }

        //GET /api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-18
        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<List<UygunSaatDto>>> GetUygunSaatler([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0 || !tarih.HasValue)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih parametresi gönderilmelidir." }); // 400 Bad Request

            var hizmetVar = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmetVar == null)
                return NotFound(new { mesaj = "Belirtilen ID ile hizmet bulunamadı." }); // 404 Not Found

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
            return Ok(saatler); // 200 OK
        }

        // GET /api/klinik/asilar/Pamuk (Sadece giriş yapan üyenin kendi hayvanı)
        [HttpGet("asilar/{hayvanAdi}")]
        [Authorize]
        public async Task<ActionResult<List<AsiBilgiDto>>> GetAsiTakvimi(string hayvanAdi)
        {
            var userId = _userManager.GetUserId(User)!;
            var asilar = await _asiService.HayvanAsiTakvimiGetirAsync(userId, hayvanAdi);

            if (!asilar.Any())
                return NotFound(new { mesaj = $"'{hayvanAdi}' isimli evcil hayvanınıza ait aşı kaydı bulunamadı." }); // 404 Not Found

            return Ok(asilar); // 200 OK
        }

        //GET /api/klinik/rapor/ciro (Sadece Admin)
        [HttpGet("rapor/ciro")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<HizmetCiroRaporDto>>> GetCiroRaporu()
        {
            var rapor = await _raporService.HizmetCiroRaporuGetirAsync();
            return Ok(rapor); // 200 OK
        }

        //POST /api/klinik/randevu (Ortak servis katmanı ile veri yazma -> 201 Created / 400 Bad Request)
        [HttpPost("randevu")]
        [Authorize]
        public async Task<ActionResult<RandevuSonucDto>> PostRandevu([FromBody] RandevuOlusturRequestDto dto)
        {
            var userId = _userManager.GetUserId(User)!;
            var sonuc = await _randevuService.RandevuOlusturAsync(
                userId, dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.BaslangicZamani);

            if (!sonuc.Basarili || sonuc.Randevu == null)
                return BadRequest(new { mesaj = sonuc.Mesaj }); // 400 Bad Request

            var cevap = new RandevuSonucDto
            {
                RandevuId = sonuc.Randevu.Id,
                Baslangic = sonuc.Randevu.RandevuBaslangic,
                Bitis = sonuc.Randevu.RandevuBitis,
                Ucret = sonuc.Randevu.Ucret,
                Durum = sonuc.Randevu.Durum.ToString(),
                Mesaj = sonuc.Mesaj
            };

            return StatusCode(201, cevap); // 201 Created
        }
    }
}