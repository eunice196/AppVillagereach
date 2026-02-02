using App.Data;
using App.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;

namespace App.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        private readonly AppDbContext _context;

        public UserController(AppDbContext context)
        {
            _context = context;
        }

        // GET : Afficher le formulaire
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST : Recevoir le formulaire
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Users model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.RoleID == 1) model.REGION = null;

            _context.Users.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // GET : Liste des utilisateurs
        [HttpGet]
        public IActionResult Index()
        {
            var users = _context.Users.ToList();
            return View(users);
        }
    }
}
