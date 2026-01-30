namespace App.Models
{
    public class SuiviRedistributionViewModel
    {
        public int DistributionID { get; set; }

        public string? PRES_DONNEUR { get; set; }
        public string? REGION_DONNEUR { get; set; }
        public string? DISTRICT_DONNEUR { get; set; }
        public string? SITE_DONNEUR { get; set; }

        public string? CODE_PRODUIT { get; set; }
        public int ?QUANTITE_REELLE { get; set; }

        public string ?SITE_RECEVEUR { get; set; }
        public string ?Statut { get; set; }
        public DateTime? DateDistribution { get; set; }

        public List<string> TYPE_APPUI { get; set; } = new();
        public string? PARTENAIRES { get; set; }
        public string ?PRECISER_AUTRE { get; set; }
        public string? COMMENTAIRE { get; set; }
    }
}
