using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace time_banking.Helpers;

public static class ValidationExtensions
{
    public static void AddToModelState(this ValidationResult result, ModelStateDictionary modelState, string prefix = "")
    {
        if (!result.IsValid)
        {
            foreach (var error in result.Errors)
            {
                modelState.AddModelError($"{prefix}{error.PropertyName}", error.ErrorMessage);
            }
        }
    }
}
