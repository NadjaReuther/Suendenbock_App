using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Suendenbock_App.Controllers
{
    [Authorize]
    public class AngularController : Controller
    {
        [HttpGet]
        public IActionResult AdventCalendar()
        {
            // Die Angular-App läuft in Player/Weihnachtenuebersicht (mit Antiforgery-Token)
            return RedirectToAction("Weihnachtenuebersicht", "Player");
        }
    }
}
