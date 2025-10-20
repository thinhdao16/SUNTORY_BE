using AutoMapper;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CoreV2.Application.Features.Member.Commands
{
    public class DeleteMultipleMemberCommand : BaseFields, IRequest<List<ulong>>
    {
        [Required(ErrorMessage = "Please select members")]
        public List<ulong>? Ids { get; set; }

        public class DeleteMultipleMemberCommandHandler : IRequestHandler<DeleteMultipleMemberCommand, List<ulong>>
        {
            private readonly IMemberRepository _memberRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public DeleteMultipleMemberCommandHandler(IMemberRepository memberRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _memberRepository = memberRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<List<ulong>> Handle(DeleteMultipleMemberCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<MemberCommandFilter>(command);
                var predicate = MemberPredicate.BaseCommandFilter(filter);

                var members = _memberRepository.Get(filter: predicate);

                if (members == null)
                {
                    throw new BadHttpRequestException("These members are not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                await members.ForEachAsync(item =>
                {
                    item.Status = Convert.ToInt32(AppEnums.UserStatus.Removed);
                    item.DeleteDate = dateNow;
                    item.DeleteUser = command.UserId;
                }, cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return await members.Select(a => a.Id).ToListAsync(cancellationToken);
            }
        }
    }
}
