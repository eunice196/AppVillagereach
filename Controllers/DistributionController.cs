using App.Data;
using App.Models;
using App.Models.ViewModels;
using App.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace App.Controllers {


    [Authorize]
    public class DistributionController : Controller
    {
        private readonly AppDbContext _context;
        

        public DistributionController(AppDbContext context)
        {
            _context = context;
           
        }

        //  PAGE REGIONALE 


        
          public IActionResult Regional()
        {
            string userRegion = User.Claims.FirstOrDefault(c => c.Type == "Region")?.Value;
            if (string.IsNullOrEmpty(userRegion))
                return Unauthorized("Utilisateur non connecté ou région non définie.");

            // On récupère les distributions principales
            var distributions = _context.Distributions
                .Where(d => d.REGION_RECEVEUR == userRegion)
                .ToList();

            // On construit le ViewModel
            var data = distributions.Select(d =>
            {
                var suivi = _context.DistributionRegionales
                    .FirstOrDefault(s => s.DistributionID == d.DistributionID);

                return new DistributionRegionaleViewModel
                {
                    DistributionID = d.DistributionID,
                    PRES_ORIGINE = d.PRES_DONNEUR,
                    REGION_ORIGINE = d.REGION_DONNEUR,
                    DISTRICT_ORIGINE = d.DISTRICT_DONNEUR,
                    SITE_ORIGINE = d.SITE_DONNEUR,
                    CODE_PRODUIT = d.CODE_PRODUIT,
                    PRODUIT = d.PRODUIT,
                    Conditionnement = d.Conditionnement,
                    QUANTITE_THEORIQUE = d.QTE,
                    SITE_DESTINATAIRE = d.SITE_RECEVEUR,
                    DISTRICT_DESTINATAIRE = d.DISTRICT_RECEVEUR,
                    REGION_DESTINATAIRE = d.REGION_RECEVEUR,
                    PRES_DESTINATAIRE = d.PRES_RECEVEUR,

                    QUANTITE_REELLE = suivi?.QuantiteReelle,
                    Statut = suivi?.Statut ?? "Non validé",
                    DATE = suivi?.DateDistribution,
                    EstValidee = suivi?.Statut == "Validé"
                };
            }).ToList();

            return View(data);
        }

        [HttpPost]
        public IActionResult UpdateDistributions(List<DistributionRegionaleViewModel> model)
        {
            var userClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userClaim == null) return Unauthorized("Utilisateur non connecté.");
            int currentUserId = int.Parse(userClaim.Value);

            foreach (var item in model)
            {
                var distribution = _context.Distributions
                    .FirstOrDefault(d => d.DistributionID == item.DistributionID);

                if (distribution == null) continue;

                var suivi = _context.DistributionRegionales
                    .FirstOrDefault(s => s.DistributionID == item.DistributionID);

                if (item.Statut == "Validé")
                {
                    distribution.Statut = "Validé";

                    if (suivi == null)
                    {
                        suivi = new DistributionRegionale
                        {
                            DistributionID = item.DistributionID,
                            QuantiteReelle = item.QUANTITE_REELLE,
                            Statut = item.Statut,
                            DateDistribution = item.DATE,
                            UserID = currentUserId
                        };
                        _context.DistributionRegionales.Add(suivi);
                    }
                    else
                    {
                        // Mise à jour de la ligne existante, pas de doublon
                        suivi.QuantiteReelle = item.QUANTITE_REELLE;
                        suivi.Statut = item.Statut;
                        suivi.DateDistribution = item.DATE;
                        suivi.UserID = currentUserId;
                    }
                }
                else
                {
                    // Non validé → on ne change rien dans DistributionRegionales
                    distribution.Statut ??= "Non validé";
                }
            }

            _context.SaveChanges();
            return RedirectToAction(nameof(Regional));
        }



        //  PAGE INDEX (FILTRES)

        public async Task<IActionResult> Index(
      string? selectedRegion,
      string? selectedDistrict,
      string? selectedPres)
        {
            // 🔹 Récupération des listes (depuis StockBrut)
            var regions = await _context.StockBruts
                .Where(x => x.REGION != null)
                .Select(x => x.REGION)
                .Distinct()
                .ToListAsync();

            var districts = await _context.StockBruts
                .Where(x => x.DISTRICT != null)
                .Select(x => x.DISTRICT)
                .Distinct()
                .ToListAsync();

            var presList = await _context.StockBruts
                .Where(x => x.PRES != null)
                .Select(x => x.PRES)
                .Distinct()
                .ToListAsync();

            // 🔹 Jointure Distribution ↔ StockBrut
            var query =
                from d in _context.Distributions
                join e in _context.StockBruts
                    on d.SITE_DONNEUR equals e.SITE
                select new { d, e };

            // 🔹 Filtres
            if (!string.IsNullOrEmpty(selectedRegion))
                query = query.Where(x => x.e.REGION == selectedRegion);

            if (!string.IsNullOrEmpty(selectedDistrict))
                query = query.Where(x => x.e.DISTRICT == selectedDistrict);

            if (!string.IsNullOrEmpty(selectedPres))
                query = query.Where(x => x.e.PRES == selectedPres);

            var distributions = await query
                .Select(x => x.d)
                .ToListAsync();

            // 🔹 ViewModel
            var vm = new DistributionFilterView
            {
                Distribution = distributions,
                Regions = regions,
                Districts = districts,
                PresList = presList,
                SelectedRegion = selectedRegion,
                SelectedDistrict = selectedDistrict,
                SelectedPres = selectedPres
            };

            return View(vm);
        }


        // DistributionController.cs
        public IActionResult SuiviRedistribution()
        {
            var data = (
                from d in _context.Distributions
                join dr in _context.DistributionRegionales
                    on d.DistributionID equals dr.DistributionID
                select new SuiviRedistributionViewModel
                {
                    DistributionID = dr.DistributionID,
                    PRES_DONNEUR = d.PRES_DONNEUR,
                    REGION_DONNEUR = d.REGION_DONNEUR,
                    DISTRICT_DONNEUR = d.DISTRICT_DONNEUR,
                    SITE_DONNEUR = d.SITE_DONNEUR,
                    CODE_PRODUIT = d.CODE_PRODUIT,
                    PRODUIT = d.PRODUIT,
                    Conditionnement = d.Conditionnement,
                    QUANTITE_REELLE = dr.QuantiteReelle,
                    SITE_RECEVEUR = d.SITE_RECEVEUR,
                    DateDistribution = dr.DateDistribution,
                    NIVEAU_DE_REALISATION = dr.NIVEAU_DE_REALISATION ?? "NON REALISE",
                    TYPE_APPUI = (dr.TYPE_APPUI ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    AUTRE_TYPE_APPUI = dr.AUTRE_TYPE_APPUI,
                    PARTENAIRES = dr.PARTENAIRES,
                    PRECISER_AUTRE = dr.PRECISER_AUTRE,
                    COMMENTAIRE = dr.COMMENTAIRE,
                    IsValidated = dr.IsValidated // boolean en BDD
                }).ToList();

            // Ajouter les options pour les selects
            foreach (var item in data)
            {
                item.NIVEAU_DE_REALISATIONOptions = new List<SelectListItem>
        {
            new SelectListItem { Text = "NON REALISE", Value = "NON REALISE" },
            new SelectListItem { Text = "REALISE", Value = "REALISE" }
        };

            }
            return View(data);
        }

        [HttpPost]
        public IActionResult ValiderSuivi([FromBody] SuiviRedistributionViewModel model)
        {
            var dr = _context.DistributionRegionales.FirstOrDefault(x => x.DistributionID == model.DistributionID);
            if (dr != null)
            {
                dr.NIVEAU_DE_REALISATION = model.NIVEAU_DE_REALISATION;
                dr.TYPE_APPUI = model.TYPE_APPUI != null ? string.Join(";", model.TYPE_APPUI) : null;
                dr.AUTRE_TYPE_APPUI = model.AUTRE_TYPE_APPUI;
                dr.PARTENAIRES = model.PARTENAIRES;
                dr.PRECISER_AUTRE = model.PRECISER_AUTRE;
                dr.COMMENTAIRE = model.COMMENTAIRE;
                dr.DATEREA = model.DATEREA;
                dr.IsValidated = true;

                _context.SaveChanges();
            }

            return Json(true);
        }



        // Export CSV
        public async Task<IActionResult> ExportCsv(string site_donneur, string region_donneur, string district_donneur, string pres_donneur, string region_receveur, string district_receveur, string pres_receveur, string site_receveur)
        {
            var query = _context.Distributions.AsQueryable();

            if (!string.IsNullOrEmpty(site_donneur))
                query = query.Where(s => s.SITE_DONNEUR == site_donneur);
            if (!string.IsNullOrEmpty(region_donneur))
                query = query.Where(s => s.REGION_DONNEUR == region_donneur);
            if (!string.IsNullOrEmpty(district_donneur))
                query = query.Where(s => s.DISTRICT_DONNEUR == district_donneur);
            if (!string.IsNullOrEmpty(pres_donneur))
                query = query.Where(s => s.PRES_DONNEUR == pres_donneur);

            if (!string.IsNullOrEmpty(site_receveur))
                query = query.Where(s => s.SITE_RECEVEUR == site_receveur);
            if (!string.IsNullOrEmpty(region_receveur))
                query = query.Where(s => s.REGION_RECEVEUR == region_receveur);
            if (!string.IsNullOrEmpty(district_receveur))
                query = query.Where(s => s.DISTRICT_RECEVEUR == district_receveur);
            if (!string.IsNullOrEmpty(pres_receveur))
                query = query.Where(s => s.PRES_RECEVEUR == pres_receveur);

            var distributions = await query.ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("PRES_ORIGINE,REGION_ORIGINE,DISTRICT_ORIGINE,SITE_ORIGINE,CODE_PRODUIT,QTE_TRANSFERT_SUGGEREE,SITE_DESTINATAIRE, DISTRICT_DESTINATAIRE,REGION_DESTINATAIRE, PRES_DESTINATAIRE");
            foreach (var s in distributions)
            {
                sb.AppendLine($"{s.PRES_DONNEUR},{s.REGION_DONNEUR},{s.DISTRICT_DONNEUR},{s.SITE_DONNEUR},{s.CODE_PRODUIT},{s.QTE},{s.SITE_RECEVEUR},{s.DISTRICT_RECEVEUR},{s.REGION_RECEVEUR},{s.PRES_RECEVEUR}");
            }

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "Distribution" +
                ".csv");
        }

        // Distribution nationale

        public async Task<IActionResult> National()
        {
            var data = await _context.Distributions
                .OrderBy(d => d.REGION_DONNEUR)
                .ToListAsync();

            return View(data);
        }


    }
}

















