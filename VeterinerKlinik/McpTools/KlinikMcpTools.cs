using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Server;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp
{
    [McpServerToolType]
    public class KlinikMcpTools
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public KlinikMcpTools(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        [McpServerTool(Name = "veterinerleri_listele")]
        [Description("Klinikteki veteriner hekimleri, uzmanlık alanlarını ve verebildikleri hizmetleri listeler. Opsiyonel olarak uzmanlık alanına göre filtreleme yapılabilir.")]
        public async Task<string> VeterinerleriListele(
            [Description("Opsiyonel uzmanlık filtresi (örnek: Cerrahi, Küçük Hayvan). Boş bırakılırsa tüm hekimler gelir.")] string? uzmanlik = null)
        {
            using var scope = _scopeFactory.CreateScope();
            var raporService = scope.ServiceProvider.GetRequiredService<IRaporService>();

            var liste = await raporService.VeterinerleriFiltreleAsync(uzmanlik);
            return JsonSerializer.Serialize(liste, JsonOptions);
        }

        [McpServerTool(Name = "uygun_randevu_saatlerini_getir")]
        [Description("Seçilen hizmet ID ve tarih için veteriner hekimlerin çakışmasız, müsait randevu saatlerini getirir.")]
        public async Task<string> UygunRandevuSaatleriniGetir(
            [Description("Hizmetin veritabanı ID numarası (örnek: 1)")] int hizmetId,
            [Description("Sorgulanacak tarih, YYYY-AA-GG formatında (örnek: 2026-12-18)")] string tarih)
        {
            if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTarih))
            {
                return JsonSerializer.Serialize(new { hata = "Geçersiz tarih formatı. Lütfen YYYY-AA-GG formatında giriniz (örnek: 2026-12-18)." }, JsonOptions);
            }

            using var scope = _scopeFactory.CreateScope();
            var randevuService = scope.ServiceProvider.GetRequiredService<IRandevuService>();

            var saatler = await randevuService.UygunSaatleriGetirAsync(hizmetId, parsedTarih);
            return JsonSerializer.Serialize(saatler, JsonOptions);
        }

        [McpServerTool(Name = "asi_takvimi_sorgula")]
        [Description("Belirtilen üyenin (e-posta ile) sahip olduğu evcil hayvanın geçmiş aşılarını ve gelecek aşı hatırlatma tarihlerini getirir.")]
        public async Task<string> AsiTakvimiSorgula(
            [Description("Hayvan sahibinin sisteme kayıtlı e-posta adresi")] string sahipEmail,
            [Description("Evcil hayvanın adı (örnek: Pamuk)")] string hayvanAdi)
        {
            using var scope = _scopeFactory.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var asiService = scope.ServiceProvider.GetRequiredService<IAsiService>();

            var user = await userManager.FindByEmailAsync(sahipEmail);
            if (user == null)
                return JsonSerializer.Serialize(new { hata = $"'{sahipEmail}' adresine kayıtlı kullanıcı bulunamadı." }, JsonOptions);

            var asilar = await asiService.HayvanAsiTakvimiGetirAsync(user.Id, hayvanAdi);
            if (!asilar.Any())
                return JsonSerializer.Serialize(new { bilgi = $"'{hayvanAdi}' isimli hayvanınıza ait aşı kaydı bulunamadı." }, JsonOptions);

            return JsonSerializer.Serialize(asilar, JsonOptions);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Mevcut iş kuralları ve çakışma kontrollerini uygulayarak belirtilen evcil hayvan için yeni bir veteriner randevusu oluşturur.")]
        public async Task<string> RandevuOlustur(
            [Description("Hayvan sahibinin sisteme kayıtlı e-posta adresi")] string sahipEmail,
            [Description("Evcil hayvanın veritabanı ID numarası")] int evcilHayvanId,
            [Description("Hizmetin veritabanı ID numarası")] int hizmetId,
            [Description("Veteriner hekimin ID değeri")] string veterinerId,
            [Description("Randevu başlangıç tarih ve saati (örnek: 2026-12-18T10:00:00)")] string baslangicZamani)
        {
            if (!DateTime.TryParse(baslangicZamani, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBaslangic))
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz tarih/saat formatı. Örnek: 2026-12-18T10:00:00" }, JsonOptions);
            }

            using var scope = _scopeFactory.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var randevuService = scope.ServiceProvider.GetRequiredService<IRandevuService>();

            var user = await userManager.FindByEmailAsync(sahipEmail);
            if (user == null)
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Belirtilen e-posta adresiyle kayıtlı üye bulunamadı." }, JsonOptions);

            var sonuc = await randevuService.RandevuOlusturAsync(
                user.Id, evcilHayvanId, hizmetId, veterinerId, parsedBaslangic);

            if (!sonuc.Basarili || sonuc.Randevu == null)
                return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.Mesaj }, JsonOptions);

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                randevuId = sonuc.Randevu.Id,
                baslangic = sonuc.Randevu.RandevuBaslangic,
                bitis = sonuc.Randevu.RandevuBitis,
                ucret = sonuc.Randevu.Ucret,
                durum = sonuc.Randevu.Durum.ToString(),
                mesaj = sonuc.Mesaj
            }, JsonOptions);
        }

        [McpServerTool(Name = "hizmet_ciro_raporu_getir")]
        [Description("Klinikteki tüm hizmetlerin toplam randevu sayılarını, onaylanan/tamamlanan adetlerini ve toplam ciro özetini getirir.")]
        public async Task<string> HizmetCiroRaporuGetir()
        {
            using var scope = _scopeFactory.CreateScope();
            var raporService = scope.ServiceProvider.GetRequiredService<IRaporService>();

            var rapor = await raporService.HizmetCiroRaporuGetirAsync();
            return JsonSerializer.Serialize(rapor, JsonOptions);
        }
    }
}