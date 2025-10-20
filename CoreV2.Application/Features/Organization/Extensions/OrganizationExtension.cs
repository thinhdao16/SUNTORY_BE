using CoreV2.Application.Helpers;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Organization.Extensions
{
    public class OrganizationExtension
    {
        public static async Task<string?> SaveLogo(string pathRoot, string prefix, IFormFile? file, CancellationToken cancellationToken)
        {
            if (file != null && file.Length > 0)
            {
                var exists = Directory.Exists(pathRoot);
                if (!exists)
                {
                    Directory.CreateDirectory(pathRoot);
                }

                var extension = Path.GetExtension(file.FileName);
                var fileNameLogo = $"{prefix}_{UtilsHelper.GenerateID()}_{UtilsHelper.DateStamp()}{extension}";

                var path = Path.Combine(pathRoot, fileNameLogo);
                using var fileStream = new FileStream(path, FileMode.Create);
                await file.CopyToAsync(fileStream, cancellationToken);

                return fileNameLogo;
            }

            return null;
        }
    }
}

