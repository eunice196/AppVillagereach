using App.Data;
using App.Models;
using App.Models.ViewModels;
using App.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            
            string region = User.Claims.FirstOrDefault(c => c.Type == "Region")?.Value;

            var userRegion = User.Claims.FirstOrDefault(c => c.Type == "Region")?.Value;
            if (string.IsNullOrEmpty(userRegion))
            {
                return Unauthorized("Utilisateur non connecté ou région non définie.");
            }



            var data = _context.Distributions
                .Where(d => d.REGION_RECEVEUR == userRegion)
                .Select(d => new DistributionRegionaleViewModel
                {
                    DistributionID = d.DistributionID,

                    PRES_ORIGINE = d.PRES_DONNEUR,
                    REGION_ORIGINE = d.REGION_DONNEUR,
                    DISTRICT_ORIGINE = d.DISTRICT_DONNEUR,
                    SITE_ORIGINE = d.SITE_DONNEUR,

                    CODE_PRODUIT = d.CODE_PRODUIT,
                   QUANTITE_THEORIQUE = d.QTE,
                    SITE_DESTINATAIRE = d.SITE_RECEVEUR,
                    DISTRICT_DESTINATAIRE = d.DISTRICT_RECEVEUR,
                    REGION_DESTINATAIRE = d.REGION_RECEVEUR,
                    PRES_DESTINATAIRE = d.PRES_RECEVEUR,

                    QUANTITE_REELLE = _context.DistributionRegionales
                        .Where(s => s.DistributionID == d.DistributionID)
                        .Select(s => s.QuantiteReelle)
                        .FirstOrDefault(),

                    Statut = _context.DistributionRegionales
                        .Where(s => s.DistributionID == d.DistributionID)
                        .Select(s => s.Statut)
                        .FirstOrDefault() ?? "Non Validé",

                    DATE = _context.DistributionRegionales
                        .Where(s => s.DistributionID == d.DistributionID)
                        .Select(s => s.DateDistribution)
                        .FirstOrDefault(),
                })
                .ToList();

            return View(data);
        }

        [HttpPost]
        public IActionResult UpdateDistributions(List<DistributionRegionaleViewModel> model)
        {
            // Récupérer l'ID de l'utilisateur connecté
            var userClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userClaim == null)
            {
                // Si pas connecté → on bloque
                return Unauthorized("Utilisateur non connecté.");
            }
            int currentUserId = int.Parse(userClaim.Value);

            foreach (var item in model)
            {
                // On ne traite que les lignes validées
                if (item.Statut != "Validé")
                    continue;

                // Cherche la distribution régionale existante
                var suivi = _context.DistributionRegionales
                    .FirstOrDefault(s => s.DistributionID == item.DistributionID);

                if (suivi == null)
                {
                    // Crée une nouvelle ligne avec un UserID valide
                    suivi = new DistributionRegionale
                    {
                        DistributionID = item.DistributionID,
                        QuantiteReelle = item.QUANTITE_REELLE,
                        Statut = item.Statut,
                        DateDistribution = item.DATE,
                        UserID = currentUserId // ⚡ FK valide
                    };
                    _context.DistributionRegionales.Add(suivi);
                }
                else
                {
                    // Met à jour la ligne existante
                    suivi.QuantiteReelle = item.QUANTITE_REELLE;
                    suivi.Statut = item.Statut;
                    suivi.DateDistribution = item.DATE;
                    suivi.UserID = currentUserId; // ⚡ FK valide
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


        // Suivi Redistribution
        public IActionResult SuiviRedistribution()
        {
            var data = (
                from d in _context.Distributions
                join dr in _context.DistributionRegionales
                    on d.DistributionID equals dr.DistributionID
                where dr.Statut != null
                      && dr.Statut.Contains("Valid")
                select new SuiviRedistributionViewModel
                {
                    DistributionID = dr.DistributionID,

                    PRES_DONNEUR = d.PRES_DONNEUR,
                    REGION_DONNEUR = d.REGION_DONNEUR,
                    DISTRICT_DONNEUR = d.DISTRICT_DONNEUR,
                    SITE_DONNEUR = d.SITE_DONNEUR,

                    CODE_PRODUIT = d.CODE_PRODUIT,
                    QUANTITE_REELLE = dr.QuantiteReelle,

                    SITE_RECEVEUR = d.SITE_RECEVEUR,
                    Statut = dr.Statut,
                    DateDistribution = dr.DateDistribution,

                    // Correction CS0854 : on ne peut pas utiliser .Split(';') dans une expression LINQ to Entities
                    // On récupère la string, puis on convertit en List<string> après l'exécution de la requête
                    TYPE_APPUI = null, // sera rempli après
                    PARTENAIRES = dr.PARTENAIRES,
                    PRECISER_AUTRE = dr.PRECISER_AUTRE,
                    COMMENTAIRE = dr.COMMENTAIRE
                }
            ).ToList();

            // Conversion TYPE_APPUI string → List<string> après récupération des données
            foreach (var item in data)
            {
                var dr = _context.DistributionRegionales.FirstOrDefault(x => x.DistributionID == item.DistributionID);
                item.TYPE_APPUI = dr?.TYPE_APPUI != null
                    ? dr.TYPE_APPUI.Split(new[] { ';' }, StringSplitOptions.None).ToList()
                    : new List<string>();
            }

            return View(data);
        }


        [HttpPost]
        public IActionResult PostSuiviRedistribution(List<SuiviRedistributionViewModel> model)
        {
            foreach (var item in model)
            {
                var ligne = _context.DistributionRegionales
                    .FirstOrDefault(x => x.DistributionID == item.DistributionID);

                if (ligne != null)
                {
                    // Conversion List → string
                    ligne.TYPE_APPUI = item.TYPE_APPUI != null && item.TYPE_APPUI.Any()
                        ? string.Join(";", item.TYPE_APPUI)
                        : null;

                    ligne.PARTENAIRES = item.PARTENAIRES;
                    ligne.PRECISER_AUTRE = item.PRECISER_AUTRE;
                    ligne.COMMENTAIRE = item.COMMENTAIRE;
                }
            }

            _context.SaveChanges();

            return RedirectToAction("SuiviRedistribution");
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

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "EtatStock.csv");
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

















