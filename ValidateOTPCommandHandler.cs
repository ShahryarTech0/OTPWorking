using CleanArchitecture.Application.Common;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.PasswordSalting;
using CleanArchitecture.Domain.Persistence.Models;

using MediatR;

namespace CleanArchitecture.Application.OTP.Command.Validate;

public class ValidateOTPCommandHandler(ICacheService cacheService, IUnitOfWork unitOfWork, ICustomSettings customSettings) : IRequestHandler<ValidateOTPCommand, APIResponse>
{
    public async Task<APIResponse> Handle(ValidateOTPCommand request, CancellationToken cancellationToken)
    {
        try
        {
            APIResponse response;
            ICardRepository cardRepository = unitOfWork.Cards;
            if (CommonPatternValidation.IsValidPakistaniMobileNumber(request.UserName))
            {
                string cellNumber = request.UserName;
                cellNumber = CommonPatternValidation.FormatPakistaniMobileNumber(request.UserName);
                string cacheKey = cellNumber + request.Type.ToString();
                var oneTimePassword = await cacheService.GetAsync<string>(cacheKey);
                if (oneTimePassword is not null && oneTimePassword.Equals(request.OTP))
                {
                    oneTimePassword = new Random().Next(customSettings.MinOTP, (customSettings.MinOTP * 10) - 1).ToString();
                    cacheKey = cellNumber + OTPType.VALIDOTP.ToString();
                    await cacheService.SetAsync(cacheKey, oneTimePassword, TimeSpan.FromSeconds(customSettings.OTPExpirationMinutes * 60));
                    var card = await cardRepository.GetByMobileNumber(cellNumber, cancellationToken);
                    if (card is not null)
                    {
                        response = new APIResponse(ResponseStatus.Success, ResponseCode.OTPGENERATED, "OTP Generated successfully. " + oneTimePassword, new { UserName = request.UserName, UserFriendlyName = (string.IsNullOrEmpty(card.FirstName) ? string.Empty : card.FirstName + " ") + (string.IsNullOrEmpty(card.MiddleName) ? string.Empty : card.MiddleName + " ") + (string.IsNullOrEmpty(card.LastName) ? string.Empty : card.LastName), OTP = oneTimePassword });
                    }
                    else
                    {
                        response = new APIResponse(ResponseStatus.Success, ResponseCode.OTPGENERATED, "OTP Generated successfully. " + oneTimePassword, new { UserName = request.UserName, UserFriendlyName = string.Empty, OTP = oneTimePassword });
                    }
                }
                else
                {
                    response = new APIResponse(ResponseStatus.Failure, ResponseCode.OTPINVALID, "Invalid OTP or expired.");
                }
            }
            else
            {
                response = new APIResponse(ResponseStatus.Failure, ResponseCode.CELLFORMATINVALID, "cell number is not valid format (+92XXXXXXXXXX or 03XXXXXXXXX)");
            }

            return await Task.Run(() => response);
        }
        catch (Exception ex)
        {
            return await Task.Run(() => new APIResponse(ResponseStatus.Failure, ResponseCode.EXCEPTION, ex.Message));
        }
    }
}
