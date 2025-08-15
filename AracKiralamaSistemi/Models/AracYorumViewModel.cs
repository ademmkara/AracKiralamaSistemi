using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AracKiralamaSistemi.Models
{
    public class AracYorumViewModel
    {
        public Araclar Arac { get; set; }
        public List<Yorumlar> Yorumlar { get; set; }
        public double OrtalamaPuan { get; set; }
    }
}