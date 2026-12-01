using System.Data;

namespace HonestPlatesMVC.Models.Tools
{
    /* =====================================================================================
       LEARNING OPPORTUNITY (Tri): RATING TREND CHART with ScottPlot
       The profile's Rating trend chart, drawn on the server in C# with ScottPlot
       (a .NET charting library, NuGet package "ScottPlot"). No JavaScript: the page gets a finished PNG picture.
       Data: RatingDB.GetMonthlyRatings (TP_GetMonthlyRatings); shown by RestaurantController.Profile.
       =====================================================================================
       Came from the ScottPlot 5 Cookbook (scottplot.net/cookbook/5): Scatter plots, Customizing Ticks, Axis Limits.
    */
    public class RatingChart
    {
        // A trend needs at least this many months of reviews
        public const int MinimumMonths = 2;

        private const int ChartWidth = 800;
        private const int ChartHeight = 320;

        // Draws one point per month (TP_GetMonthlyRatings rows: ReviewYear, ReviewMonth, AvgOverall, ReviewCount)
        // and returns the PNG as Base64 text, so the view can show it with <img src="data:image/png;base64,...">.
        public static string ToBase64Png(DataTable months)
        {
            int count = months.Rows.Count;
            double[] positions = new double[count];
            double[] averages = new double[count];
            string[] labels = new string[count];

            for (int i = 0; i < count; i++)
            {
                DataRow row = months.Rows[i];
                DateTime month = new DateTime(Convert.ToInt32(row["ReviewYear"]), Convert.ToInt32(row["ReviewMonth"]), 1);

                positions[i] = i;                                                   // one evenly spaced spot per month
                averages[i] = Math.Round(Convert.ToDouble(row["AvgOverall"]), 2);
                labels[i] = month.ToString("MMM yy");                               // "Dec 25"
            }

            ScottPlot.Plot plot = new ScottPlot.Plot();

            // The line, in the site's red (#c43030), with a dot on each month
            ScottPlot.Plottables.Scatter line = plot.Add.Scatter(positions, averages);
            line.Color = new ScottPlot.Color(196, 48, 48);
            line.LineWidth = 3;
            line.MarkerSize = 9;

            // Month names along the bottom, and the 1-5 star scale up the side
            plot.Axes.Bottom.SetTicks(positions, labels);
            double[] stars = { 1, 2, 3, 4, 5 };
            string[] starLabels = { "1", "2", "3", "4", "5" };
            plot.Axes.Left.SetTicks(stars, starLabels);
            plot.YLabel("Average overall rating");

            // Always show the whole 0-5 scale, so a small dip doesn't look like a crash
            plot.Axes.SetLimits(-0.5, count - 0.5, 0, 5.3);

            byte[] png = plot.GetImageBytes(ChartWidth, ChartHeight, ScottPlot.ImageFormat.Png);
            return Convert.ToBase64String(png);
        }
    }
}
