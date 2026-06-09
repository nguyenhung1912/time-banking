using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace time_banking.Pages;

public class StatusModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Code { get; set; }

    public string Title { get; private set; } = "Đã xảy ra lỗi";
    public string Message { get; private set; } = "Vui lòng thử lại sau ít phút.";

    public void OnGet()
    {
        (Title, Message) = Code switch
        {
            403 => ("403 - Truy cập bị từ chối", "Bạn không có quyền truy cập trang này."),
            404 => ("404 - Không tìm thấy trang", "Trang bạn yêu cầu không tồn tại hoặc đã bị di chuyển."),
            500 => ("500 - Lỗi máy chủ", "Đã xảy ra lỗi trong quá trình xử lý yêu cầu của bạn."),
            _ => ($"{Code} - Lỗi yêu cầu", "Không thể hoàn tất yêu cầu.")
        };
    }
}