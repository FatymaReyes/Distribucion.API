using System.Data;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Infrastructure.Identity;
using Distribucion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Data.SqlClient;

internal static class Program
{
    private const string InitialAdministratorUserName = "admin";
    private const string AdministratorRoleName = "Administrador";
    private const int IdentityTableCount = 7;
    private const int MaximumPasswordLength = 1024;
    private const string IdentityTablesSql = """
        SELECT COUNT(*)
        FROM sys.tables AS tables
        INNER JOIN sys.schemas AS schemas ON schemas.schema_id = tables.schema_id
        WHERE schemas.name = N'dbo'
          AND tables.name IN (
              N'AspNetUsers', N'AspNetRoles', N'AspNetUserClaims', N'AspNetUserLogins',
              N'AspNetUserRoles', N'AspNetUserTokens', N'AspNetRoleClaims')
        """;

    public static async Task<int> Main()
    {
        try
        {
            return await RunAsync();
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Operación cancelada; no se confirmó la creación de la cuenta.");
            return 2;
        }
        catch (SqlException)
        {
            Console.Error.WriteLine("No fue posible acceder al SQL Server configurado. No se mostró información sensible.");
            return 1;
        }
        catch (DbUpdateException)
        {
            Console.Error.WriteLine("No se pudo completar el aprovisionamiento. No se mostró información sensible.");
            return 1;
        }
        catch (InvalidOperationException)
        {
            Console.Error.WriteLine("La configuración o el estado requerido no es válido. No se mostró información sensible.");
            return 1;
        }
        catch (UnauthorizedAccessException)
        {
            Console.Error.WriteLine("No se cuenta con acceso a un recurso requerido. No se mostró información sensible.");
            return 1;
        }
    }

    private static async Task<int> RunAsync()
    {
        var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environments.Development;
        if (!string.Equals(environmentName, Environments.Development, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Esta herramienta solo puede ejecutarse en Development.");
            return 2;
        }

        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            Console.Error.WriteLine("La herramienta requiere una consola interactiva para capturar la contraseña de forma oculta.");
            return 2;
        }

        var apiSettingsDirectory = FindApiSettingsDirectory();
        var configuration = new ConfigurationBuilder()
            .SetBasePath(apiSettingsDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DistribucionDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Falta configurar ConnectionStrings:DistribucionDb. No se creó ninguna cuenta.");
            return 1;
        }

        var services = new ServiceCollection();
        services.AddDbContext<DistribucionDbContext>(options => options.UseSqlServer(connectionString));
        services.AddIdentityCore<DistribucionUser>(options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<DistribucionDbContext>();
        services.AddSingleton<SqlServerApplicationLock>();
        services.AddScoped<IIdentityAccountProvisioningService, IdentityAccountProvisioningService>();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DistribucionDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<DistribucionUser>>();
        var accountProvisioning = scope.ServiceProvider.GetRequiredService<IIdentityAccountProvisioningService>();

        if (!await IdentityTablesExistAsync(dbContext))
        {
            Console.Error.WriteLine("Faltan tablas de Identity. Aplique el proceso de migración aprobado; esta herramienta no aplica migraciones.");
            return 1;
        }

        if (!await roleManager.RoleExistsAsync(AdministratorRoleName))
        {
            Console.Error.WriteLine("No existe el rol Administrador. Inicie la API en Development para que ejecute su inicializador de roles y vuelva a intentarlo.");
            return 1;
        }

        if (await userManager.FindByNameAsync(InitialAdministratorUserName) is not null)
        {
            Console.WriteLine("La cuenta admin ya existe. No se modificó ni se restableció.");
            return 2;
        }

        if ((await userManager.GetUsersInRoleAsync(AdministratorRoleName)).Count != 0)
        {
            Console.WriteLine("Ya existe una cuenta Administrador. Esta herramienta solo aprovisiona la primera cuenta y no realizó cambios.");
            return 2;
        }

        char[]? password = null;
        char[]? confirmation = null;
        try
        {
            password = ReadHiddenPassword("Contraseña nueva: ");
            confirmation = ReadHiddenPassword("Confirma la contraseña: ");
            if (!password.AsSpan().SequenceEqual(confirmation))
            {
                Console.Error.WriteLine("Las contraseñas no coinciden. No se creó ninguna cuenta.");
                return 2;
            }

            try
            {
                await accountProvisioning.CrearCuentaAdministradorAsync(
                    InitialAdministratorUserName,
                    new string(password),
                    CancellationToken.None);
            }
            catch (ResourceConflictException)
            {
                Console.Error.WriteLine("La cuenta ya existe o hubo un conflicto de aprovisionamiento. No se restableció ninguna contraseña.");
                return 2;
            }
            catch (InvalidOperationException)
            {
                Console.Error.WriteLine("Identity rechazó la creación. Revise la política de contraseña; no se mostró ningún dato sensible.");
                return 1;
            }

            var createdUser = await userManager.FindByNameAsync(InitialAdministratorUserName);
            var roles = createdUser is null
                ? []
                : await userManager.GetRolesAsync(createdUser);
            if (createdUser is null ||
                !createdUser.Activo ||
                createdUser.ConductorId is not null ||
                roles.Count != 1 ||
                roles[0] != AdministratorRoleName)
            {
                Console.Error.WriteLine("La cuenta se creó, pero su verificación posterior no pasó. No vuelva a ejecutar la herramienta sin revisar el estado.");
                return 1;
            }

            Console.WriteLine("Cuenta Administrador creada y verificada correctamente.");
            return 0;
        }
        finally
        {
            ClearPassword(password);
            ClearPassword(confirmation);
        }
    }

    private static async Task<bool> IdentityTablesExistAsync(DistribucionDbContext dbContext)
    {
        await dbContext.Database.OpenConnectionAsync();
        try
        {
            await using var command = dbContext.Database.GetDbConnection().CreateCommand();
            command.CommandType = CommandType.Text;
            command.CommandText = IdentityTablesSql;
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result) == IdentityTableCount;
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }

    private static string FindApiSettingsDirectory()
    {
        foreach (var startPath in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var directory = new DirectoryInfo(Path.GetFullPath(startPath));
            while (directory is not null)
            {
                if (string.Equals(directory.Name, "Distribucion.API", StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(Path.Combine(directory.FullName, "appsettings.json")))
                {
                    return directory.FullName;
                }

                var apiDirectory = Path.Combine(directory.FullName, "src", "Distribucion.API");
                if (File.Exists(Path.Combine(apiDirectory, "appsettings.json")))
                {
                    return apiDirectory;
                }

                directory = directory.Parent;
            }
        }

        throw new InvalidOperationException("No se encontró la configuración de Distribucion.API.");
    }

    private static char[] ReadHiddenPassword(string prompt)
    {
        var buffer = new char[MaximumPasswordLength];
        var length = 0;
        try
        {
            Console.Write(prompt);
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return buffer.AsSpan(0, length).ToArray();
                }

                if (key.Key == ConsoleKey.Escape)
                {
                    Console.WriteLine();
                    throw new OperationCanceledException();
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (length > 0)
                    {
                        buffer[--length] = '\0';
                    }

                    continue;
                }

                if (char.IsControl(key.KeyChar))
                {
                    continue;
                }

                if (length == buffer.Length)
                {
                    throw new InvalidOperationException("La contraseña excede el límite admitido por el login.");
                }

                buffer[length++] = key.KeyChar;
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(buffer.AsSpan()));
        }
    }

    private static void ClearPassword(char[]? password)
    {
        if (password is not null)
        {
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(password.AsSpan()));
        }
    }
}
