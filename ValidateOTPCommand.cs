using CleanArchitecture.Application.Common;
using CleanArchitecture.Application.Common.Security.Request;
using CleanArchitecture.Domain.Persistence.Models;

namespace CleanArchitecture.Application.OTP.Command.Validate;
public record ValidateOTPCommand(string UserName, string OTP, OTPType Type) : IAuthorizeableRequest<APIResponse>
{
    public Guid UserId => throw new NotImplementedException();
}
