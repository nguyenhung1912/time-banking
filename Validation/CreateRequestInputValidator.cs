using FluentValidation;
using time_banking.Pages.Requests;

namespace time_banking.Validation;

public class CreateRequestInputValidator : AbstractValidator<CreateModel.InputModel>
{
    public CreateRequestInputValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Vui lòng nhập tiêu đề yêu cầu.")
            .MaximumLength(200).WithMessage("Tiêu đề không được dài quá 200 ký tự.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Vui lòng nhập mô tả chi tiết công việc.")
            .MaximumLength(2000).WithMessage("Mô tả không được dài quá 2000 ký tự.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("Vui lòng chọn danh mục dịch vụ phù hợp.");

        RuleFor(x => x.RequiredHours)
            .InclusiveBetween(1, 24).WithMessage("Số giờ yêu cầu phải nằm trong khoảng từ 1 đến 24 giờ.");
    }
}
