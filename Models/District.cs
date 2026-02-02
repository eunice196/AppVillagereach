using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace App.Models
{
   

        [Table("Districts")]
        public class District
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.None)]
            public int Id { get; set; }

            [Required]
            [StringLength(255)]
            public string Name { get; set; }

            public int RegionId { get; set; }

            [ForeignKey(nameof(RegionId))]
            public Region Region { get; set; }

            public override bool Equals(object? obj)
            {
                return base.Equals(obj);
            }

            public override int GetHashCode()
            {
                return base.GetHashCode();
            }

            public override string? ToString()
            {
                return base.ToString();
            }
        }
}
