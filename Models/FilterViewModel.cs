namespace App.Models
{
    public class FilterViewModel
    {
        public int? SelectedRegionId { get; set; }
        public int? SelectedDistrictId { get; set; }
        public List<Region> Regions { get; set; } = new List<Region>();
        public List<District> Districts { get; set; } = new List<District>();
    }

}