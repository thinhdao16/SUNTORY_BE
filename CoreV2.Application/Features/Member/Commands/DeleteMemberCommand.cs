using AutoMapper;
using CoreV2.Application.Features.Member.Predicates;
using CoreV2.Application.Helpers;
using CoreV2.Application.Repositories;
using CoreV2.Application.Repositories.Base;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Filters.Member;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Validations.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CoreV2.Application.Features.Member.Commands
{
    public class DeleteMemberCommand : BaseFields, IRequest<ulong>
    {
        [RequireIdValidation(ErrorMessage = "Please select a member")]
        public required ulong Id { get; set; }

        public class DeleteMemberCommandHandler : IRequestHandler<DeleteMemberCommand, ulong>
        {
            private readonly IMemberRepository _memberRepository;
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public DeleteMemberCommandHandler(IMemberRepository memberRepository,
                IUnitOfWork unitOfWork,
                IMapper mapper)
            {
                _memberRepository = memberRepository;
                _unitOfWork = unitOfWork;
                _mapper = mapper;
            }

            public async Task<ulong> Handle(DeleteMemberCommand command, CancellationToken cancellationToken)
            {
                var filter = _mapper.Map<MemberCommandFilter>(command);
                var predicate = MemberPredicate.BaseCommandFilter(filter);

                var member = await _memberRepository.GetOne(filter: predicate, cancellationToken: cancellationToken);

                if (member == null)
                {
                    throw new BadHttpRequestException("This member is not valid");
                }

                var dateNow = UtilsHelper.DateNow();

                member.Status = Convert.ToInt32(AppEnums.UserStatus.Removed);
                member.DeleteDate = dateNow;
                member.DeleteUser = command.UserId;

                _memberRepository.Update(member);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return member.Id;
            }
        }
    }
}
