using FluentValidation;
using time_banking.Pages.Admin.Users;

namespace time_banking.Validation.Admin;

public class CreateUserInputValidator : AbstractValidator<CreateModel.InputModel>
{
    public CreateUserInputValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Vui lòng nhập tên.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Vui lòng nhập họ.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập email.")
            .EmailAddress().WithMessage("Email không hợp lệ.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.")
            .MinimumLength(8).WithMessage("Mật khẩu phải dài từ 8 đến 100 ký tự.")
            .MaximumLength(100).WithMessage("Mật khẩu phải dài từ 8 đến 100 ký tự.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Mật khẩu xác nhận không khớp.");
    }
}
