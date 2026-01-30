using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.IO;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;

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
    ;
    }


    [HttpPost]
    public IActionResult RunPython(string action)
    {
        string pythonExe = "python"; // portable
        string scriptPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Scripts",
            "mon_script.py"
        );

        if (!System.IO.File.Exists(scriptPath))
        {
            TempData["Result"] = $"Script non trouvé : {scriptPath}";
            return RedirectToAction("Index");
        }

        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = pythonExe,
                Arguments = $"\"{scriptPath}\" {action}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                TempData["Result"] = string.IsNullOrWhiteSpace(error)
                    ? output
                    : $"Erreur Python : {error}";
            }
        }
        catch (Exception ex)
        {
            TempData["Result"] = $"Erreur lors de l'exécution : {ex.Message}";
        }

        return RedirectToAction("Index");
    }


}