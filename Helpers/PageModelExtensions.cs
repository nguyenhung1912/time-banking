using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace time_banking.Helpers;

public static class PageModelExtensions
{
    public static void Success(this PageModel pageModel, string message)
    {
        pageModel.TempData["Toast.Message"] = message;
        pageModel.TempData["Toast.Type"] = "success";
    }

    public static void Error(this PageModel pageModel, string message)
    {
        pageModel.TempData["Toast.Message"] = message;
        pageModel.TempData["Toast.Type"] = "danger";
    }

    public static void Warning(this PageModel pageModel, string message)
    {
        pageModel.TempData["Toast.Message"] = message;
        pageModel.TempData["Toast.Type"] = "warning";
    }
}
