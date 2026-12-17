using Asp.Versioning;
using catalog_api.Context;
using catalog_api.DTOs.Mappings;
using catalog_api.Models;
using catalog_api.RateLimitOptions;
using catalog_api.Repositories;
using catalog_api.Repositories.Interfaces;
using catalog_api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace catalog_api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                    options.JsonSerializerOptions
                    .ReferenceHandler = ReferenceHandler.IgnoreCycles)
                        .AddNewtonsoftJson();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("OrigensComAcessoPermitido",
                    policy =>
                    {
                        policy.WithOrigins("https://apirequest.io")
                              .WithMethods("GET", "POST")
                              .AllowAnyHeader();
                    });
            });

            builder.Services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Info = new Microsoft.OpenApi.Models.OpenApiInfo
                    {
                        Version = "v1.0",
                        Title = "API de Catálogo",
                        Description = "Catálogo de produtos e categorias.",
                        Contact = new Microsoft.OpenApi.Models.OpenApiContact
                        {
                            Name = "Felipe de Oliveira",
                            Email = "felipe11.devcode@gmail.com",
                            Url = new Uri("https://github.com/felipeolv11")
                        }
                    };

                    document.Components ??= new Microsoft.OpenApi.Models.OpenApiComponents();

                    document.Components.SecuritySchemes.Add("Bearer",
                        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                        {
                            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT",
                            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                            Description = "Digite o token JWT"
                        });

                    document.SecurityRequirements.Add(
                        new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
                        {
                            {
                                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                                {
                                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                                    {
                                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                        Id = "Bearer"
                                    }
                                },
                                Array.Empty<string>()
                            }
                        });

                    return Task.CompletedTask;
                });
            });

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            string mySqlConnection = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseMySql(mySqlConnection,
                ServerVersion.AutoDetect(mySqlConnection)));

            var secretKey = builder.Configuration["JWT:SecretKey"] ?? throw new ArgumentException("A secret key é inválida!");

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidAudience = builder.Configuration["JWT:ValidAudience"],
                    ValidIssuer = builder.Configuration["JWT:ValidIssuer"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
                };
            });

            var myOptions = new MyRateLimitOptions();

            builder.Configuration.GetSection(MyRateLimitOptions.MyRateLimit).Bind(myOptions);

            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpcontext =>
                                        RateLimitPartition.GetFixedWindowLimiter(
                                                           partitionKey: httpcontext.User.Identity?.Name ??
                                                           httpcontext.Request.Headers.Host.ToString(),
                                        factory: partition => new FixedWindowRateLimiterOptions
                                        {
                                            AutoReplenishment = myOptions.AutoReplenishment,
                                            PermitLimit = myOptions.PermitLimit,
                                            QueueLimit = myOptions.QueueLimit,
                                            Window = TimeSpan.FromSeconds(myOptions.Window)
                                        }));
            });

            builder.Services.AddApiVersioning(o =>
            {
                o.DefaultApiVersion = new ApiVersion(1, 0);
                o.AssumeDefaultVersionWhenUnspecified = true;
                o.ReportApiVersions = true;
                o.ApiVersionReader = ApiVersionReader.Combine(
                                      new QueryStringApiVersionReader(),
                                      new UrlSegmentApiVersionReader());
            }).AddApiExplorer(o =>
            {
                o.GroupNameFormat = "'v'VVV";
                o.SubstituteApiVersionInUrl = true;
            });

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

                options.AddPolicy("SuperAdminOnly", policy => policy.RequireRole("Admin").RequireClaim("id", "felipe"));

                options.AddPolicy("UserOnly", policy => policy.RequireRole("User", "Admin"));

                options.AddPolicy("ExclusiveOnly", policy => policy.RequireAssertion(context =>
                    context.User.HasClaim(claim => claim.Type == "id" && claim.Value == "felipe")
                    || context.User.IsInRole("SuperAdmin")));
            });

            builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
            builder.Services.AddScoped<IProdutoRepository, ProdutoRepository>();
            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<ITokenService, TokenService>();

            builder.Services.AddAutoMapper(typeof(CatalogoDTOMappingProfile));

            builder.Services.AddMemoryCache();

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            // builder.Services.AddOpenApi();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.UseSwaggerUI(options =>
                    options.SwaggerEndpoint("/openapi/v1.json", "catalog api"));
            }

            app.UseCors();

            app.UseHttpsRedirection();

            app.UseAuthentication();

            app.UseRateLimiter();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
