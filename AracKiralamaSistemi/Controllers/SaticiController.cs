using AracKiralamaSistemi.Filters;
using AracKiralamaSistemi.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace AracKiralamaSistemi.Controllers
{
    [SessionAuthorize(Roles =Roles.Satici)]
    public class SaticiController : Controller
    {
        private AraçKiralamaSistemiEntities db = new AraçKiralamaSistemiEntities();

        public ActionResult Index()
        {
            if (Session["Rol"]?.ToString() != "S")
                return RedirectToAction("Index", "Giris");

            return View();
        }



        public ActionResult AlinanOdemeler()
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            int saticiId = Convert.ToInt32(Session["KullaniciID"]);

            var odemeler = db.Database.SqlQuery<odemeDetay>(
                "SELECT * FROM odemeDetay WHERE satici_id = @p0", saticiId
            ).ToList();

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




        public ActionResult Yorumlar()
        {
            int saticiId = Convert.ToInt32(Session["KullaniciID"]);
            if (Session["KullaniciID"] == null)
            {
                TempData["Mesaj"] = "Satıcı oturumu bulunamadı.";
                return RedirectToAction("Index", "Giris");
            }

            var yorumlar = db.Yorumlar
                .Join(db.Araclar,
                      yorum => yorum.arac_id,
                      arac => arac.id,
                      (yorum, arac) => new { yorum, arac })
                .Where(x => x.arac.satici_id == saticiId)
                .Select(x => new AracYorumOrtalamalari
                {
                    AracId = x.arac.id,
                    Marka = x.arac.marka,
                    Model = x.arac.model,
                    Plaka = x.arac.plaka,
                    Yorum = x.yorum.yorum,
                    Puan = x.yorum.puan,
                    Tarih = (DateTime)x.yorum.tarih,

                    
                    OrtalamaPuan = db.Yorumlar
                        .Where(y => y.arac_id == x.arac.id && y.puan != null)
                        .Average(y => (double?)y.puan) ?? 0
                })
                .ToList();

            return View(yorumlar);
        }

    }

}