# .NET 8 MVC Sample App with Descope OAuth Authentication

A simple .NET 8 MVC application with Descope OAuth authentication integration. When users enter their email and password, it triggers the Descope OAuth flow.

## Features

- Email and password login that triggers Descope OAuth flow
- Cookie-based authentication
- Protected page that requires authentication
- Descope OAuth integration using Descope SDK
- No database required

## Configuration

1. **Set your Descope Project ID** in `appsettings.json`:
   ```json
   {
     "Descope": {
       "ProjectId": "YOUR_PROJECT_ID_HERE"
     }
   }
   ```

2. Get your Project ID from the [Descope Console](https://app.descope.com) under Project Settings.

## Running the Application

1. Restore packages (if needed):
   ```bash
   dotnet restore
   ```

2. Run the application:
   ```bash
   dotnet run
   ```

3. Open your browser and navigate to:
   ```
   https://localhost:5001
   ```
   or
   ```
   http://localhost:5000
   ```

## Project Structure

- `Program.cs` - Application configuration and middleware setup
- `Controllers/` - MVC controllers (HomeController, AccountController)
- `Views/` - Razor views for pages
- `wwwroot/` - Static files (CSS, JS, libraries)

## Authentication Flow

1. User enters email and password on the login page
2. Form submission triggers Descope OAuth flow with `OAuthProvider.Descope`
3. User is redirected to Descope for authentication
4. After successful authentication, Descope redirects back to `/Account/OAuthCallback`
5. The callback exchanges the authorization code for session tokens
6. User is signed in with cookie-based authentication

## Authentication Details

- Login page at `/Account/Login`
- OAuth callback handler at `/Account/OAuthCallback`
- Logout functionality
- Protected pages require `[Authorize]` attribute
- Session timeout: 30 minutes with sliding expiration
- Uses Descope SDK for OAuth authentication

## References

- [Descope .NET SDK Documentation](https://github.com/descope/descope-dotnet)
- [Descope Documentation](https://docs.descope.com)

