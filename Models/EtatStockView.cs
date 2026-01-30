using App.Models;
using System.Collections.Generic;

namespace App.ViewModels
{
    public class EtatStockViewModel
    {
        public IEnumerable<StockBrut> Stocks { get; set; }

        // Filtres sélectionnés
        public string SelectedRegion { get; set; }
        public string SelectedDistrict { get; set; }
        public string SelectedPres { get; set; }

        // Valeurs pour les dropdowns
        public List<string> Regions { get; set; }
        public List<string> Districts { get; set; }
        public List<string> PresList { get; set; }
    }

}

