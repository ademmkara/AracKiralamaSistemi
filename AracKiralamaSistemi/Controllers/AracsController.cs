using System;
using System.Linq;
using System.Web.Mvc;
using AracKiralamaSistemi.Models;
using AracKiralamaSistemi.Filters;

namespace AracKiralamaSistemi.Controllers
{
    [SessionAuthorize(Roles = Roles.Admin + "," + Roles.Satici + "," + Roles.Musteri)]
    public class AracsController : Controller
    {
        private AraçKiralamaSistemiEntities db = new AraçKiralamaSistemiEntities();

        [HttpGet]
        public ActionResult List(string q, string siralama)
        {
            var query = db.Araclar.Where(a => a.durum == "Müsait" || a.durum == "Kirada");

            if (!string.IsNullOrWhiteSpace(q))
            {
                var t = q.Trim();
                query = query.Where(a => a.marka.Contains(t) || a.model.Contains(t));
            }

            // Müşteri tarafındaki sıralama seçenekleri
            switch (siralama)
            {
                case "az": query = query.OrderBy(a => a.marka); break;
                case "za": query = query.OrderByDescending(a => a.marka); break;
                case "puan_desc": query = query.OrderByDescending(a => a.puan ?? 0m); break;
                case "puan_asc": query = query.OrderBy(a => a.puan ?? 0m); break;
                case "fiyat_desc": query = query.OrderByDescending(a => a.fiyat); break;
                case "fiyat_asc": query = query.OrderBy(a => a.fiyat); break;
                default: query = query.OrderByDescending(a => a.eklenme_tarihi); break;
            }

            ViewBag.Q = q;
            ViewBag.Siralama = siralama;

            var list = query.ToList();

            
            var rol = (Session["Rol"] ?? "").ToString();
            if (rol == Roles.Admin)
                return View("~/Views/Admin/Araclar.cshtml", list);
            else
                return View("~/Views/Musteri/Araclar.cshtml", list); 
        }


        // SATİCİ: kendi araçlarım
        [SessionAuthorize(Roles = Roles.Satici)]
        public ActionResult Mine(string q)
        {

            var sid = Convert.ToInt32(Session["KullaniciID"] ?? Session["KullaniciId"]);

            var query = db.Araclar.Where(a => a.satici_id == sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var t = q.Trim();
                query = query.Where(a => a.marka.Contains(t) || a.model.Contains(t));
            }
            ViewBag.Q = q;

            var list = query.ToList();
            return View("~/Views/Satici/Araclarim.cshtml", list);
        }


        // SATİCİ: yeni araç (POST)
        [HttpPost, SessionAuthorize(Roles = Roles.Satici)]
        public ActionResult Create(string marka, string model, string plaka, decimal fiyat, string aciklama, string resim_url, DateTime sonBakim)
        {
            var sid = Convert.ToInt32(Session["KullaniciID"] ?? Session["KullaniciId"]);

            if (db.Araclar.Any(a => a.plaka == plaka))
            {
                TempData["Error"] = "❌ Bu plaka zaten kayıtlı.";
                return RedirectToAction("Mine");
            }

            var yeni = new Araclar
            {
                marka = marka,
                model = model,
                plaka = plaka,
                fiyat = fiyat,
                aciklama = aciklama,
                resim_url = resim_url,
                durum = "Müsait",
                eklenme_tarihi = DateTime.Now,
                satici_id = sid,
                sonBakim = sonBakim
            };

            db.Araclar.Add(yeni);
            db.SaveChanges();
            TempData["Mesaj"] = "✅ Araç başarıyla eklendi.";
            return RedirectToAction("Mine");
        }

        // SATİCİ: güncelle (POST)
        [HttpPost, SessionAuthorize(Roles = Roles.Satici)]
        public ActionResult Edit(int id, string marka, string model, string plaka, decimal fiyat, string aciklama, string resim_url)
        {
            var sid = Convert.ToInt32(Session["KullaniciID"] ?? Session["KullaniciId"]);
            var arac = db.Araclar.FirstOrDefault(a => a.id == id && a.satici_id == sid);
            if (arac == null)
            {
                TempData["Error"] = "Araç bulunamadı veya yetkiniz yok.";
                return RedirectToAction("Mine");
            }

            arac.marka = marka;
            arac.model = model;
            arac.plaka = plaka;
            arac.fiyat = fiyat;
            arac.aciklama = aciklama;
            arac.resim_url = resim_url;

            db.SaveChanges();
            TempData["Mesaj"] = "Araç bilgileri başarıyla güncellendi.";
            return RedirectToAction("Mine");
        }


        // SATİCİ: sil
        [SessionAuthorize(Roles = Roles.Satici)]
        public ActionResult Delete(int id)
        {
            var sid = Convert.ToInt32(Session["KullaniciID"] ?? Session["KullaniciId"]);
            var arac = db.Araclar.FirstOrDefault(a => a.id == id && a.satici_id == sid);
            if (arac == null)
            {
                TempData["Error"] = "Araç bulunamadı veya yetkiniz yok.";
                return RedirectToAction("Mine");
            }

            var aktifKirada = db.kiralananArac.Any(x => x.arac_id == id);
            if (aktifKirada)
            {
                TempData["Error"] = "Kirada olan aracı silemezsiniz.";
                return RedirectToAction("Mine");
            }

            db.Araclar.Remove(arac);
            db.SaveChanges();
            TempData["Success"] = "Araç silindi.";
            return RedirectToAction("Mine");
        }


        // SATİCİ: durum değiştir
        public ActionResult ChangeStatus(int id)
        {
            var arac = db.Araclar.Find(id);
            if (arac != null)
            {
                arac.durum = (arac.durum == "Kirada") ? "Müsait" : "Kirada";
                db.SaveChanges();
            }
            return RedirectToAction("Mine");
        }



        // Müşteri :Kirala
        [HttpPost]
        [SessionAuthorize(Roles = Roles.Musteri)]
        public ActionResult Rent(int aracId, DateTime baslangic, DateTime bitis)
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            if (baslangic >= bitis)
            {
                TempData["Mesaj"] = "❌ Bitiş tarihi, başlangıç tarihinden sonra olmalıdır.";
                return RedirectToAction("List");
            }

            bool musaitMi = !db.KiralamaIslemleri.Any(k =>
                k.arac_id == aracId &&
                k.durum != "İptal" &&
                (
                    (baslangic >= k.baslangic_tarih && baslangic < k.bitis_tarih) ||
                    (bitis > k.baslangic_tarih && bitis <= k.bitis_tarih) ||
                    (baslangic <= k.baslangic_tarih && bitis >= k.bitis_tarih)
                )
            );

            if (!musaitMi)
            {
                TempData["Mesaj"] = "⚠️ Seçilen tarihlerde araç müsait değil.";
                return RedirectToAction("List");
            }

            var kiralama = new KiralamaIslemleri
            {
                arac_id = aracId,
                kullanici_id = Convert.ToInt32(Session["KullaniciID"]),
                baslangic_tarih = baslangic,
                bitis_tarih = bitis,
                durum = "Beklemede",
                olusturma_tarihi = DateTime.Now
            };

            db.KiralamaIslemleri.Add(kiralama);
            db.SaveChanges();

            TempData["Mesaj"] = "✅ Kiralama talebiniz başarıyla iletildi. Onay bekleniyor.";
            return RedirectToAction("List");
        }



        //Müşteri :Favori Ekle
        [HttpPost]
        [SessionAuthorize(Roles = Roles.Musteri)]
        public ActionResult FavoriEkle(int aracId)
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            int musteriId = Convert.ToInt32(Session["KullaniciID"]);

            bool zatenVar = db.MusteriFavori
                .Any(f => f.musteri_id == musteriId && f.arac_id == aracId);

            if (!zatenVar)
            {
                var fav = new MusteriFavori
                {
                    musteri_id = musteriId,
                    arac_id = aracId,
                    eklenme_tarihi = DateTime.Now
                };
                db.MusteriFavori.Add(fav);
                db.SaveChanges();
                TempData["Mesaj"] = "Araç favorilere eklendi.";
            }
            else
            {
                TempData["Mesaj"] = "Bu araç zaten favorilerinizde.";
            }

            return RedirectToAction("List");
        }


        [HttpGet]
        [SessionAuthorize(Roles = Roles.Musteri)]
        public ActionResult Favorilerim()
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            int musteriId = Convert.ToInt32(Session["KullaniciID"]);

            var favoriler = db.musterilerFavori
                              .Where(f => f.musteri_id == musteriId)
                              .OrderByDescending(f => f.eklenme_tarihi) 
                              .ToList();

            
            ViewBag.Yorumlar = db.Yorumlar
                                 .GroupBy(y => y.arac_id)
                                 .ToDictionary(g => g.Key, g => g.ToList());

            
            return View("Favoriler", favoriler);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(Roles = Roles.Musteri)]
        public ActionResult FavoridenCikar(int aracId, string returnUrl = null)
        {
            if (Session["KullaniciID"] == null)
                return RedirectToAction("Index", "Giris");

            int musteriId = Convert.ToInt32(Session["KullaniciID"]);

            var kayitlar = db.MusteriFavori
                .Where(x => x.musteri_id == musteriId && x.arac_id == aracId)
                .ToList();

            if (kayitlar.Any())
            {
                db.MusteriFavori.RemoveRange(kayitlar);
                db.SaveChanges();
                TempData["Mesaj"] = "Araç favorilerden çıkarıldı.";
            }
            else
            {
                TempData["Mesaj"] = "Bu araç favorilerinizde bulunamadı.";
            }

            var favoriler = db.musterilerFavori
                                          .Where(f => f.musteri_id == musteriId)
                                          .OrderByDescending(f => f.eklenme_tarihi)
                                          .ToList();


            ViewBag.Yorumlar = db.Yorumlar
                                 .GroupBy(y => y.arac_id)
                                 .ToDictionary(g => g.Key, g => g.ToList());


            return View("Favoriler", favoriler);
        }

    }
}
