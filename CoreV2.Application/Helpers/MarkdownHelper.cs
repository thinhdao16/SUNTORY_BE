using System;
using System.Text;
using Markdig;
using Markdig.Renderers.Normalize;
using Markdig.Syntax;

namespace CoreV2.Application.Helpers
{
	public class MarkdownHelper
	{
        public static string? RemoveH1(string? markdown)
        {
            if(string.IsNullOrEmpty(markdown))
            {
                return "";
            }

            var pipeline = new MarkdownPipelineBuilder().Build();
            var document = Markdown.Parse(markdown, pipeline);

            for (int i = document.Count - 1; i >= 0; i--)
            {
                if (document[i] is HeadingBlock heading && heading.Level == 1)
                {
                    document.RemoveAt(i);
                }
            }

            using var writer = new StringWriter();
            var renderer = new NormalizeRenderer(writer);
            pipeline.Setup(renderer);
            renderer.Render(document);
            writer.Flush();
            return writer.ToString();
        }
    }
}

