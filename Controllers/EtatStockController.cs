using App.Data;
using App.Models;
using App.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace App.Controllers
{
    public class EtatStockController : Controller
    {
        private readonly AppDbContext _context;

        public EtatStockController(AppDbContext context)
        {
            _context = context;
        }

        //FILTRE
        public async Task<IActionResult> Index(
            string SelectedRegion,
            string SelectedDistrict,
            string SelectedPres)
        {
            var query = _context.StockBruts.AsQueryable();
            if (!string.IsNullOrEmpty(SelectedRegion))
                query = query.Where(s => s.REGION == SelectedRegion);

            if (!string.IsNullOrEmpty(SelectedDistrict))
                query = query.Where(s => s.DISTRICT == SelectedDistrict);

            if (!string.IsNullOrEmpty(SelectedPres))
                query = query.Where(s => s.PRES == SelectedPres);

            var vm = new EtatStockViewModel
            {
                Stocks = await query.ToListAsync(),
                SelectedRegion = SelectedRegion,
                SelectedDistrict = SelectedDistrict,
                SelectedPres = SelectedPres,
                Regions = await _context.StockBruts.Select(s => s.REGION).Distinct().ToListAsync(),
                Districts = await _context.StockBruts.Select(s => s.DISTRICT).Distinct().ToListAsync(),
                PresList = await _context.StockBruts.Select(s => s.PRES).Distinct().ToListAsync()
            };

            return View(vm);
        }
        // Export CSV
        public async Task<IActionResult> ExportCsv(string region, string district, string pres)
        {
            var query = _context.StockBruts.AsQueryable();

            if (!string.IsNullOrEmpty(region))
                query = query.Where(s => s.REGION == region);
            if (!string.IsNullOrEmpty(district))
                query = query.Where(s => s.DISTRICT == district);
            if (!string.IsNullOrEmpty(pres))
                query = query.Where(s => s.PRES == pres);

            var stocks = await query.ToListAsync();
            var sb = new StringBuilder();
            sb.AppendLine("PRES,REGION,DISTRICT,SITE,CODE_PRODUIT,PRODUIT,Conditionnement,SDU,CMM");
            foreach (var s in stocks)
            {
                sb.AppendLine($"{s.PRES},{s.REGION},{s.DISTRICT},{s.SITE},{s.CODE_PRODUIT},{s.PRODUIT},{s.Conditionnement},{s.SDU},{s.CMM}");
            }

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "EtatStock.csv");
        }

        // Export Excel
        public async Task<IActionResult> ExportExcel(string region, string district, string pres)
        {
            var query = _context.StockBruts.AsQueryable();

            if (!string.IsNullOrEmpty(region))
                query = query.Where(s => s.REGION == region);
            if (!string.IsNullOrEmpty(district))
                query = query.Where(s => s.DISTRICT == district);
            if (!string.IsNullOrEmpty(pres))
                query = query.Where(s => s.PRES == pres);

            var stocks = await query.ToListAsync();
            // Définir la licence EPPlus pour usage non commercial
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("EtatStock");
                ws.Cells["A1"].LoadFromCollection(stocks, true);
                var stream = new MemoryStream(package.GetAsByteArray());
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "EtatStock.xlsx");
            }
        }
    }
}