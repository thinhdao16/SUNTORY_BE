using Asp.Versioning;
using AutoMapper;
using CoreV2.Application.Features.Organization.Commands;
using CoreV2.Application.Features.Organization.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Entities;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Organization;
using CoreV2.MVC.DTOs.Organization;
using CoreV2.MVC.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("organization")]
    public class OrganizationController : BaseV1Controller
    {
        private readonly IMapper _mapper;

        public OrganizationController(IMapper mapper)
        {
            _mapper = mapper;
        }

        [HttpGet("paged")]
        public async Task<ActionResult> GetPagination([FromQuery] OrganizationPaginationDTO dto, CancellationToken cancellationToken)
        {
            var query = _mapper.Map<GetPaginationOrganizationQuery>(dto);
            var paged = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<Paged<List<OrganizationListModel>>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = paged,
            });
        }

        [HttpGet("get-info")]
        public async Task<ActionResult> GetInfo(CancellationToken cancellationToken)
        {
            var query = new GetInfoOrganizationQuery
            {
                Id = OrganizationId
            };

            var organization = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<OrganizationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = organization
            });
        }

        [HttpGet("detail/{id}")]
        public async Task<ActionResult> GetDetail(ulong id, CancellationToken cancellationToken)
        {
            var query = new GetDetailOrganizationQuery
            {
                Id = id,
            };

            var organization = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<OrganizationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = organization,
            });
        }

        [HttpGet("generate-code")]
        public async Task<ActionResult> GenerateCode(CancellationToken cancellationToken)
        {
            var query = new GenerateCodeOrganizationQuery();
            var code = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<string>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = code,
            });
        }

        [HttpPost("create")]
        public async Task<ActionResult> Create([FromForm] CreateOrganizationCommand command, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrEmpty(command.JsonOrganizationUsers))
            {
                command.OrganizationUsers = JsonConvert.DeserializeObject<List<OrganizationUser>>(command.JsonOrganizationUsers);
            }
            var organization = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<OrganizationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = organization,
            });
        }

        [HttpPut("update")]
        public async Task<IActionResult> Update([FromForm] UpdateOrganizationCommand command)
        {
            if (!string.IsNullOrEmpty(command.JsonOrganizationUsers))
            {
                command.OrganizationUsers = JsonConvert.DeserializeObject<List<OrganizationUser>>(command.JsonOrganizationUsers);
            }
            command.TypeUpdate = AppEnums.OrganizationTypeUpdate.All;
            var organization = await Mediator.Send(command);

            return Ok(new Response<OrganizationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = organization
            });
        }

        [HttpPut("update-info")]
        public async Task<IActionResult> UpdateInfo([FromForm] UpdateOrganizationCommand command)
        {
            command.TypeUpdate = AppEnums.OrganizationTypeUpdate.OnlyInfomation;
            var organization = await Mediator.Send(command);

            return Ok(new Response<OrganizationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = organization
            });
        }

        [HttpPost("remove-member")]
        public async Task<ActionResult> Active([FromBody] RemoveMemberOrganizationCommand command, CancellationToken cancellationToken)
        {
            var memberId = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = memberId,
            });
        }

        [HttpPost("remove-multiple-member")]
        public async Task<ActionResult> Disable([FromBody] RemoveMultipleMemberOrganizationCommand command, CancellationToken cancellationToken)
        {
            var memberIds = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<List<ulong>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = memberIds,
            });
        }

        [AllowAnonymous]
        [HttpPost("upload-logo")]
        public async Task<IActionResult> Update([FromForm] CreateLogoOrganizationCommand command)
        {
            var medium = await Mediator.Send(command);

            return Ok(new Response<List<MediaOrganizationModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medium,
            });
        }

        [HttpPost("active/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Active(ulong id, CancellationToken cancellationToken)
        {
            var command = new ActiveOrganizationCommand
            {
                Id = id,
            };

            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = id,
            });
        }

        [HttpPost("disable/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Disable(ulong id, CancellationToken cancellationToken)
        {
            var command = new DisableOrganizationCommand
            {
                Id = id,
            };

            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = id,
            });
        }

        [HttpDelete("remove/{id}")]
        [TypeFilter(typeof(AdminAuthorizationFilter))]
        public async Task<ActionResult> Remove(ulong id, CancellationToken cancellationToken)
        {
            var command = new DeleteOrganizationCommand
            {
                Id = id,
            };

            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<ulong>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = id,
            });
        }

        [HttpGet("pagination-selection")]
        public async Task<ActionResult> GetPaginationSelection([FromQuery] OrganizationPaginationSelectionDTO dto, CancellationToken cancellationToken)
        {
            var query = _mapper.Map<GetPaginationSelectionOrganizationQuery>(dto);
            var organization = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<OrganizationSelectionModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = organization,
            });
        }
    }
}
