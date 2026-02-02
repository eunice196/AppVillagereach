using App.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace App.Models
{
    [Table("DistributionRegionale")]
    public class DistributionRegionale
    {
        [Key]
        public int Id { get; set; }

        public int DistributionID { get; set; }

        [Column("QUANTITE_REELLE")] // ← mapping obligatoire
        public int? QuantiteReelle { get; set; }
        
        [MaxLength(20)]
        public string Statut { get; set; } = "Non validé"; // Par défaut Non validé

        public string ?TYPE_APPUI { get; set; }
        public string ?PARTENAIRES { get; set; }
        public string ?PRECISER_AUTRE { get; set; }
        public string? COMMENTAIRE { get; set; }

        public DateTime? DateDistribution { get; set; }

        public int UserID { get; set; }
        public string NIVEAU_DE_REALISATION { get; set; } = "NON REALISE";
        public DateTime? DATEREA { get; set; }
        [NotMapped]
        public bool IsValidated { get; set; } = false; // vrai si validé
        public string ? AUTRE_TYPE_APPUI { get; set; }
        


        // Navigation
        public Distribution Distribution { get; set; }
        public user user { get; set; }
    }
}
