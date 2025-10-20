using System;
using System.Text;
using RazorEngineCore;

namespace CoreV2.Application.Helpers
{
	public class EmailTempleteHelper
	{
        public static string GetEmailTemplate<T>(string emailTemplate, T emailTemplateModel)
        {
            string mailTemplate = LoadTemplate(emailTemplate);

            IRazorEngine razorEngine = new RazorEngine();
            IRazorEngineCompiledTemplate<RazorEngineTemplateBase<T>> modifiedMailTemplate = razorEngine.Compile<RazorEngineTemplateBase<T>>(mailTemplate,
                builder =>
                {
                    builder.AddAssemblyReferenceByName("System.Collections");
                    builder.AddAssemblyReference(emailTemplateModel.GetType().Assembly);
                });

            return modifiedMailTemplate.Run(instance =>
            {
                instance.Model = emailTemplateModel;
            });
        }

        public static string LoadTemplate(string emailTemplate)
        {
            string baseDir = Directory.GetCurrentDirectory();
            string templateDir = Path.Combine(baseDir, "Files/EmailTemplates");
            string templatePath = Path.Combine(templateDir, $"{emailTemplate}.cshtml");

            using FileStream fileStream = new FileStream(templatePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader streamReader = new StreamReader(fileStream, Encoding.Default);

            string mailTemplate = streamReader.ReadToEnd();
            streamReader.Close();

            return mailTemplate;
        }
    }
}

