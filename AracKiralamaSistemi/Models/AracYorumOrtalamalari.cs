using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AracKiralamaSistemi.Models
{
    public class AracYorumOrtalamalari
    {
        public int AracId { get; set; }
        public string Marka { get; set; }
        public string Model { get; set; }
        public string Plaka { get; set; }
        public string Yorum { get; set; }
        public int? Puan { get; set; }
        public DateTime Tarih { get; set; }
        public double OrtalamaPuan { get; set; }
    }
}