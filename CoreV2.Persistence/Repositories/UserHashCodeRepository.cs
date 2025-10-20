using AutoMapper;
using CoreV2.Application.Repositories;
using CoreV2.Domain.Entities;
using CoreV2.Persistence.Contexts;
using CoreV2.Persistence.Repositories.Base;

namespace CoreV2.Persistence.Repositories
{
    public class UserHashCodeRepository : EFRepository<UserHashCode>, IUserHashCodeRepository
    {
        public UserHashCodeRepository(CustomDBContext context, IMapper mapper) : base(context, mapper)
        {

        }
    }
}

