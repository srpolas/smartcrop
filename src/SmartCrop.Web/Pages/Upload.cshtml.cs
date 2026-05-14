using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;

namespace SmartCrop.Web.Pages;

[Authorize]
public class UploadModel : PageModel
{
    public void OnGet()
    {
    }
}
