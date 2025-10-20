using System.Text.Json;

namespace CoreV2.Application.Helpers
{
    public static class StringHelper
    {
        public static string ExtractFieldFromStringJson(string jsonInput, string fieldName, int maxLength = 10)
        {
            try
            {
                if (string.IsNullOrEmpty(jsonInput) || string.IsNullOrEmpty(fieldName))
                {
                    return string.Empty;
                }

                using JsonDocument document = JsonDocument.Parse(jsonInput);
                string combinedField = string.Empty;

                foreach (JsonElement element in document.RootElement.EnumerateArray())
                {
                    if (element.TryGetProperty(fieldName, out JsonElement fieldElement))
                    {
                        if (fieldElement.ValueKind == JsonValueKind.String)
                        {
                            combinedField += fieldElement.GetString();
                        }
                        else if (fieldElement.ValueKind == JsonValueKind.Array)
                        {
                            foreach (JsonElement arrayElement in fieldElement.EnumerateArray())
                            {
                                if (arrayElement.ValueKind == JsonValueKind.String)
                                {
                                    combinedField += arrayElement.GetString();
                                }
                            }
                        }
                    }
                }

                if (combinedField.Length > maxLength)
                {
                    return combinedField.Substring(0, maxLength);
                }

                return combinedField;
            }
            catch (JsonException)
            {
                return string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}

