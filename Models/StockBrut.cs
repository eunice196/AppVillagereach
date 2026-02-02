using System.ComponentModel.DataAnnotations;

namespace App.Models
{
    public class StockBrut
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "PRES")]
        public string PRES { get; set; }

        [Display(Name = "Région")]
        public string REGION { get; set; }

        [Display(Name = "District")]
        public string DISTRICT { get; set; }

        [Display(Name = "Site")]
        public string SITE { get; set; }
        [Display(Name = "Code produit")]
        public string CODE_PRODUIT { get; set; }
        [Display(Name = "Produit")]
        public string PRODUIT { get; set; }
        [Display(Name = "Conditionnement")]
        public string Conditionnement { get; set; }

        [Display(Name = "SDU")]
        public double SDU { get; set; }

        [Display(Name = "CMM")]
        public double CMM { get; set; }
    }
}
