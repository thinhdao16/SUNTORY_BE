using AutoMapper;
using CoreV2.Application.Features.Media.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Media;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Media;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Media.Commands
{
    public class DeleteMediaCommand : BaseFields, IRequest<List<MediaRemoveListModel>>
    {
        [Required]
        public required List<ulong> MediaIds { get; set; }

        public class DeleteMediaCommandHandler : IRequestHandler<DeleteMediaCommand, List<MediaRemoveListModel>>
        {
            private readonly IMediaRepository _mediaRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;
            private readonly IWebHostEnvironment _env;

            public DeleteMediaCommandHandler(IMediaRepository mediaRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper,
                IWebHostEnvironment env)
            {
                _mediaRepository = mediaRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
                _env = env;
            }

            public async Task<List<MediaRemoveListModel>> Handle(DeleteMediaCommand command, CancellationToken cancellationToken)
            {
                if (command.MediaIds == null || command.MediaIds.Count == 0)
                {
                    throw new Exception("Please input data to remove");
                }

                var dateNow = UtilsHelper.DateNow();
                var result = new List<MediaRemoveListModel>();

                var filter = _mapper.Map<MediaCommandFilter>(command);
                var predicate = MediaPredicate.BaseCommandFilter(filter);
                predicate = predicate.And(a => command.MediaIds.Contains(a.Id));

                var fileInStore = _mediaRepository.Get(filter: predicate);

                foreach (var item in command.MediaIds)
                {
                    var temp = fileInStore.Where(a => a.Id == item).FirstOrDefault();

                    if (temp != null)
                    {
                        var path = MediaHelper.BuildPath(_env.WebRootPath, temp.OrganizationId ?? 0, "", temp.Name);

                        if (File.Exists(path))
                        {
                            File.Delete(path);

                            temp.Status = Convert.ToInt32(AppEnums.NormalStatus.Remove);
                            temp.DeleteDate = dateNow;
                            temp.DeleteUser = command.UserId;
                        }

                        _mediaRepository.Update(temp);

                        result.Add(new MediaRemoveListModel
                        {
                            Id = item,
                            IsSuccess = true,
                        });
                    }
                    else
                    {
                        result.Add(new MediaRemoveListModel
                        {
                            Id = item,
                            IsSuccess = false,
                            Message = "Cannot remove this file",
                        });
                    }
                }

                if (result.Count > 0)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }

                return result;
            }
        }
    }
}

