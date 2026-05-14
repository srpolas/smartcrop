using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SmartCrop.Application.Interfaces;
using SmartCrop.Domain.Entities;
using System.Security.Claims;

namespace SmartCrop.Web.Pages;

[Authorize]
public class PreviewModel : PageModel
{
    private readonly IStudentPhotoRepository _repo;

    public PreviewModel(IStudentPhotoRepository repo)
    {
        _repo = repo;
    }

    public StudentPhoto? Photo { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Photo = await _repo.GetByIdAsync(id);
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Photo == null || Photo.OutputFileName == null || userIdClaim == null || Photo.UserId.ToString() != userIdClaim)
        {
            return RedirectToPage("/Upload");
        }
        return Page();
    }
}
