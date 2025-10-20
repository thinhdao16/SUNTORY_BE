using System;
using System.Text;
using System.Text.RegularExpressions;

namespace CoreV2.Application.Helpers
{
    public class HtmlHelper
    {
        public static string RemoveH1(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }

            var pattern = @"<h1\b[^>]*>.*?</h1>";
            var result = Regex.Replace(text, pattern, "", RegexOptions.Singleline);

            return result;
        }

        public static string CovertArticle(string input)
        {
            var article = ParseArticle(input);
            var sb = new StringBuilder();

            foreach (var section in article)
            {
                sb.AppendLine($"<h2>{section.Key}</h2>");
                sb.AppendLine($"<p>{section.Value}</p>");
            }

            return sb.ToString();
        }

        public static Dictionary<string, string> ParseArticle(string input)
        {
            var sections = new Dictionary<string, string>();

            // Regular expression to find sections marked by **
            string pattern = @"\*\*(.*?)\*\*";
            var matches = Regex.Matches(input, pattern);

            for (int i = 0; i < matches.Count; i++)
            {
                var title = matches[i].Groups[1].Value.Trim();
                var startIndex = matches[i].Index + matches[i].Length;

                string content;
                if (i + 1 < matches.Count)
                {
                    var endIndex = matches[i + 1].Index;
                    content = input.Substring(startIndex, endIndex - startIndex).Trim();
                }
                else
                {
                    content = input.Substring(startIndex).Trim();
                }

                sections[title] = content;
            }

            return sections;
        }

        public static (string, List<string>) MergeContentWithImages(string mainText, string htmlInput)
        {
            var images = ExtractImages(htmlInput);

            var sb = new StringBuilder();
            string pattern = @"\*\*(.*?)\*\*";

            var sections = Regex.Split(mainText, pattern);

            int imageIndex = 0;
            for (int i = 0; i < sections.Length; i++)
            {
                if (i % 2 == 1) // Title
                {
                    sb.AppendLine($"<h2>{sections[i].Trim()}</h2>");
                }
                else if (!string.IsNullOrWhiteSpace(sections[i])) // Content
                {
                    var content = sections[i].Trim();

                    // Handle list items (split by "* ")
                    if (content.Contains("*"))
                    {
                        var splitContent = Regex.Split(content, @"(?=\* )");
                        sb.AppendLine("<ul>");
                        foreach (var part in splitContent)
                        {
                            if (part.TrimStart().StartsWith("*"))
                            {
                                sb.AppendLine($"<li>{part.TrimStart('*').Trim()}</li>");
                            }
                            else if (!string.IsNullOrWhiteSpace(part))
                            {
                                sb.AppendLine($"<p>{part.Trim()}</p>");
                            }
                        }
                        sb.AppendLine("</ul>");
                    }
                    else
                    {
                        sb.AppendLine($"<p>{content}</p>");
                    }

                    // Insert an image if available
                    if (imageIndex < images.Count)
                    {
                        sb.AppendLine($"<img src='{images[imageIndex]}' alt='Embedded Image {imageIndex + 1}'/>");
                        imageIndex++;
                    }
                }
            }

            // Append remaining images (if any) at the end
            while (imageIndex < images.Count)
            {
                sb.AppendLine($"<img src='{images[imageIndex]}' alt='Extra Image {imageIndex + 1}'/>");
                imageIndex++;
            }

            return (sb.ToString(), images);
        }

        public static List<string> ExtractImages(string htmlInput)
        {
            var images = new List<string>();
            string imgPattern = "<img[^>]+src=['\"]([^'\"]+)['\"]";

            foreach (Match match in Regex.Matches(htmlInput, imgPattern))
            {
                if (match.Groups.Count > 1)
                {
                    string src = match.Groups[1].Value;
                    if (src.StartsWith("http://") || src.StartsWith("https://"))
                    {
                        images.Add(src);
                    }
                }
            }

            return images;
        }
    }
}

