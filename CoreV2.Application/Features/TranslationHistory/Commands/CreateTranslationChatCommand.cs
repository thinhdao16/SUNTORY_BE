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
    public class CreateTranslationChatCommand : BaseFields, IRequest<TranslationChatModel>
    {
        public long? FromLanguageId { get; set; }

        [Required(ErrorMessage = "ToLanguageId is required")]
        public long ToLanguageId { get; set; }

        [Required(ErrorMessage = "OriginalText is required")]
        public string OriginalText { get; set; } = string.Empty;

        public class CreateTranslationChatCommandHandler : IRequestHandler<CreateTranslationChatCommand, TranslationChatModel>
        {
            private readonly ITranslationHistoryRepository _translationHistoryRepository;
            private readonly ITranslationLanguageRepository _translationLanguageRepository;
            private readonly IEmotionAwareTranslationService _emotionAwareTranslationService;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IOptions<LLMConfiguration> _llmConfig;

            public CreateTranslationChatCommandHandler(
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

            public async Task<TranslationChatModel> Handle(CreateTranslationChatCommand command, CancellationToken cancellationToken)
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

                // Chuẩn bị request cho API
                var apiRequest = new TranslationChatRequestModel
                {
                    Text = command.OriginalText.Trim(),
                    SourceLang = sourceLanguageCode,
                    TargetLang = toLanguage.Code,
                    Model = _llmConfig.Value.DefaultModel,
                    ProviderType = _llmConfig.Value.ProviderType,
                    EnableThinking = false
                };

                // Gọi API
                string translatedText = null;
                TranslationChatModel response = null;

                try
                {
                    var apiResponse = await _emotionAwareTranslationService.GetTranslationChatAsync(apiRequest, cancellationToken);
                    if (apiResponse?.Data != null)
                    {
                        translatedText = apiResponse.Data.TranslatedText;

                        response = new TranslationChatModel
                        {
                            TranslatedText = translatedText
                        };
                    }
                }
                catch (Exception)
                {
                    // Log error but continue to save record with null values
                    // Error handling is already done in the service
                }

                return _mapper.Map<TranslationChatModel>(response);
            }
        }
    }
} 