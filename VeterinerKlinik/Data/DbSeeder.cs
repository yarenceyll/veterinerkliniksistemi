using Microsoft.AspNetCore.Identity;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    public static class DbSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            //rolleri oluştur
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            //admin kullanıcısı
            string adminEmail = "b241210090@sakarya.edu.tr";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if(adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Sistem Yöneticisi",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, "sau");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            //örnek veteriner
            string vetEmail = "veteriner@klinik.com";
            var vetUser = await userManager.FindByEmailAsync(vetEmail);
            if (vetUser == null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = vetEmail,
                    Email = vetEmail,
                    AdSoyad = "Dr. Yaren Ceylan",
                    UzmanlikAlani = "Küçük Hayvan ve Cerrahi",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(vetUser, "sau");
            }

            // Kullanıcı zaten varsa bile Veteriner rolünde olduğundan emin ol
            if (!await userManager.IsInRoleAsync(vetUser, "Veteriner"))
            {
                await userManager.AddToRoleAsync(vetUser, "Veteriner");
            }

            //örnek hizmetler
            if (!context.Hizmetler.Any())
            {
                context.Hizmetler.AddRange(
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Rutin sağlık kontrolü", SureDakika = 30, Ucret = 500 },
                    new Hizmet { Ad = "Karma Aşı Uygulaması", Aciklama = "Yıllık koruyucu aşı", SureDakika = 20, Ucret = 750 },
                    new Hizmet { Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği", SureDakika = 60, Ucret = 1500 }
                );
                await context.SaveChangesAsync();
            }



            var kayitliVet = await userManager.FindByEmailAsync(vetEmail);
            if (kayitliVet != null)
            {
                if (!context.VeterinerMusaitlikler.Any(m => m.VeterinerId == kayitliVet.Id))
                {
                    DayOfWeek[] haftaIci = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
                    foreach (var gun in haftaIci)
                    {
                        context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = kayitliVet.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeSpan(9, 0, 0),
                            BitisSaati = new TimeSpan(17, 0, 0)
                        });
                    }
                }

                if (!context.VeterinerHizmetler.Any(vh => vh.VeterinerId == kayitliVet.Id))
                {
                    var tumHizmetler = context.Hizmetler.ToList();
                    foreach (var hizmet in tumHizmetler)
                    {
                        context.VeterinerHizmetler.Add(new VeterinerHizmet
                        {
                            VeterinerId = kayitliVet.Id,
                            HizmetId = hizmet.Id
                        });
                    }
                }

                await context.SaveChangesAsync();
            }
        }

    }
}
