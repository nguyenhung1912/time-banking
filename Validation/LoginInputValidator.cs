using FluentValidation;
using time_banking.Pages.Account;

namespace time_banking.Validation;

public class LoginInputValidator : AbstractValidator<LoginModel.InputModel>
{
    public LoginInputValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty();
    }
}
