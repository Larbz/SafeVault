using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SafeVault.Security;
using SafeVault.Services;
using SafeVault.Models;
using SafeVault.Filters;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<IVaultService, VaultService>();

var key = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "super_secret_key_1234567890123456");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

var users = new List<User>
{
    new User { Id = 1, Username = "admin", PasswordHash = "admin123", Role = "Admin" },
    new User { Id = 2, Username = "user", PasswordHash = "user123", Role = "User" }
};

app.MapPost("/auth/login", (LoginRequest request, ITokenService tokenService) =>
{
    var user = users.FirstOrDefault(u => u.Username == request.Username && u.PasswordHash == request.Password);
    if (user == null) return Results.Unauthorized();
    return Results.Ok(new { Token = tokenService.GenerateToken(user) });
}).AddEndpointFilter<SecurityValidationFilter<LoginRequest>>();

var vault = app.MapGroup("/vault").RequireAuthorization();

vault.MapGet("/", (ClaimsPrincipal user, IVaultService vaultService) =>
{
    var userId = int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    var isAdmin = user.IsInRole("Admin");
    return Results.Ok(vaultService.GetItems(userId, isAdmin));
});

vault.MapPost("/", (SecretItem item, ClaimsPrincipal user, IVaultService vaultService) =>
{
    item.OwnerId = int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    return Results.Created($"/vault/{item.Id}", vaultService.AddItem(item));
}).AddEndpointFilter<SecurityValidationFilter<SecretItem>>();

vault.MapDelete("/{id}", [Authorize(Roles = "Admin")] (int id, ClaimsPrincipal user, IVaultService vaultService) =>
{
    var userId = int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    var isAdmin = user.IsInRole("Admin");
    return vaultService.DeleteItem(id, userId, isAdmin) ? Results.NoContent() : Results.NotFound();
});

app.Run();
