using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace App.Models.ViewModels
{
    // Renommage de la classe pour éviter le conflit de nom avec une autre définition existante
    public class DistributionRegionaleViewModel
    {
        public List<SelectListItem> StatutOptions => new List<SelectListItem>
{
          new SelectListItem { Text = "Non validé", Value = "Non validé" },
          new SelectListItem { Text = "Validé", Value = "Validé" }
};

        public int DistributionID { get; set; }
        public string PRES_ORIGINE { get; set; }
        public string REGION_ORIGINE { get; set; }
        public string DISTRICT_ORIGINE { get; set; }
        public string SITE_ORIGINE { get; set; }
        public string CODE_PRODUIT { get; set; }
        public string PRODUIT { get; set; }
        public string Conditionnement { get; set; }
        public int QUANTITE_THEORIQUE { get; set; }
        public int? QUANTITE_REELLE { get; set; }
      
        public DateTime? DATE { get; set; }
        public string SITE_DESTINATAIRE { get; set; }
        public string DISTRICT_DESTINATAIRE { get; set; }
        public string REGION_DESTINATAIRE { get; set; }
        public string PRES_DESTINATAIRE { get; set; }
        public int UserID { get; set; }
        public string SaisiPar { get; set; }
        public bool EstValidee { get; set; }
       
       
        public string Statut { get; set; } = "Non validé"; // Par défaut Non validé

        
    }
}