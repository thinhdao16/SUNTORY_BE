namespace CoreV2.Application.Services
{
    public interface IUserContextService
    {
        ulong UserId { get; }
        int UserType { get; }
        ulong OrganizationId { get; }
        int OrganizationUserRole { get; }
    }
}

