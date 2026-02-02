using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using App.Models;
using App.Models.ViewModels;
using App.Data; // 👈 TRÈS IMPORTANT : namespace du DbContext

namespace App.Controllers
{
    public class LocationController : Controller
    {
        private readonly ApplicationDbContext _context;

        // ✅ CONSTRUCTEUR OBLIGATOIRE
        public LocationController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new FilterViewModel
            {
                Regions = await _context.Regions
                    .OrderBy(r => r.Name)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetDistrictsByRegion(int regionId)
        {
            var districts = await _context.Districts
                .Where(d => d.RegionId == regionId)
                .OrderBy(d => d.Name)
                .Select(d => new { id = d.Id, name = d.Name })
                .ToListAsync();

            return Json(districts);
        }
    }
}
