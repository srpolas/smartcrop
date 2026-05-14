using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SmartCrop.Web.Pages;

[Authorize]
public class ResizerModel : PageModel
{
    public void OnGet()
    {
    }
}
