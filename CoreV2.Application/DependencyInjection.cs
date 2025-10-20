using AutoMapper;
using CoreV2.Application.Behaviors;
using CoreV2.Application.Models.Common;
using CoreV2.Application.Helpers;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CoreV2.Application;

public static class DependencyInjection
{
    public static void AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAutoMapper(cfg =>
        {
            cfg.SourceMemberNamingConvention = new LowerUnderscoreNamingConvention();
            cfg.DestinationMemberNamingConvention = new PascalCaseNamingConvention();
        }, typeof(DependencyInjection));

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CommonFieldsBehavior<,>));
        
        // Register UrlHelper
        services.AddScoped<UrlHelper>();
        
        // Configure LLM settings
        services.Configure<LLMConfiguration>(configuration.GetSection("LLM"));
    }
}

