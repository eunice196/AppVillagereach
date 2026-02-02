
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    namespace App.Models
    {
        [Table("Distribution")] // ⚠️ NOM EXACT DE LA TABLE SQL
        public class Distribution
        {
        [Key]
        public int DistributionID { get; set; } // EF reconnaît ça comme clé primaire


           public string ? CODE_PRODUIT { get; set; }
        public string ? PRODUIT { get; set; }
        public string? SITE_DONNEUR { get; set; }
            public string? SITE_RECEVEUR { get; set; }
            public string? REGION_DONNEUR { get; set; }
            public string? REGION_RECEVEUR { get; set; }
            public string? DISTRICT_DONNEUR { get; set; }
            public string? DISTRICT_RECEVEUR { get; set; }
            public string? PRES_DONNEUR { get; set; }
            public string? PRES_RECEVEUR { get; set; }
            public string Conditionnement { get; set; }
            public string? OBSERVATION { get; set; }
    
            public string Statut { get; set; } = "Non validé"; // Par défaut Non validé

             public int QTE { get; set; }

    }
    }


