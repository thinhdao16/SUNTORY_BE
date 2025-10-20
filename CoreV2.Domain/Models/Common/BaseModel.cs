using System;
namespace CoreV2.Domain.Models.Common
{
    public abstract class BaseModel
	{
		public ulong Id { get; set; }
		public virtual string? Code { get; set; }
		public ulong? OrganizationId { get; set; }
		public int Status { get; set; }
		public int OrderView { get; set; }

		public DateTime? CreateDate { get; set; }
		public ulong CreateUser { get; set; }
        public string? CreateUserFirstName { get; set; }
        public string? CreateUserLastName { get; set; }
        public string CreateUserName
        {
            get
            {
                return $"{this.CreateUserFirstName ?? ""} {this.CreateUserLastName ?? ""}".Trim();
            }
        }

        public DateTime? UpdateDate { get; set; }
		public ulong UpdateUser { get; set; }
        public string? UpdateUserFirstName { get; set; }
        public string? UpdateUserLastName { get; set; }
        public string UpdateUserName
        {
            get
            {
                return $"{this.UpdateUserFirstName ?? ""} {this.UpdateUserLastName ?? ""}".Trim();
            }
        }

        public DateTime? DeleteDate { get; set; }
		public ulong DeleteUser { get; set; }
        public string? DeleteUserFirstName { get; set; }
        public string? DeleteUserLastName { get; set; }
        public string DeleteUserName
        {
            get
            {
                return $"{this.DeleteUserFirstName ?? ""} {this.DeleteUserLastName ?? ""}".Trim();
            }
        }
    }
}

