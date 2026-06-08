using FluentValidation;
using time_banking.Pages.Admin.Users;

namespace time_banking.Validation.Admin;

public class BalanceAdjustmentInputValidator : AbstractValidator<IndexModel.BalanceAdjustmentInput>
{
    public BalanceAdjustmentInputValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId không được để trống.");

        RuleFor(x => x.HoursDelta)
            .InclusiveBetween(-1000, 1000).WithMessage("Số giờ điều chỉnh phải nằm trong khoảng -1000 đến 1000.")
            .NotEqual(0).WithMessage("Số giờ điều chỉnh không được bằng không.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Lý do điều chỉnh không được để trống.")
            .MaximumLength(250).WithMessage("Lý do không được vượt quá 250 ký tự.");
    }
}
