using AracKiralamaSistemi.Filters;
using AracKiralamaSistemi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace AracKiralamaSistemi.Controllers
{
    // Kiralama akışı: müşteri + satıcı işlemleri
    [SessionAuthorize(Roles = Roles.Musteri + "," + Roles.Satici + "," + Roles.Admin)]
    public class KiralamaController : Controller
    {
        private  AraçKiralamaSistemiEntities db = new AraçKiralamaSistemiEntities();

        private static class Durum
        {
            public const string Beklemede = "Beklemede";
            public const string Musait = "Müsait";
            public const string Kirada = "Kirada";
            public const string Onaylandi = "Onaylandı";
            public const string IptalEdildi = "İptal Edildi";
        }

        private int CurrentUserId
            => Convert.ToInt32(Session["KullaniciID"] ?? Session["KullaniciId"] ?? 0);

        private bool IsSellerOfVehicle(int aracId)
        {
            var saticiId = CurrentUserId;
            var arac = db.Araclar.Find(aracId);
            return arac != null && arac.satici_id == saticiId;
        }




        /* MÜŞTERİ */

        [HttpGet, SessionAuthorize(Roles = Roles.Musteri)]
        public ActionResult Kiralamalarim()
        {
            if ((Session["Rol"] ?? "").ToString() != "M")
                return RedirectToAction("Index", "Giris");

            int musteriId = CurrentUserId;

            var kiralamalar = db.Database
                .SqlQuery<kiralananArac>("SELECT * FROM kiralananArac WHERE kullanici_id = @p0", musteriId)
                .ToList();

            return View("~/Views/Musteri/Kiralamalarim.cshtml", kiralamalar);
        }



        [HttpPost, ValidateAntiForgeryToken, SessionAuthorize(Roles = Roles.Musteri)]
        public ActionResult KiralamaIptalEt(int id)
        {
            var kiralama = db.KiralamaIslemleri.Find(id);

            if (kiralama == null || kiralama.kullanici_id != CurrentUserId || kiralama.durum != Durum.Beklemede)
            {
                TempData["Mesaj"] = "❌ İptal edilebilecek uygun bir kiralama bulunamadı.";
                return RedirectToAction("Kiralamalarim");
            }


            var arac = db.Araclar.Find(kiralama.arac_id);
            if (arac != null) arac.durum = Durum.Musait;

            db.KiralamaIslemleri.Remove(kiralama);
            db.SaveChanges();

            TempData["Mesaj"] = "✔ Kiralama talebiniz iptal edildi.";
            return RedirectToAction("Kiralamalarim");
        }



        /*SATICI */

        [HttpGet, SessionAuthorize(Roles = Roles.Satici + "," + Roles.Admin)]
        public ActionResult KiralamaTalepleri()
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            int saticiId = CurrentUserId;

            var talepler = db.Database.SqlQuery<kiralananArac>(
                "SELECT * FROM kiralananArac WHERE satici_id = @p0 AND kiralama_durumu = 'Beklemede'", saticiId
            ).ToList();

            return View("~/Views/Satici/KiralamaTalepleri.cshtml", talepler);
        }


        [HttpPost, ValidateAntiForgeryToken, SessionAuthorize(Roles = Roles.Satici + "," + Roles.Admin)]
        public ActionResult Onayla(int id)
        {
            var k = db.KiralamaIslemleri.Find(id);
            if (k == null)
                return RedirectToAction("KiralamaTalepleri");

            // Satıcı sahipliği kontrolü
            if (!IsSellerOfVehicle(k.arac_id))
                return new HttpUnauthorizedResult();

            k.durum = Durum.Onaylandi;

            var arac = db.Araclar.Find(k.arac_id);
            if (arac != null)
            {
                arac.durum = Durum.Kirada;

                // Gün sayısı hesapla (min 1 gün)
                int gunSayisi = (k.bitis_tarih - k.baslangic_tarih).Days;
                if (gunSayisi < 1) gunSayisi = 1;

                decimal fiyat = arac.fiyat;
                decimal tutar = fiyat * gunSayisi;

                var odeme = new OdemeIslemleri
                {
                    kiralama_id = k.id,
                    odeme_yontemi = "Online",
                    tutar = tutar,
                    odeme_tarihi = DateTime.Now
                };
                db.OdemeIslemleri.Add(odeme);
            }

            db.SaveChanges();
            TempData["Mesaj"] = "✔ Kiralama talebi onaylandı ve ödeme kaydedildi.";
            return RedirectToAction("KiralamaTalepleri");
        }



        [HttpPost, ValidateAntiForgeryToken, SessionAuthorize(Roles = Roles.Satici)]
        public ActionResult Reddet(int kiralamaId)
        {
            var k = db.KiralamaIslemleri.Find(kiralamaId);
            if (k == null)
                return RedirectToAction("KiralamaTalepleri");

            if (!IsSellerOfVehicle(k.arac_id))
                return new HttpUnauthorizedResult();

            db.KiralamaIslemleri.Remove(k);
            db.SaveChanges();

            TempData["Mesaj"] = "Kiralama talebi reddedildi.";
            return RedirectToAction("KiralamaTalepleri");
        }




        [HttpPost, ValidateAntiForgeryToken, SessionAuthorize(Roles = Roles.Satici + "," + Roles.Admin)]
        public ActionResult IptalEt(int kiralamaId)
        {
            var k = db.KiralamaIslemleri.FirstOrDefault(x => x.id == kiralamaId);
            if (k == null)
                return RedirectToAction("KiralamaTalepleri");

            if (!IsSellerOfVehicle(k.arac_id))
                return new HttpUnauthorizedResult();

            k.durum = Durum.IptalEdildi;
            db.SaveChanges();

            return RedirectToAction("KiralamaTalepleri");
        }
    }
}