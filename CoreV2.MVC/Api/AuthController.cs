using Asp.Versioning;
using CoreV2.Application.Features.Auth.Commands;
using CoreV2.Application.Features.Auth.Queries;
using CoreV2.Application.Features.Device.Commands;
using CoreV2.Application.Helpers;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Account;
using CoreV2.Domain.Models.Auth;
using CoreV2.Domain.Models.Common;
using CoreV2.MVC.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860
namespace CoreV2.MVC.Api
{
    [ControllerName("auth")]
    public class AuthController : BaseV1Controller
    {
        [HttpPost("login")]
        public async Task<ActionResult> Register([FromBody] LoginQuery query, CancellationToken cancellationToken)
        {
            query.IPAddress = DetectIpAddress();

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await Mediator.Send(query, cancellationToken),
            });
        }

        [HttpPost("google-login")]
        public async Task<ActionResult> GoogleLogin([FromBody] GoogleLoginCommand command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = await Mediator.Send(command, cancellationToken),
            });
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register([FromBody] RegisterCommand command, CancellationToken cancellationToken)
        {
            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS));
        }

        [HttpPost("register-v2")]
        public async Task<ActionResult> RegisterV2([FromBody] RegisterV2Command command, CancellationToken cancellationToken)
        {
            var user = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AccountModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = user
            });
        }

        [HttpPost("register-simple")]
        public async Task<ActionResult> RegisterSimple([FromBody] RegisterSimpleCommand command, CancellationToken cancellationToken)
        {
            var user = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AccountModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = user
            });
        }

        [HttpPost("register-v3")]
        public async Task<ActionResult> RegisterV3([FromBody] RegisterV3Command command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();
            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<RegisterV3ResponseModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result
            });
        }

        [HttpPost("forget-password")]
        public async Task<ActionResult> ForgetPassword([FromBody] ForgetPasswordDTO dto, CancellationToken cancellationToken)
        {
            if (dto.Type == AppEnums.ForgetPasswordType.Confirm)
            {
                await Mediator.Send(new SendForgetPasswordCommand
                {
                    Email = dto.Email,
                }, cancellationToken);
            }
            else
            {
                await Mediator.Send(new SendOTPForgetPasswordCommand
                {
                    Email = dto.Email,
                    IsForce = dto.IsForce,
                }, cancellationToken);
            }

            return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS));
        }

        [HttpGet("check-valid-confirm/{hashCode}")]
        public async Task<ActionResult> CheckValidOTP(string hashCode, string? returnUrl, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(hashCode))
            {
                throw new Exception("Please input HashCode to accept");
            }

            var query = new CheckValidConfirmQuery
            {
                HashCode = hashCode,
            };

            var userHashCode = await Mediator.Send(query, cancellationToken);

            if (string.IsNullOrEmpty(returnUrl))
            {
                return Ok(new Response<UserHashCodeModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = userHashCode,
                });
            }
            else
            {
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };

                var json = JsonConvert.SerializeObject(userHashCode, settings);
                var dictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

                returnUrl = returnUrl.AddQuery(dictionary);

                return RedirectPermanent(returnUrl);
            }
        }

        [HttpGet("accept-confirm/{hashCode}")]
        public async Task<ActionResult> AcceptConfirm(string hashCode, string? returnUrl, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(hashCode))
            {
                throw new Exception("Please input HashCode to accept");
            }

            var authentication = await Mediator.Send(new AcceptConfirmCommand
            {
                HashCode = hashCode,
                IPAddress = DetectIpAddress(),
            }, cancellationToken);

            if (string.IsNullOrEmpty(returnUrl))
            {
                return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
                {
                    Data = authentication,
                });
            }
            else
            {
                returnUrl = returnUrl.AddQuery(new Dictionary<string, string>
                {
                    { "token", authentication.Token },
                    { "refreshToken", authentication.RefreshToken },
                });

                return RedirectPermanent(returnUrl);
            }
        }

        [HttpGet("accept-forget/{hashCode}")]
        public async Task<ActionResult> AcceptForget(string hashCode, string? returnUrl, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(hashCode))
            {
                throw new Exception("Please input HashCode to accept");
            }

            await Mediator.Send(new CheckValidConfirmQuery
            {
                HashCode = hashCode,
            }, cancellationToken);

            if (string.IsNullOrEmpty(returnUrl))
            {
                return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS));
            }
            else
            {
                returnUrl = returnUrl.AddQuery(new Dictionary<string, string>
                {
                    { "hashCode", hashCode },
                });

                return RedirectPermanent(returnUrl);
            }
        }

        [HttpPost("check-valid-otp")]
        public async Task<ActionResult> CheckValidOTP([FromBody] CheckValidOTPQuery query, CancellationToken cancellationToken)
        {
            var acceptOTPModel = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<AcceptOTPModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = acceptOTPModel,
            });
        }

        [HttpPut("accept-valid-otp")]
        public async Task<ActionResult> AcceptValidOTP([FromBody] AcceptOTPCommand command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();
            var acceptOTP = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AcceptOTPModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = acceptOTP,
            });
        }

        [HttpPost("send-confirm-email")]
        public async Task<ActionResult> SendOTPEmail([FromBody] SendConfirmRegisterCommand command, CancellationToken cancellationToken)
        {
            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS)
            {
                Message = "Send resend confirmation email success"
            });
        }

        [HttpPost("send-otp-email")]
        public async Task<ActionResult> SendOTPEmail([FromBody] SendOTPRegisterCommand command, CancellationToken cancellationToken)
        {
            await Mediator.Send(command, cancellationToken);

            return Ok(new Response<object>(AppEnums.ResponseResult.SUCCESS)
            {
                Message = "Send resend OTP email success"
            });
        }

        [HttpPut("update-password-confirm")]
        public async Task<ActionResult> UpdatePasswordByConfirm([FromBody] UpdateConfirmForgetPasswordCommand command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();
            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [HttpPut("update-password-otp")]
        public async Task<ActionResult> UpdatePasswordByOTP([FromBody] UpdateOTPFotgetPasswordCommand command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();
            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult> RefreshToken([FromBody] RefreshTokenCommand command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();
            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [Authorize]
        [HttpPost("switch-organization")]
        public async Task<ActionResult> SwitchOrganization([FromBody] SwitchOrganizationCommand command, CancellationToken cancellationToken)
        {
            command.IPAddress = DetectIpAddress();
            var authentication = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<AuthenticationModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = authentication,
            });
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<ActionResult> Logout([FromBody] LogoutRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.DeviceId))
            {
                throw new BadHttpRequestException("DeviceId is required");
            }

            var command = new LogoutDeviceCommand
            {
                DeviceId = request.DeviceId,
                UserId = UserId
            };

            var result = await Mediator.Send(command, cancellationToken);

            return Ok(new Response<bool>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = result,
                Message = "Logout successful"
            });
        }
    }

    public class LogoutRequest
    {
        public string DeviceId { get; set; } = string.Empty;
    }
}

