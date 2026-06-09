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

        RuleFor(x => x.ContactPhone)
            .NotEmpty().WithMessage("Vui lòng nhập số điện thoại liên hệ.")
            .MaximumLength(50).WithMessage("Số điện thoại không được dài quá 50 ký tự.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Vui lòng nhập địa chỉ cụ thể.")
            .MaximumLength(500).WithMessage("Địa chỉ không được dài quá 500 ký tự.");

        RuleFor(x => x.CategoryId)
            .NotNull().WithMessage("Vui lòng chọn danh mục dịch vụ phù hợp.");

        RuleFor(x => x.NewCategoryName)
            .NotEmpty().When(x => x.CategoryId == 0).WithMessage("Vui lòng nhập tên danh mục khác.")
            .MaximumLength(100).WithMessage("Tên danh mục không được dài quá 100 ký tự.");

        RuleFor(x => x.RequiredHours)
            .NotNull().WithMessage("Vui lòng nhập số giờ yêu cầu.")
            .InclusiveBetween(1, 24).WithMessage("Số giờ yêu cầu phải nằm trong khoảng từ 1 đến 24 giờ.");
    }
}
