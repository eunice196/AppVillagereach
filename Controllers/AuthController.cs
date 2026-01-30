using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace App.Controllers
{
    public class AuthController : Controller

    {
        //GET
        public ActionResult Login()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> Login(string Prenom, string MotDePasse)
        {
            string connStr = @"Server=DESKTOP-U351MIA\SQLEXPRESS;Database=db_ORAU;Trusted_Connection=True;TrustServerCertificate=True;";

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT UserID, RoleID, REGION FROM Users WHERE Prenom=@Prenom AND MotDePasse=@MotDePasse";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Prenom", Prenom);
                cmd.Parameters.AddWithValue("@MotDePasse", MotDePasse);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    int userId = reader.GetInt32(reader.GetOrdinal("UserID"));
                    int roleID = reader.GetInt32(reader.GetOrdinal("RoleID"));
                    string region = reader.IsDBNull(reader.GetOrdinal("REGION")) ? "" : reader.GetString(reader.GetOrdinal("REGION"));
                    


                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                        new Claim(ClaimTypes.Name, Prenom),
                        new Claim(ClaimTypes.Role, roleID == 1 ? "Admin" : "User"),
                        new Claim("RoleID", roleID.ToString()),

                        new Claim("Region", region)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                    };

                    await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

                    if (roleID == 1)
                        return RedirectToAction("Index", "Dashboard");
                    else
                        return RedirectToAction("Index", "EtatStock");
                }
            }

            ViewBag.Error = "Identifiants incorrects";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
