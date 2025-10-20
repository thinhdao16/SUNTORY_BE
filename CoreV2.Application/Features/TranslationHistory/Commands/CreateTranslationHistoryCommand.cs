using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Models.Common;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Application.Services;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Translation;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.TranslationHistory.Commands
{
    public class CreateTranslationHistoryCommand : BaseFields, IRequest<TranslationHistoryListModel>
    {
        public long? FromLanguageId { get; set; }

        [Required(ErrorMessage = "ToLanguageId is required")]
        public long ToLanguageId { get; set; }

        [Required(ErrorMessage = "OriginalText is required")]
        public string OriginalText { get; set; } = string.Empty;

        public string? Context { get; set; }

        public string? EmotionType { get; set; }

        public class CreateTranslationHistoryCommandHandler : IRequestHandler<CreateTranslationHistoryCommand, TranslationHistoryListModel>
        {
            private readonly ITranslationHistoryRepository _translationHistoryRepository;
            private readonly ITranslationLanguageRepository _translationLanguageRepository;
            private readonly IEmotionAwareTranslationService _emotionAwareTranslationService;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IOptions<LLMConfiguration> _llmConfig;

            public CreateTranslationHistoryCommandHandler(
                ITranslationHistoryRepository translationHistoryRepository,
                ITranslationLanguageRepository translationLanguageRepository,
                IEmotionAwareTranslationService emotionAwareTranslationService,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IOptions<LLMConfiguration> llmConfig)
            {
                _translationHistoryRepository = translationHistoryRepository;
                _translationLanguageRepository = translationLanguageRepository;
                _emotionAwareTranslationService = emotionAwareTranslationService;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _llmConfig = llmConfig;
            }

            public async Task<TranslationHistoryListModel> Handle(CreateTranslationHistoryCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                // Lấy language codes
                string sourceLanguageCode = "auto";
                if (command.FromLanguageId.HasValue)
                {
                    var fromLanguage = await _translationLanguageRepository.GetOne(x => x.Id == (ulong)command.FromLanguageId.Value);
                    if (fromLanguage != null)
                    {
                        sourceLanguageCode = fromLanguage.Code;
                    }
                }

                var toLanguage = await _translationLanguageRepository.GetOne(x => x.Id == (ulong)command.ToLanguageId);
                if (toLanguage == null)
                {
                    throw new ArgumentException("Target language not found");
                }

                // Parse emotions
                var emotions = new List<string>();
                if (!string.IsNullOrWhiteSpace(command.EmotionType))
                {
                    emotions = command.EmotionType.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                                 .Select(e => e.Trim())
                                                 .Where(e => !string.IsNullOrWhiteSpace(e))
                                                 .ToList();
                }

                // Chuẩn bị request cho API
                var apiRequest = new EmotionAwareTranslationRequestModel
                {
                    Text = command.OriginalText.Trim(),
                    SourceLang = sourceLanguageCode,
                    TargetLang = toLanguage.Code,
                    Emotions = emotions,
                    Context = command.Context?.Trim(),
                    Model = _llmConfig.Value.DefaultModel,
                    ProviderType = _llmConfig.Value.ProviderType,
                };

                // Gọi API
                string translatedText = null;
                string reverseTranslation = null;
                string aiReviewInsights = null;

                try
                {
                    var apiResponse = await _emotionAwareTranslationService.GetEmotionAwareTranslationAsync(apiRequest, cancellationToken);
                    if (apiResponse?.Data != null)
                    {
                        translatedText = apiResponse.Data.Translation;
                        reverseTranslation = apiResponse.Data.ReverseTranslation;
                        aiReviewInsights = apiResponse.Data.AiReasoning;
                    }
                }
                catch (Exception)
                {
                    // Log error but continue to save record with null values
                    // Error handling is already done in the service
                }

                var translationHistory = new Domain.Entities.TranslationHistory
                {
                    Code = Guid.NewGuid().ToString(),
                    UserId = command.UserId,
                    FromLanguageId = command.FromLanguageId,
                    ToLanguageId = command.ToLanguageId,
                    OriginalText = command.OriginalText.Trim(),
                    Context = command.Context?.Trim(),
                    EmotionType = command.EmotionType?.Trim(),
                    TranslatedText = translatedText,
                    ReverseTranslation = reverseTranslation, 
                    AiReviewInsights = aiReviewInsights, 
                    Status = Convert.ToInt32(AppEnums.NormalStatus.Active),
                    CreateDate = dateNow,
                    CreateUser = command.UserId
                };

                _translationHistoryRepository.Add(translationHistory);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<TranslationHistoryListModel>(translationHistory);
            }
        }
    }
} 