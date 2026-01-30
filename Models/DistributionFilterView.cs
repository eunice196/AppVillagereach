namespace App.Models
{
    public class DistributionFilterView
    {
        public List<Distribution> Distribution { get; set; }

        // Filtres
        public string? SelectedRegion { get; set; }
        public string? SelectedDistrict { get; set; }
        public string? SelectedPres { get; set; }

        // Listes pour dropdowns
        public List<string> Regions { get; set; }
        public List<string> Districts { get; set; }
        public List<string> PresList { get; set; }
    }
}
