using FluentValidation;
using time_banking.Pages.Account;

namespace time_banking.Validation.Account;

public class EditProfileInputValidator : AbstractValidator<ProfileModel.EditProfileInput>
{
    public EditProfileInputValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Vui lòng nhập tên của bạn.")
            .MaximumLength(100).WithMessage("Tên không được vượt quá 100 ký tự.");

        RuleFor(x => x.LastName)
            .MaximumLength(100).WithMessage("Họ không được vượt quá 100 ký tự.")
            .When(x => !string.IsNullOrEmpty(x.LastName));

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^[0-9+() -]*$").WithMessage("Số điện thoại không hợp lệ.")
            .MaximumLength(20).WithMessage("Số điện thoại không được vượt quá 20 ký tự.")
            .When(x => !string.IsNullOrEmpty(x.PhoneNumber));

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Địa chỉ không được vượt quá 500 ký tự.")
            .When(x => !string.IsNullOrEmpty(x.Address));
    }
}
