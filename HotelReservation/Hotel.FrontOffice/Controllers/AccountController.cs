using System.Security.Claims;
using Hotel.Data.Models;
using Hotel.Data.Services;
using Hotel.FrontOffice.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.FrontOffice.Controllers;

public class AccountController : Controller
{
    private readonly AuthService _auth;
    public AccountController(AuthService auth) { _auth = auth; }

    [HttpGet] public IActionResult Register() => View(new RegisterVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var client = _auth.RegisterClient(vm.FullName, vm.Email.Trim(), vm.Phone ?? "", vm.Password);
        if (client == null)
        {
            ModelState.AddModelError("Email", "Un compte existe déjà avec cet email.");
            return View(vm);
        }
        await SignIn(client);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet] public IActionResult Login(string returnUrl = null) => View(new LoginVm { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var client = _auth.LoginClient(vm.Email.Trim(), vm.Password);
        if (client == null)
        {
            ModelState.AddModelError("", "Email ou mot de passe incorrect.");
            return View(vm);
        }
        await SignIn(client);
        return !string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)
            ? Redirect(vm.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private Task SignIn(Client c)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, c.Id.ToString()), new(ClaimTypes.Name, c.FullName), new(ClaimTypes.Email, c.Email)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}
