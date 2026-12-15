namespace RateCheckAPI.Models
{
    public class AdviceRequest
    {
        public string ItemName { get; set; } = string.Empty;
        public decimal RussiaPrice { get; set; }
        public List<ForeignOffer> ForeignOffers { get; set; } = new();
    }

    public class ForeignOffer
    {
        public string Country { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    public class AdviceResult
    {
        public string ItemName { get; set; } = string.Empty;
        public string BestCountry { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;
        public List<CountryComparison> Comparison { get; set; } = new();
    }

    public class CountryComparison
    {
        public string Country { get; set; } = string.Empty;
        public decimal PriceRub { get; set; }
        public decimal SavingsPercent { get; set; }
        public int Rank { get; set; }
    }
}