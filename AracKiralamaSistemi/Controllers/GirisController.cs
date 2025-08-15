using AracKiralamaSistemi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace AracKiralamaSistemi.Controllers
{
    [AllowAnonymous]
    public class GirisController : Controller
    {
        private AraçKiralamaSistemiEntities db = new AraçKiralamaSistemiEntities();

        // GET: Giris
        public ActionResult Index()
        {
            return View();
        }

        [AllowAnonymous,HttpPost]
        public ActionResult Index(string email, string sifre)
        {
            var kullanici = db.Kullanicilar.FirstOrDefault(x => x.email == email && x.sifre == sifre);

            if (kullanici != null)
            {
                
                Session["KullaniciID"] = kullanici.id;
                Session["KullaniciAdi"] = kullanici.kullanici_adi;
                Session["Rol"] = kullanici.rol; // A, S, M


                switch (kullanici.rol)
                {
                    case "A":
                        return RedirectToAction("Index", "Admin");

                    case "S":
                        return RedirectToAction("Index", "Satici");

                    case "M":
                        return RedirectToAction("Index", "Musteri");

                    default:
                        TempData["Hata"] = "Bilinmeyen rol.";
                        return RedirectToAction("Index");
                }
            }

            ViewBag.Hata = "Geçersiz e-posta veya şifre.";
            return View();
        }



     
        public ActionResult Kayit()
        {
            return View();
        }

        // POST: Kayit
        [HttpPost]
        public ActionResult Kayit(Kullanicilar model)
        {
            if (ModelState.IsValid)
            {
   
                var mevcut = db.Kullanicilar.FirstOrDefault(x => x.email == model.email);
                if (mevcut != null)
                {
                    ViewBag.Hata = "Bu e-posta adresi zaten kayıtlı.";
                    return View(model);
                }

                model.rol = "M";
                model.kayit_tarihi = DateTime.Now;

                db.Kullanicilar.Add(model);
                db.SaveChanges();

                TempData["Mesaj"] = "Kayıt başarılı! Giriş yapabilirsiniz.";
                return RedirectToAction("Index","Giris");

            }

            return View(model);
        }

    }
}