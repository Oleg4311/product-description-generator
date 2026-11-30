using HN_GenerateProductDescriptionByName.Server.Services;
using Microsoft.EntityFrameworkCore;


namespace HN_GenerateProductDescriptionByName.Server
{
    public class Program
    {
        public static void Main(string[] args) => BuildApp(args).Run();

        public static WebApplication BuildApp(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            // ApplicationPart нужен, когда приложение поднимают из тестов
            builder.Services.AddControllers().AddApplicationPart(typeof(Program).Assembly);
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var settings = ServiceSettings.FromConfiguration(builder.Configuration);
            builder.Services.AddSingleton(settings);
            builder.Services.AddScoped<ProductDescriptionService>();

            if (settings.Mode == AppMode.Live)
            {
                builder.Services.AddDbContext<CustomDbContext>(options => options.UseNpgsql(settings.ConnectionString!));
                builder.Services.AddScoped<IProductCatalog, DbProductCatalog>();
                builder.Services.AddHttpClient<IProductSources, HttpProductSources>(
                    client => client.Timeout = TimeSpan.FromSeconds(60));
            }
            else
            {
                builder.Services.AddSingleton<IProductCatalog, StubProductCatalog>();
                builder.Services.AddSingleton<IProductSources, StubProductSources>();
            }


            var app = builder.Build();

            if (settings.Mode == AppMode.Live)
            {
                using var scope = app.Services.CreateScope();
                //Applying migrations to run programm
                scope.ServiceProvider.GetRequiredService<CustomDbContext>().Database.Migrate();
            }
            else
            {
                app.Logger.LogWarning("ДЕМО-РЕЖИМ: внешние сервисы и БД не настроены, ответы синтетические.");
            }

            app.UseDefaultFiles();
            app.UseStaticFiles();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseAuthorization();


            app.MapControllers();

            app.MapFallbackToFile("/index.html");

            return app;
        }
    }
}
