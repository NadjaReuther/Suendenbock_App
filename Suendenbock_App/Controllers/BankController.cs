using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Suendenbock_App.Controllers
{
    /// <summary>
    /// KKB – Bank-Verwaltung auf der Website (nur Spielleitung).
    /// Inhalt kommt per JSON aus /api/bank/admin (wwwroot/js/bank-admin.js).
    /// </summary>
    [Authorize(Roles = "Gott")]
    public class BankController : Controller
    {
        // GET /Bank/Verwaltung
        public IActionResult Verwaltung()
        {
            ViewData["Title"] = "KKB · Bank-Verwaltung";
            return View();
        }

        // GET /Bank → Verwaltung
        public IActionResult Index() => RedirectToAction(nameof(Verwaltung));
    }
}
