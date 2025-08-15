using AracKiralamaSistemi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using AracKiralamaSistemi.Filters;

namespace AracKiralamaSistemi.Controllers
{
    [SessionAuthorize(Roles = Roles.Admin)]
    public class AdminController : Controller
    {
        private AraçKiralamaSistemiEntities db = new AraçKiralamaSistemiEntities();



        public ActionResult Index()
        {
            if (Session["Rol"]?.ToString() != "A")
                return RedirectToAction("Index", "Giris");
            var toplamKullanici = db.Kullanicilar.Count();
            var toplamMusteri = db.Kullanicilar.Count(k => k.rol == "M");
            var toplamSatici = db.Kullanicilar.Count(k => k.rol == "S");
            var toplamArac = db.Araclar.Count(k=> k.marka != null);

            ViewBag.ToplamKullanici = toplamKullanici;
            ViewBag.ToplamMusteri = toplamMusteri;
            ViewBag.ToplamSatici = toplamSatici;
            ViewBag.ToplamArac = toplamArac;
            return View();

        }



       //KULLANICI İŞLEMLERİ

        public ActionResult Kullanicilar()
        {
            var kullanicilar = db.Kullanicilar
                                 .Where(k => k.rol == "S" || k.rol == "M" || k.rol == "A")
                                 .ToList();
            return View(kullanicilar);
        }

        public ActionResult KullaniciSil(int id)
        {
            try
            {
                var kullanici = db.Kullanicilar.Find(id);

                if (kullanici != null)
                {
                    // Bu kullanıcıya ait araç var mı 
                    bool aracVar = db.Araclar.Any(a => a.satici_id == id);
                    bool kiralamaVar = db.KiralamaIslemleri.Any(k => k.kullanici_id == id);
                  

                    if (aracVar || kiralamaVar )
                    {
                        TempData["SilmeHatasi"] = "Bu kullanıcı sistemde işlem yaptığı için silinemez!";
                        return RedirectToAction("Kullanicilar");
                    }

                    db.Kullanicilar.Remove(kullanici);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                TempData["SilmeHatasi"] = "Hata oluştu: " + ex.Message;
            }

            return RedirectToAction("Kullanicilar");
        }




        public ActionResult Kiralama()
        {
            var kiralamalar = db.Database.SqlQuery<kiralananArac>("SELECT * FROM kiralananArac").ToList();
            return View(kiralamalar);
        }





        public ActionResult Odemeler()
        {
            var odemeler = db.Database.SqlQuery<odemeDetay>("SELECT * FROM odemeDetay").ToList();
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

            // Bilgileri güncelle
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


    }
}