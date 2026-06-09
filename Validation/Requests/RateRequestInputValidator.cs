using FluentValidation;
using time_banking.Pages.Requests;

namespace time_banking.Validation;

public class RateRequestInputValidator : AbstractValidator<RateModel.InputModel>
{
    public RateRequestInputValidator()
    {
        RuleFor(x => x.Score)
            .InclusiveBetween(1, 5).WithMessage("Điểm số đánh giá phải nằm trong khoảng từ 1 đến 5 sao.");

        RuleFor(x => x.Comment)
            .MaximumLength(2000).WithMessage("Ý kiến đóng góp không được dài quá 2000 ký tự.");
    }
}
