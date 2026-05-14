using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;

namespace SmartCrop.Web.Pages;

[Authorize]
public class BatchUploadModel : PageModel
{
    public void OnGet()
    {
    }
}
