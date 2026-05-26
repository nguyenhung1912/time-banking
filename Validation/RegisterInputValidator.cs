using FluentValidation;
using time_banking.Pages.Account;

namespace time_banking.Validation;

public class RegisterInputValidator : AbstractValidator<RegisterModel.InputModel>
{
    public RegisterInputValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Vui lòng nhập tên của bạn.")
            .MaximumLength(100).WithMessage("Tên không được vượt quá 100 ký tự.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Vui lòng nhập họ của bạn.")
            .MaximumLength(100).WithMessage("Họ không được vượt quá 100 ký tự.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập địa chỉ Email.")
            .EmailAddress().WithMessage("Địa chỉ Email không đúng định dạng.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.")
            .MinimumLength(8).WithMessage("Mật khẩu phải dài ít nhất 8 ký tự.")
            .Matches("[A-Z]").WithMessage("Mật khẩu phải chứa ít nhất một chữ cái in hoa (A-Z).")
            .Matches("[a-z]").WithMessage("Mật khẩu phải chứa ít nhất một chữ cái in thường (a-z).")
            .Matches("[0-9]").WithMessage("Mật khẩu phải chứa ít nhất một chữ số (0-9).")
            .Matches("[^a-zA-Z0-9]").WithMessage("Mật khẩu phải chứa ít nhất một ký tự đặc biệt (ví dụ: !, @, #, $, ...).");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password)
            .WithMessage("Mật khẩu xác nhận không khớp.");
    }
}
