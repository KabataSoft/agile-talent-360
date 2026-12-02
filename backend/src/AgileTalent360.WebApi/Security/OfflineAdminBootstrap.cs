using System.ComponentModel.DataAnnotations;
using System.Text;
using AgileTalent360.WebApi.DTOs.Auth;

namespace AgileTalent360.WebApi.Security;

public static class OfflineAdminBootstrap
{
    public static async Task<int> RunAsync(IServiceProvider services)
    {
        string Read(string name, bool secret = false)
        {
            var value = Environment.GetEnvironmentVariable($"AUTH_BOOTSTRAP_{name}");
            if (!string.IsNullOrEmpty(value)) return value;
            if (Console.IsInputRedirected)
                throw new IdentityOperationException();
            Console.Write($"{name}: ");
            if (!secret) return Console.ReadLine() ?? "";
            var text = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.Backspace && text.Length > 0) text.Length--;
                else if (!char.IsControl(key.KeyChar) && text.Length < 1024) text.Append(key.KeyChar);
            }
            Console.WriteLine();
            return text.ToString();
        }

        try
        {
            var request = new CreateUserRequest
            {
                UserName = Read("USERNAME"), Email = Read("EMAIL"), FullName = Read("FULLNAME"),
                Password = Read("PASSWORD", secret: true), Role = IdentitySecurityConfiguration.Administrator
            };
            if (!Validator.TryValidateObject(request, new ValidationContext(request), [], true))
                throw new IdentityOperationException();
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IdentityAdministration>().CreateAsync(request, bootstrap: true);
            Console.WriteLine("Administrador inicial aprovisionado. No se inició el servidor HTTP.");
            return 0;
        }
        catch (IdentityOperationException)
        {
            Console.Error.WriteLine("Aprovisionamiento rechazado: verifique entradas, requisitos de contraseña y ausencia de cuentas.");
            return 1;
        }
    }
}
