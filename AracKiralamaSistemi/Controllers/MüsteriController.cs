using AracKiralamaSistemi.Filters;
using AracKiralamaSistemi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace AracKiralamaSistemi.Controllers
{
    [SessionAuthorize(Roles =Roles.Musteri)]
    public class MusteriController : Controller
    {
        private AraçKiralamaSistemiEntities db = new AraçKiralamaSistemiEntities();

        public ActionResult Index()
        {
            if (Session["Rol"]?.ToString() != "M")
                return RedirectToAction("Index", "Giris");

            return View(); 
        }





        public ActionResult Odemelerim()
        {
            if (Session["Rol"]?.ToString() != "M")
                return RedirectToAction("Index", "Giris");

            string kullaniciAdi = Session["KullaniciAdi"]?.ToString();

            var odemeler = db.Database
                .SqlQuery<odemeDetay>("SELECT * FROM odemeDetay WHERE kullanici_adi = @p0", kullaniciAdi)
                .ToList();

            return View(odemeler);
        }





        public ActionResult Profilim()
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var kullanici = db.Kullanicilar.Find(kullaniciId);

            return View(kullanici);
        }



        [HttpPost]
        public ActionResult ProfilimiGuncelle(Kullanicilar model, string eskiSifre, string yeniSifre, string yeniSifreTekrar)
        {
            var kullanici = db.Kullanicilar.Find(model.id);
            if (kullanici == null)
            {
                TempData["Mesaj"] = "Kullanıcı bulunamadı.";
                return RedirectToAction("Profilim");
            }

            kullanici.kullanici_adi = model.kullanici_adi;
            kullanici.email = model.email;

          
            if (!string.IsNullOrEmpty(eskiSifre) || !string.IsNullOrEmpty(yeniSifre))
            {
                if (eskiSifre != kullanici.sifre)
                {
                    TempData["Mesaj"] = "⚠ Eski şifreniz hatalı! Tekrar Deneyiniz..";
                    return RedirectToAction("Profilim");
                }

                if (yeniSifre != yeniSifreTekrar)
                {
                    TempData["Mesaj"] = "⚠ Yeni şifreler uyuşmuyor! Tekrar Deneyiniz..";
                    return RedirectToAction("Profilim");
                }

                kullanici.sifre = yeniSifre;
            }

            db.SaveChanges();
            TempData["Mesaj"] = "✔ Profil bilgileri güncellendi.";
            return RedirectToAction("Profilim");
        }






        [HttpPost]
        public ActionResult YorumEkle(int kiralama_id, int arac_id, int puan, string yorum_metni)
        {
            int kullanici_id = Convert.ToInt32(Session["KullaniciID"]);

            var kiralama = db.KiralamaIslemleri
                .FirstOrDefault(k => k.id == kiralama_id && k.kullanici_id == kullanici_id && k.arac_id == arac_id);

            if (kiralama == null)
            {
                TempData["Mesaj"] = "❌ Yorum yapabilmek için önce aracı kiralamış olmalısınız.";
                return RedirectToAction("Kiralamalarim");
            }

            var mevcutYorum = db.Yorumlar
                .FirstOrDefault(y => y.kullanici_id == kullanici_id && y.arac_id == arac_id);

            if (mevcutYorum != null)
            {
                TempData["Mesaj"] = "⚠️ Bu araç için zaten yorum yaptınız.";
                return RedirectToAction("Kiralamalarim");
            }

            Yorumlar yeniYorum = new Yorumlar
            {
                kullanici_id = kullanici_id,
                arac_id = arac_id,
                yorum = yorum_metni,
                puan = puan,
                tarih = DateTime.Now
            };

            db.Yorumlar.Add(yeniYorum);
            db.SaveChanges();


            var yorumlar = db.Yorumlar.Where(y => y.arac_id == arac_id).ToList();
            if (yorumlar.Any())
            {
                decimal ortalamaPuan = (decimal)yorumlar.Average(y => y.puan);

                var arac = db.Araclar.FirstOrDefault(a => a.id == arac_id);
                if (arac != null)
                {
                    arac.puan = ortalamaPuan;
                    db.SaveChanges();

                }
                else
                {
                    Console.WriteLine("Arac bulunamadı, puan atanamadı.");
                }
            }

            TempData["Mesaj"] = "✅ Yorumunuz başarıyla eklendi.";
            return RedirectToAction("Kiralamalarim");
        }



    }

}