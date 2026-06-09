using FluentValidation;
using time_banking.Pages.Account;

namespace time_banking.Validation;

public class LoginInputValidator : AbstractValidator<LoginModel.InputModel>
{
    public LoginInputValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập địa chỉ Email.")
            .EmailAddress().WithMessage("Địa chỉ Email không đúng định dạng.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.");
    }
}
