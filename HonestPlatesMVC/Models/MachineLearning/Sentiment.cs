using Microsoft.ML;

namespace HonestPlatesMVC.Models.MachineLearning
{
    // =====================================================================================
    // LEARNING OPPORTUNITY (Thimmy): MACHINE LEARNING with ML.NET (review sentiment)
    //   - HonestPlates.SentimentTrainer trains + tests a model on 3,000 labelled sentences
    //     (UCI Yelp/Amazon/IMDb; 84% accuracy on held-back sentences) and saves MLModels\SentimentModel.zip.
    //   - This class loads that model and labels any review text "Positive" or "Negative".
    //   - ReviewDB.SaveSentiment stores the label; the profile shows the badges and "% positive".
    // =====================================================================================

    public class Sentiment
    {
        // Shared by every request. Loads ONCE from the zip.
        private static MLContext MLContext = new MLContext();
        private static ITransformer model;

        // Return Positive, Negative, or Blank if empty text, text with no letters, or model cant be used
        public static string Predict (string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "";
            }

            // The model learned from words. Text with no letters at all (only symbols, numbers or emojis,
            // like "!!!!!!!!!!" or ":) :) :)") gives it nothing to read, so it would only guess.
            // Those get no label: no badge, and not counted in "% positive" (TP_SaveSentiment saves blank as NULL).
            if (!HasLetter(text))
            {
                return "";
            }

            try
            {
                if(model == null)
                {
                    string modelPath = Path.Combine(AppContext.BaseDirectory, "MLModels", "SentimentModel.zip");
                    DataViewSchema inputSchema;
                    model = MLContext.Model.Load(modelPath, out inputSchema);
                }

                // Makes one guess at a time: Data goes in, Prediction output
                PredictionEngine<SentimentData, SentimentPrediction> engine = 
                    MLContext.Model.CreatePredictionEngine<SentimentData, SentimentPrediction>(model);

                SentimentData input = new SentimentData();
                input.SentimentText = text;
                SentimentPrediction result = engine.Predict(input);

                if (result.Prediction)
                {
                    return "Positive";
                }
                return "Negative";
            }
            catch (Exception)
            {
                return "";
            }
        }

        // True if the text has at least one letter (a-z, A-Z, or a letter from another language)
        private static bool HasLetter(string text)
        {
            foreach (char c in text)
            {
                if (char.IsLetter(c))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
