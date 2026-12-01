using System.Data;

namespace HonestPlatesMVC.Models.Objects
{
    // What similar dishes cost on other menus (TP_GetPriceSuggestion), for the rep's Menu page.
    public class PriceSuggestion
    {
        public string DishName { get; set; } = "";
        public int ItemCount { get; set; }
        public decimal AvgPrice { get; set; }
        public decimal LowPrice { get; set; }
        public decimal HighPrice { get; set; }

        // Fills it from TP_GetPriceSuggestion's one row. With no matches the prices come back NULL, so they stay 0.
        public PriceSuggestion(string dishName, DataRow row)
        {
            DishName = dishName;
            ItemCount = Convert.ToInt32(row["ItemCount"]);
            if (ItemCount > 0)
            {
                AvgPrice = Convert.ToDecimal(row["AvgPrice"]);
                LowPrice = Convert.ToDecimal(row["LowPrice"]);
                HighPrice = Convert.ToDecimal(row["HighPrice"]);
            }
        }

        // The line shown under the form, like "Similar dishes: avg $14.50 (low $11.00, high $18.00) from 6 items".
        public string Summary()
        {
            if (ItemCount == 0)
            {
                return "No priced dishes like \"" + DishName + "\" on other menus yet. Try fewer or different words.";
            }

            string items = " items";
            if (ItemCount == 1)
            {
                items = " item";
            }
            return "Similar dishes to \"" + DishName + "\": avg " + AvgPrice.ToString("C") +
                   " (low " + LowPrice.ToString("C") + ", high " + HighPrice.ToString("C") + ") from " + ItemCount + items + ".";
        }
    }
}
