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
        public string Statut { get; set; }
        public string ?TYPE_APPUI { get; set; }
        public string ?PARTENAIRES { get; set; }
        public string ?PRECISER_AUTRE { get; set; }
        public string? COMMENTAIRE { get; set; }

        public DateTime? DateDistribution { get; set; }

        public int UserID { get; set; }

        // Navigation
        public Distribution Distribution { get; set; }
        public user user { get; set; }
    }
}
