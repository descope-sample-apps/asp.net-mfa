using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Descope;

namespace dotnet_sample_app.Controllers;

public class AccountController : Controller
{
    private readonly DescopeClient _descopeClient;

    public AccountController(DescopeClient descopeClient)
    {
        _descopeClient = descopeClient;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string phone, string? returnUrl = null)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ModelState.AddModelError("", "Email and password are required.");
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // Check password - must be "password123" regardless of email
        if (password != "password123")
        {
            ModelState.AddModelError("", "Invalid password. Password must be 'password123'.");
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // If password is valid, trigger OAuth flow with Descope
        try
        {
            // Build the redirect URL for OAuth callback
            var redirectUrl = Url.Action("OAuthCallback", "Account", new { returnUrl }, Request.Scheme);
            
            // Start OAuth flow with Descope provider
            // Using "Descope" as the provider name (matching the example)
            var oauthUrl = await _descopeClient.Auth.OAuth.SignUpOrIn("Descope", redirectUrl);
            
            if (string.IsNullOrEmpty(oauthUrl))
            {
                throw new Exception("OAuth URL is empty. Check your Descope configuration.");
            }
            
            // Add login_hint parameter with the user's email (matching the example)
            var separator = oauthUrl.Contains('?') ? "&" : "?";
            oauthUrl = $"{oauthUrl}{separator}login_hint={Uri.EscapeDataString(email)}";
            
            // Redirect to the OAuth URL
            return Redirect(oauthUrl);
        }
        catch (Exception ex)
        {
            // Log the full exception for debugging
            System.Diagnostics.Debug.WriteLine($"OAuth error: {ex}");
            ModelState.AddModelError("", $"OAuth error: {ex.Message}");
            if (ex.InnerException != null)
            {
                ModelState.AddModelError("", $"Inner exception: {ex.InnerException.Message}");
            }
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }


    [HttpGet]
    public async Task<IActionResult> OAuthCallback(string code, string error, string? returnUrl = null)
    {
        try
        {
            // Check for OAuth error first (matching the example)
            if (!string.IsNullOrEmpty(error))
            {
                System.Diagnostics.Debug.WriteLine($"OAuth error: {error}");
                ModelState.AddModelError("", $"Authentication failed: {error}");
                return RedirectToAction("Login");
            }

            // Check for authorization code
            if (string.IsNullOrEmpty(code))
            {
                System.Diagnostics.Debug.WriteLine("No code provided in callback");
                ModelState.AddModelError("", "No authorization code provided");
                return RedirectToAction("Login");
            }

            // Exchange the authorization code for session tokens
            var authInfo = await _descopeClient.Auth.OAuth.Exchange(code);
            
            // Extract user information from authInfo
            string email = "";
            string name = "";
            string userId = "";
            
            // Get user info from authInfo.User
            if (authInfo?.User != null)
            {
                email = authInfo.User.Email ?? authInfo.User.LoginIds?.FirstOrDefault() ?? "user@descope.com";
                name = authInfo.User.Name ?? email;
                userId = authInfo.User.UserId ?? Guid.NewGuid().ToString();
            }
            else
            {
                // Fallback if user info is not available
                email = "user@descope.com";
                name = "Descope User";
                userId = Guid.NewGuid().ToString();
            }
            
            // Create claims from Descope user info
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.NameIdentifier, userId)
            };
            
            if (authInfo?.SessionJwt != null)
            {
                claims.Add(new Claim("SessionJwt", authInfo.SessionJwt));
            }
            
            if (authInfo?.RefreshJwt != null && !string.IsNullOrEmpty(authInfo.RefreshJwt))
            {
                claims.Add(new Claim("RefreshJwt", authInfo.RefreshJwt));
            }

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"OAuth callback error: {ex.Message}");
            return RedirectToAction("Login");
        }
    }
}

