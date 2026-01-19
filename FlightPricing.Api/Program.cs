
using FlightPricing.Api.Helper;
using FlightPricing.Application;
using FlightPricing.Infrastructure;


namespace FlightPricing.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // --------------------
            // Controllers + JSON
            // --------------------
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy =
                        System.Text.Json.JsonNamingPolicy.CamelCase;
                    options.JsonSerializerOptions.DefaultIgnoreCondition =
                        System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
                });

            // --------------------
            // Application & Infrastructure
            // --------------------
            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(builder.Configuration);

            // --------------------
            // OpenAPI (NEW .NET 9 pipeline – optional)
            // Generates /openapi/v1.json (no Swagger UI)
            // --------------------
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddOpenApi();

            // --------------------
            // CORS
            // --------------------
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader());
            });

            // --------------------
            // Health Checks
            // --------------------
            builder.Services.AddHealthChecks();

            // --------------------
            // Build app
            // --------------------
            var app = builder.Build();

            // --------------------
            // Middleware
            // --------------------
            app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

            app.UseHttpsRedirection();
            app.UseCors("AllowAll");
            app.UseAuthorization();

            // --------------------
            // OpenAPI endpoint (JSON only)
            // --------------------
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi(); // /openapi/v1.json
            }

            // --------------------
            // Controllers
            // --------------------
            app.MapControllers();

            // --------------------
            // Run
            // --------------------
            app.Run();

        }
    }
}
