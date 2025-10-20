using AutoMapper;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Account.Commands
{
    public class UpdateInfoAccountCommand : BaseFields, IRequest<AuthenticationModel>
    {
        [Required]
        public required string Firstname { get; set; }

        [Required]
        public required string Lastname { get; set; }

        public AppEnums.Gender Gender { get; set; }
        public string? Phone { get; set; }
        public DateTime? BirthDay { get; set; }

        public class UpdateInfoAccountCommandHandler : IRequestHandler<UpdateInfoAccountCommand, AuthenticationModel>
        {
            private readonly IUserRepository _userRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public UpdateInfoAccountCommandHandler(IUserRepository userRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _userRepository = userRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<AuthenticationModel> Handle(UpdateInfoAccountCommand command, CancellationToken cancellationToken)
            {
                var dateNow = UtilsHelper.DateNow();

                var predicate = PredicateBuilder.True<User>();
                predicate = predicate.And(a => a.Id == command.UserId && a.Status == Convert.ToInt32(AppEnums.NormalStatus.Active));

                var user = await _userRepository.GetOne(filter: predicate);

                if (user == null)
                {
                    throw new Exception("This user is not valid");
                }

                user.Firstname = command.Firstname.Trim();
                user.Lastname = command.Lastname.Trim();
                user.Phone = command.Phone?.Trim();
                user.BirthDay = command.BirthDay;
                user.Gender = Convert.ToInt32(command.Gender);
                user.UpdateDate = dateNow;
                user.UpdateUser = command.UserId;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return _mapper.Map<AuthenticationModel>(user);
            }
        }
    }
}

