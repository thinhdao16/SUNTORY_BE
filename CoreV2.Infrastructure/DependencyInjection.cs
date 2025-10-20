using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Infrastructure.Activators;
using CoreV2.Infrastructure.Extensions;
using CoreV2.Infrastructure.Services;
using CoreV2.Domain.Models.Firebase;
using CoreV2.Domain.Models.S3;
using CoreV2.Infrastructure.ScheduledJobs;
using Hangfire;
using Hangfire.MySql;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Transactions;
using Amazon.Runtime;
using Amazon.S3;
using CoreV2.Infrastructure.Services.External;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace CoreV2.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHangfire(options => options
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseStorage(new MySqlStorage(
                    configuration.GetConnectionString("BackgroundConnection"),
                    new MySqlStorageOptions
                    {
                        TransactionIsolationLevel = IsolationLevel.ReadCommitted,
                        QueuePollInterval = TimeSpan.FromSeconds(15),
                        JobExpirationCheckInterval = TimeSpan.FromHours(1),
                        CountersAggregateInterval = TimeSpan.FromMinutes(5),
                        PrepareSchemaIfNecessary = true,
                        DashboardJobListLimit = 50000,
                        TransactionTimeout = TimeSpan.FromMinutes(1),
                        TablesPrefix = "Hangfire"
                    })
                )
                .UseMediatR());

        var config = configuration.GetSection("Config").Get<Config>();

        if (config != null)
        {
            if (config.EnableQueue == true)
            {
                services.AddHangfireServer(options =>
                {
                    options.WorkerCount = 5;
                    options.Queues = new string[] { HangfireConstants.FunctionQueue };
                });

                services.AddHangfireServer(options =>
                {
                    options.WorkerCount = 5;
                    options.Queues = new string[] { HangfireConstants.SyncQueue };
                });

                services.AddHangfireServer(options =>
                {
                    options.WorkerCount = 2;
                    options.Queues = new string[] { HangfireConstants.EmailQueue };
                });
            }

            if (config.EnableLLMQueue == true)
            {
                services.AddHangfireServer(options =>
                {
                    options.WorkerCount = 1;
                    options.Queues = new string[] { HangfireConstants.LLMQueue };
                });
            }

            services.AddHangfireServer(options =>
            {
                options.WorkerCount = 5;
                options.Queues = new string[] { HangfireConstants.ChatMessageJobQueue };
            });
        }

        services.AddScoped<IHangfireService, HangfireService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<IDapperService, DapperService>();
        services.AddScoped<IUserContextService, UserContextService>();
        services.AddScoped<IHttpService, HttpService>();
        services.AddScoped<IHealthAnalysisSupportService, HealthAnalysisSupportService>();
        services.AddHttpClient<HealthAnalysisSupportService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        services.AddScoped<IDrugConsultationService, DrugConsultationService>();
        services.AddHttpClient<DrugConsultationService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        services.AddScoped<IDocumentTranslationService, DocumentTranslationService>();
        services.AddHttpClient<DocumentTranslationService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        services.AddScoped<IFoodConsultationService, FoodConsultationService>();
        services.AddHttpClient<FoodConsultationService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        services.AddScoped<ISessionService, SessionService>();
        services.AddHttpClient<SessionService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        services.AddScoped<IChatAgentService, ChatAgentService>();
        services.AddHttpClient<ChatAgentService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        services.AddScoped<IEmotionAwareTranslationService, EmotionAwareTranslationService>();
        services.AddHttpClient<EmotionAwareTranslationService>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });
        
        // HttpClient for ChatAgentCommandHandler
        services.AddHttpClient<CoreV2.Application.Features.ChatBot.Commands.ChatAgentCommand.ChatAgentCommandHandler>(client =>
        {
            var timeoutSeconds = configuration.GetValue<int>("LLM:TimeoutSeconds", 600);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });

        // Redis Configuration
        var redisConfig = configuration.GetSection("Redis").Get<RedisConfig>();
        if (redisConfig != null && redisConfig.EnableCaching)
        {
            services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                return ConnectionMultiplexer.Connect(redisConfig.ConnectionString);
            });
            
            services.Configure<RedisConfig>(configuration.GetSection("Redis"));
        }

         // Firebase Configuration
        services.AddSingleton<FirebaseMessaging>(provider =>
        {
            var logger = provider.GetService<ILogger<FirebaseMessaging>>();

            // Config GOOGLE_APPLICATION_CREDENTIALS environment variable for Firebase
            if (FirebaseApp.DefaultInstance == null)
            {
                GoogleCredential credential;
                
                // nếu là môi trường dev
                if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
                {
                    credential = GoogleCredential.FromFile("../secrets/firebase-adminsdk-dev.json"); // Development
                }
                else
                {
                    credential = GoogleCredential.GetApplicationDefault(); // Production: GOOGLE_APPLICATION_CREDENTIALS
                }

                FirebaseApp.Create(new AppOptions
                {
                    Credential = credential
                });

                logger?.LogInformation("Firebase app initialized successfully");
            }
            
            return FirebaseMessaging.GetMessaging(FirebaseApp.DefaultInstance);
        });
        
        // S3 Configuration
        // Register S3ConfigModel
        services.Configure<S3ConfigModel>(configuration.GetSection("BackBlazeS3"));
        services.AddSingleton<IAmazonS3>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>().GetSection("BackBlazeS3").Get<S3ConfigModel>();
            if (config == null)
            {
                throw new InvalidOperationException("S3 configuration is not found");
            }

            var credentials = new BasicAWSCredentials(config.AccessKey, config.SecretKey);
            
            var s3Config = new AmazonS3Config
            {
                ServiceURL = config.ServiceUrl,
                ForcePathStyle = true
            };
            return new AmazonS3Client(credentials, s3Config);
        });
        //ComfyUI 
        string comfyUiUrl = configuration.GetValue<string>("ExternalServices:ComfyUI:BaseUrl") ?? "http://127.0.0.1:8188";
        services.AddSingleton<ComfyUIApi>(sp => new ComfyUIApi(
            comfyUiUrl,
            sp.GetRequiredService<ILogger<ComfyUIApi>>()
        ));

        services.AddScoped<IRedisChatService, RedisChatService>();
        services.AddScoped<IChatSyncService, ChatSyncService>();
        services.AddScoped<IRedisRoomChatService, RedisRoomChatService>();
        services.AddScoped<IUserActiveRoomService, UserActiveRoomService>();
        services.AddScoped<IActiveRoomSignalRService, ActiveRoomSignalRService>();
        services.AddScoped<ILatestMessageService, LatestMessageService>();
        services.AddScoped<IChatMessageQueueService, ChatMessageQueueService>();
        services.AddScoped<IChatMessageBatchProcessor, ChatMessageBatchProcessor>();
        services.AddScoped<IUnreadCountSyncService, UnreadCountSyncService>();
        services.AddScoped<ILastReadMessageSyncService, LastReadMessageSyncService>();
        services.AddScoped<INotificationQueueService, NotificationQueueService>();
        services.AddScoped<INotificationCountService, NotificationCountService>();
        
        // Background Services
        services.AddScoped<ITypingService, TypingService>();
        services.AddScoped<IFirebaseService, FirebaseService>();
        services.AddScoped<IChatFirebaseNotificationService, ChatFirebaseNotificationService>();
        services.AddScoped<IS3Service, S3Service>();
        services.AddScoped<IComfyService, ComfyService>();
        services.AddScoped<IUnreadCountNotificationService, UnreadCountNotificationService>();

        // Đăng ký job chat message như BackgroundService
        services.AddHostedService<ChatMessageJob>();
        services.AddHostedService<UnreadCountSyncJob>();
        services.AddHostedService<LastReadMessageSyncJob>();
        services.AddHostedService<NotificationFirebaseJob>();
    }

    public static void ConfigureInfrastructure(this WebApplication app, IServiceProvider serviceProvider)
    {
        GlobalConfiguration.Configuration.UseActivator(new ContainerJobActivator(serviceProvider));

        app.UseHangfireDashboard("/backgroundjobs");
        app.MapHangfireDashboard();
    }
}

