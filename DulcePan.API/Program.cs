using System.Security.Claims;
using System.Threading.RateLimiting;
using DulcePan.Application;
using DulcePan.Application.Interfaces;
using DulcePan.Application.Services;
using DulcePan.Infrastructure.Archivos;
using DulcePan.Infrastructure.IA;
using DulcePan.Infrastructure.Pagos;
using DulcePan.Infrastructure.Persistence;
using DulcePan.Sync;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Base de datos local SQLite (crea dulcepan_sucursal.db automáticamente)
builder.Services.AddDbContext<DulcePanDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("LocalSqlite") ?? "Data Source=dulcepan_sucursal.db"));

builder.Services.AddScoped<IDulcePanDbContext>(sp => sp.GetRequiredService<DulcePanDbContext>());
builder.Services.AddScoped<VentaService>();
builder.Services.AddScoped<SyncWorkerService>();

// ---------- Tienda web ----------
var negocio = builder.Configuration.GetSection("Negocio").Get<NegocioOptions>() ?? new NegocioOptions();
var opcionesIA = builder.Configuration.GetSection("AsistenteIA").Get<AsistenteIAOptions>() ?? new AsistenteIAOptions();
var opcionesDelivery = builder.Configuration.GetSection("Delivery").Get<DeliveryOptions>() ?? new DeliveryOptions();
builder.Services.AddSingleton(negocio);
builder.Services.AddSingleton(opcionesDelivery);
builder.Services.AddSingleton(opcionesIA);

// Pasarela de pago: hoy en modo de prueba. Para cobrar de verdad se cambia esta línea por la de AZUL/CardNet.
builder.Services.AddScoped<IPasarelaPago, PasarelaSimulada>();

builder.Services.AddScoped<ConfiguracionService>();
builder.Services.AddScoped<CatalogoTiendaService>();
builder.Services.AddScoped<CatalogoAdminService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<RepartidorService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddHostedService<DulcePan.API.LimpiezaChatService>();
builder.Services.AddScoped<AuthService>();

// Fotos subidas desde el admin: DulcePan.API/wwwroot/uploads
var carpetaUploads = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "uploads");
Directory.CreateDirectory(carpetaUploads);
builder.Services.AddSingleton<IAlmacenImagenes>(new AlmacenImagenesDisco(carpetaUploads));

// Chat: asistente con IA (Claude si hay clave, o Ollama local) y respaldo por reglas
builder.Services.AddHttpClient<AsistenteClaude>(c => c.Timeout = TimeSpan.FromSeconds(40));
builder.Services.AddHttpClient<AsistenteOllama>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<AsistenteReglas>();
builder.Services.AddScoped<IAsistenteVirtual, AsistenteSelector>();

// ---------- Seguridad: inicio de sesión con cookie protegida ----------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "DulcePan.Sesion";
        o.Cookie.HttpOnly = true;                               // JavaScript no puede leerla
        o.Cookie.SameSite = SameSiteMode.Lax;                   // no viaja desde otros sitios
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // con HTTPS, solo por HTTPS
        o.ExpireTimeSpan = TimeSpan.FromHours(12);
        o.SlidingExpiration = true;

        // Es una API: responder 401/403 en vez de redirigir a una página de login
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };

        // En cada petición: si el usuario fue desactivado o cambió su contraseña, la sesión deja de servir
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var auth = ctx.HttpContext.RequestServices.GetRequiredService<AuthService>();
            var valido = Guid.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                         && await auth.ValidarSesionAsync(id, ctx.Principal?.FindFirstValue("sello")) is not null;
            if (!valido)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

// Límite de intentos: login (contra adivinar contraseñas) y rutas públicas de la tienda (contra abuso)
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsync("{\"error\":\"Demasiadas solicitudes seguidas. Espera un minuto e intenta de nuevo.\"}", ct);
    };
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("publico", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
});

// CORS: solo el POS (5173) y la tienda (5174) pueden llamar a la API, con la cookie de sesión
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:5173", "http://localhost:5174"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Crear la base de datos y las tablas nuevas, sin borrar datos; usuario admin inicial y categorías
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DulcePanDbContext>();
    EsquemaTienda.Asegurar(db);

    var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
    var contrasenaInicial = builder.Configuration["Seguridad:ContrasenaAdminInicial"] ?? "DulcePan2026";
    if (await auth.AsegurarAdminInicialAsync(contrasenaInicial))
        app.Logger.LogWarning("Se creó el usuario 'admin'. Entra con la contraseña inicial y cámbiala en el primer inicio de sesión.");

    // Usuarios del equipo (osuriel, lmota, jfeliz, jmarte) con su contraseña temporal: se crean una sola vez en cada
    // computadora y cada quien la cambia al entrar. Ver DulcePan.Application/Seguridad/UsuariosEquipo.cs
    var equipo = await auth.CrearUsuariosEquipoAsync();
    if (equipo > 0)
        app.Logger.LogWarning("Se crearon {Cantidad} usuario(s) del equipo con contraseña temporal.", equipo);

    // ¿Se olvidó la contraseña del admin? Crea un archivo vacío llamado "restablecer-admin.txt" en la
    // carpeta DulcePan.API y reinicia: el admin vuelve a la contraseña inicial (y debe cambiarla al entrar).
    // Solo funciona desde la computadora donde corre el programa. El archivo se borra solo.
    var archivoRestablecer = Path.Combine(app.Environment.ContentRootPath, "restablecer-admin.txt");
    if (File.Exists(archivoRestablecer))
    {
        await auth.RestablecerAdminAsync(contrasenaInicial);
        File.Delete(archivoRestablecer);
        app.Logger.LogWarning("Se restableció la contraseña del usuario 'admin' a la contraseña inicial.");
    }

    // Igual para otros usuarios: "restablecer-usuarios.txt" con una línea por usuario: usuario=ContraseñaTemporal
    var archivoUsuarios = Path.Combine(app.Environment.ContentRootPath, "restablecer-usuarios.txt");
    if (File.Exists(archivoUsuarios))
    {
        foreach (var linea in File.ReadAllLines(archivoUsuarios))
        {
            var partes = linea.Split('=', 2, StringSplitOptions.TrimEntries);
            if (partes.Length != 2 || partes[0].Length == 0) continue;
            try
            {
                var ok = await auth.RestablecerPorNombreAsync(partes[0], partes[1]);
                app.Logger.LogWarning(ok ? "Contraseña temporal puesta al usuario '{Usuario}'." : "No existe el usuario '{Usuario}'.", partes[0]);
            }
            catch (InvalidOperationException ex) { app.Logger.LogError("{Error}", ex.Message); }
        }
        File.Delete(archivoUsuarios);
    }

    var desbloqueados = await auth.DesbloquearTodosAsync();
    if (desbloqueados > 0)
        app.Logger.LogWarning("Se desbloquearon {Cantidad} usuario(s) que tenían intentos fallidos.", desbloqueados);

    var catalogoAdmin = scope.ServiceProvider.GetRequiredService<CatalogoAdminService>();
    await catalogoAdmin.SincronizarCategoriasAsync();

    // Productos de la app de escritorio (46, con foto y descuentos): se agregan una sola vez, sin tocar los que ya existen
    var agregados = await catalogoAdmin.SembrarCatalogoBaseAsync();
    if (agregados > 0)
        app.Logger.LogInformation("Se agregaron {Cantidad} productos del catálogo de la app de escritorio.", agregados);

    // Productos dominicanos nuevos (quipes, catibías, quesillo, jugos naturales...): también una sola vez
    var dominicanos = await catalogoAdmin.SembrarCatalogoDominicanoAsync();
    if (dominicanos > 0)
        app.Logger.LogInformation("Se agregaron {Cantidad} productos dominicanos al catálogo.", dominicanos);

    // Fotos reales de los productos (wwwroot/catalogo): se ponen una sola vez y no tocan las fotos subidas desde el admin
    var conFoto = await catalogoAdmin.AplicarFotosCatalogoAsync();
    if (conFoto > 0)
        app.Logger.LogInformation("Se pusieron fotos reales a {Cantidad} productos.", conFoto);
}

// Cabeceras de seguridad básicas
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

// Fotos de productos y portada
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(carpetaUploads),
    RequestPath = "/uploads",
    OnPrepareResponse = ctx => ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=604800"
});

// Fotos de los productos de la app de escritorio: DulcePan.API/wwwroot/catalogo
var carpetaCatalogo = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "catalogo");
if (Directory.Exists(carpetaCatalogo))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(carpetaCatalogo),
        RequestPath = "/catalogo",
        OnPrepareResponse = ctx => ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=604800"
    });
}

app.UseCors("ReactFrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

app.MapGet("/api/health", (IAsistenteVirtual asistente, IPasarelaPago pasarela) => Results.Ok(new
{
    status = "OK",
    system = "DulcePan API (.NET 10)",
    asistente = asistente.Nombre,
    pasarela = pasarela.Nombre,
    timestamp = DateTime.UtcNow
}));

using (var scope = app.Services.CreateScope())
    app.Logger.LogInformation("Asistente del chat: {Asistente}",
        scope.ServiceProvider.GetRequiredService<IAsistenteVirtual>().Nombre);

app.Run();
