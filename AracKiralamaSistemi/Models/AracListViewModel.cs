using System.Collections.Generic;
using AracKiralamaSistemi.Models;

namespace AracKiralamaSistemi.Models.ViewModels
{
    public class AracListViewModel
    {
        public List<Araclar> Araclar { get; set; }
        public Dictionary<int, List<Yorumlar>> Yorumlar { get; set; }
        public string Q { get; set; }
        public string Siralama { get; set; }
    }
}