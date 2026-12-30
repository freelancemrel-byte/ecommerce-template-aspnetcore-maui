using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Api.Services;
using Shop.Core.Dtos;
using Shop.Core.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(ShopDbContext db, AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var email = req.Email.ToLowerInvariant();
        if (req.Password.Length < 8) return BadRequest("Password kam se kam 8 characters.");
        if (await db.Users.AnyAsync(u => u.Email == email)) return BadRequest("Ye email pehle se registered hai.");
        var user = new User { Name = req.Name, Email = email, Phone = req.Phone,
            PasswordHash = auth.HashPassword(req.Password) };
        db.Users.Add(user); await db.SaveChangesAsync();
        return Ok(new AuthResponse(auth.CreateToken(user), user.Name, user.Email, user.Role.ToString()));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email.ToLowerInvariant());
        if (user is null || !auth.VerifyPassword(req.Password, user.PasswordHash))
            return Unauthorized("Email ya password galat hai.");
        return Ok(new AuthResponse(auth.CreateToken(user), user.Name, user.Email, user.Role.ToString()));
    }
}
