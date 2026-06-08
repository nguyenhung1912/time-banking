using FluentValidation;
using time_banking.Pages.Admin.Categories;

namespace time_banking.Validation.Admin;

public class EditCategoryInputValidator : AbstractValidator<EditModel.InputModel>
{
    public EditCategoryInputValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên danh mục không được để trống.")
            .MaximumLength(100).WithMessage("Tên danh mục không được vượt quá 100 ký tự.");
    }
}
