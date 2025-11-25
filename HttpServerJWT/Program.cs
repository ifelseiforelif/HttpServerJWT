using System.Net;
using System.Text;
using System.Text.Json;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;

namespace HttpServerJWT;

record LoginDto(string Email, string Password);

internal class Program
{
    static void AddCors(HttpListenerResponse response)
    {
        response.Headers.Add("Access-Control-Allow-Origin", "*");
        response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");
    }

    static string GenerateJwt(string email, string key)
    {
        var claims = new[] { new Claim("Email", email) };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.Now.AddMinutes(1), 
            signingCredentials: new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    static ClaimsPrincipal? ValidateJwt(string token, string key)
    {
        var handler = new JwtSecurityTokenHandler();

        try
        {
            return handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,          // <- додаємо перевірку часу
                ClockSkew = TimeSpan.Zero,        // <- без запасу часу інакше дає 5 хвилин запасного часу
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
            }, out _);
        }
        catch
        {
            return null;
        }
    }

    static async Task Main(string[] args)
    {
        string prefix = "http://localhost:5000/";
        string secretKey = "MY_SUPER_SECRET_KEY_123456789_ABCDEFG";
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        Console.WriteLine("Server running at " + prefix);

        while (true)
        {
            var context = await listener.GetContextAsync();
            var request = context.Request;
            var response = context.Response;

            Console.WriteLine($"{request.HttpMethod} {request.RawUrl}");

            // ---- CORS ----
            if (request.HttpMethod == "OPTIONS")
            {
                AddCors(response);
                response.StatusCode = 200;
                response.Close();
                continue;
            }

            if (request.HttpMethod == "POST" && request.RawUrl == "/login")
            {
                AddCors(response);

                using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
                var body = await reader.ReadToEndAsync();

                var login = JsonSerializer.Deserialize<LoginDto>(body);
                Console.WriteLine(login);
                if (login?.Email == "test@test.com" && login.Password == "12345")
                {
                    var token = GenerateJwt(login.Email, secretKey);
                    var json = JsonSerializer.Serialize(new { token });
                    byte[] buffer = Encoding.UTF8.GetBytes(json);

                    response.ContentType = "application/json";
                    response.OutputStream.Write(buffer, 0, buffer.Length);
                }
                else
                {
                    response.StatusCode = 401;
                }

                response.Close();
            }
            else if (request.HttpMethod == "GET" && request.RawUrl == "/profile")
            {
               AddCors(response);

                string authHeader = request.Headers["Authorization"];

                if (authHeader == null || !authHeader.StartsWith("Bearer "))
                {
                    response.StatusCode = 401;
                    response.Close();
                    continue;
                }

                string token = authHeader.Substring("Bearer ".Length);
                var principal = ValidateJwt(token, secretKey);

                if (principal == null)
                {
                    response.StatusCode = 401;
                    response.Close();
                    continue;
                }

                string email = principal.FindFirst("Email")?.Value ?? "unknown";

                byte[] buffer = Encoding.UTF8.GetBytes($"Hello {email}!");
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.Close();
            }
            else
            {
                AddCors(response);
                response.StatusCode = 404;
                response.Close();
            }
        }
    }
}
