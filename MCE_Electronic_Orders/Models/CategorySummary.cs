namespace MCE_Electronic_Orders.Models
{
    public class CategorySummary
    {
        public int FoodCount { get; set; }
        public string FoodCountPercent { get; set; }
        public decimal FoodSales { get; set; }
        public string FoodSalesPercent { get; set; }

        public int NonFoodCount { get; set; }
        public string NonFoodCountPercent { get; set; }
        public decimal NonFoodSales { get; set; }
        public string NonFoodSalesPercent { get; set; }

        public int InvestCount { get; set; }
        public string InvestCountPercent { get; set; }
        public decimal InvestSales { get; set; }
        public string InvestSalesPercent { get; set; }

        public int TotalCount { get; set; }
        public decimal TotalSales { get; set; }
    }
}
