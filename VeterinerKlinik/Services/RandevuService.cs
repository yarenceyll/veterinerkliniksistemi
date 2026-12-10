using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.DTOs;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    public class RandevuService : IRandevuService
    {
        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context)
        {
            _context = context;
        }

        //bu hizmeti verebilen ve o gün müsait olan veterinerleri bul
        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var sonuc = new List<UygunSaatDto>();
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return sonuc;
            var gun = tarih.DayOfWeek;

            var uygunVeterinerler = await _context.Users
                .Include(u => u.VerebildigiHizmetler)
                .Include(u => u.MusaitlikSaatleri)
                .Where(u => u.VerebildigiHizmetler.Any(vh => vh.HizmetId == hizmetId) &&
                            u.MusaitlikSaatleri.Any(m => m.Gun == gun))
                .ToListAsync();

            foreach (var vet in uygunVeterinerler)
            {
                var musaitlik = vet.MusaitlikSaatleri.First(m => m.Gun == gun);
                DateTime mesaiBaslangic = tarih.Date.Add(musaitlik.BaslangicSaati);
                DateTime mesaiBitis = tarih.Date.Add(musaitlik.BitisSaati);

                //hekimin o günkü aktifrandevularını çek
                var mevcutRandevular = await _context.Randevular
                    .Where(r => r.VeterinerId == vet.Id && r.RandevuBaslangic.Date ==tarih.Date &&
                                r.Durum != RandevuDurumu.Reddedildi)
                    .ToListAsync();

                //mesai başlangıcından bitişine kadar hizmet süresi adımlarıyla boş slotları tara
                DateTime adayBaslangic = mesaiBaslangic;
                while (adayBaslangic.AddMinutes(hizmet.SureDakika) <= mesaiBitis)
                {
                    DateTime adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                    if (adayBaslangic > DateTime.Now)
                    {
                        bool cakisiyor = mevcutRandevular.Any(r =>
                            adayBaslangic < r.RandevuBitis && adayBitis > r.RandevuBaslangic);

                        if (!cakisiyor)
                        {
                            sonuc.Add(new UygunSaatDto
                            {
                                VeterinerId = vet.Id,
                                VeterinerAdSoyad = vet.AdSoyad,
                                UzmanlikAlani = vet.UzmanlikAlani,
                                Baslangic = adayBaslangic,
                                Bitis = adayBitis
                            });
                        }
                    }
                    //bir sonraki dilime geç 
                    adayBaslangic = adayBaslangic.AddMinutes(30);
                }
            }

            return sonuc.OrderBy(s => s.Baslangic).ToList();
        }

        public async Task<(bool Basarili,string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            string uyeId, int evcilHayvanId, int hizmetId, string veterinerId, DateTime baslangicZamani)
        {
            //yetki jkontrolü: hayvan bu üyeye mi ait
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == uyeId);
            if (hayvan == null) return (false, "Seçilen evcil hayvan bulunamadı veya size ait değil.", null);

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return (false, "Seçilen hizmet geçersiz.", null);

            DateTime bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);

            //hekimin bu hjizmeti verme yetkisi var mı
            bool hizmetYetkisiVar = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);
            if (!hizmetYetkisiVar) return (false, "Seçilen veteriner hekim bu hizmeti verememektedir.", null);

            // hekim o gün ve saat aralığında çalışıyor  mu?
            var gun = baslangicZamani.DayOfWeek;
            var musaitlik = await _context.VeterinerMusaitlikler
                .FirstOrDefaultAsync(m => m.VeterinerId == veterinerId && m.Gun == gun);

            if(musaitlik==null || baslangicZamani.TimeOfDay > musaitlik.BitisSaati)
            {
                return (false, "Veteriner hekim seçilen gün veya saat aralığında çalışmamaktadır.", null);
            }

            //Randevu çakışma kontrol
            bool cakisiyor = await _context.Randevular.AnyAsync(r => r.VeterinerId == veterinerId &&
                r.Durum != RandevuDurumu.Reddedildi &&
                baslangicZamani < r.RandevuBitis &&
                bitisZamani > r.RandevuBaslangic);

            if (cakisiyor) return (false, "Seçilen saat aralığında hekimin başka bir randevusu bulunmaktadır.", null);

            //randevuyu bekliyor durumuna kaydet
            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                RandevuBaslangic = baslangicZamani,
                RandevuBitis = bitisZamani,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return (true, "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.", yeniRandevu);
        }
    }
}
