using System;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CoreV2.Domain.Models.Common
{
	public class BaseFields
	{
        [Required]
        [SwaggerIgnore]
        [JsonIgnore]
        public ulong UserId { get; set; }

        [Required]
        [JsonIgnore]
        [SwaggerIgnore]
        public int UserType { get; set; }

        [Required]
        [SwaggerIgnore]
        [JsonIgnore]
        public ulong OrganizationId { get; set; }

        [Required]
        [SwaggerIgnore]
        [JsonIgnore]
        public int OrganizationUserRole { get; set; }
    }
}

