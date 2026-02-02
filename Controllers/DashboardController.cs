using App.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.IO;

public class DashboardController : Controller
{
    [Authorize]
    public IActionResult Index()
    {

        int.TryParse(
            User.Claims.FirstOrDefault(c => c.Type == "RoleID")?.Value,
            out int roleId
            );

        {
            ViewBag.Username = User.Identity?.Name;
            ViewBag.Region = User.Claims.FirstOrDefault(c => c.Type == "Region")?.Value;
            ViewBag.Result = TempData["Result"];

            return View();
        }

    }
}