using System.ComponentModel.DataAnnotations;

namespace App.Models
{
    public class Users
    {
            [Key]
            public int UserID { get; set; }
            public string Nom { get; set; }
            public string Prenom { get; set; }
            public string Email { get; set; }
            public string MotDePasse { get; set; }
            public int RoleID { get; set; } // 1=Admin, 2=User
            public string REGION { get; set; }

        
    }
}
