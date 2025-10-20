using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Media.Commands
{
    public class UpdateAccountInfomation_V2_Command : BaseFields, IRequest<AuthenticationModel>
    {
        public IFormFile? FileAvatar { get; set; }

        [Required]
        public required string FirstName { get; set; }

        [Required]
        public required string LastName { get; set; }

        [Required]
        public required DateTime BirthDay { get; set; }

        [Required]
        public required string Phone { get; set; }

        [Required]
        public required int Gender { get; set; }

        public class UpdateAccountInfomation_V2_Handler : IRequestHandler<UpdateAccountInfomation_V2_Command, AuthenticationModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IWebHostEnvironment _env;
            private readonly IMapper _mapper;
            private readonly string _webRoot;
            private readonly string _pathAvatar;
            private readonly string _prefix;

            public UpdateAccountInfomation_V2_Handler(
                IUnitOfWork unitOfWork,
                IWebHostEnvironment env,
                IMapper mapper,
                IUserRepository userRepository)
            {
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _env = env;
                _mapper = mapper;
                _webRoot = _env.WebRootPath;
                _prefix = "Avatar";
                _pathAvatar = Path.Combine(_webRoot, "ht", "data", "image", "avatar");
            }

            public async Task<AuthenticationModel> Handle(UpdateAccountInfomation_V2_Command command, CancellationToken cancellationToken)
            {
                var predicate = PredicateBuilder.True<User>();
                predicate = predicate.And(a => a.Id == command.UserId && a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active));

                var user = await _userRepository.GetOne(filter: predicate);

                var dateNow = UtilsHelper.DateNow();

                #region Upload file
                var file = command.FileAvatar;

                if (file != null && file.Length > 0)
                {
                    var medium = new List<Medium>();

                    var exists = Directory.Exists(_pathAvatar);
                    if (!exists)
                    {
                        Directory.CreateDirectory(_pathAvatar);
                    }

                    var extension = Path.GetExtension(file.FileName);
                    var fileNameAvatar = $"{_prefix}_{UtilsHelper.GenerateID()}_{UtilsHelper.DateStamp()}{extension}";

                    var path = Path.Combine(_pathAvatar, fileNameAvatar);
                    using var fileStream = new FileStream(path, FileMode.Create);
                    await file.CopyToAsync(fileStream, cancellationToken);

                    user.Avatar = fileNameAvatar;
                }
                #endregion Upload file

                if (user == null)
                {
                    throw new BadHttpRequestException("This user is not valid");
                }

                user.Firstname = command.FirstName.Trim();
                user.Lastname = command.LastName.Trim();
                user.BirthDay = command.BirthDay;
                user.Phone = command.Phone.Trim();
                user.Gender = command.Gender;

                user.UpdateDate = dateNow;
                user.UpdateUser = command.UserId;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<AuthenticationModel>(user);
            }
        }
    }
}

