using System.Text;
using ApiEcommerce.Costants;
using ApiEcommerce.Data;
using ApiEcommerce.Mapping;
using ApiEcommerce.Models;
using ApiEcommerce.Repository;
using ApiEcommerce.Repository.IRepository;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var dbConnectionString = builder.Configuration.GetConnectionString("ConexionSql");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
  options.UseSqlServer(dbConnectionString)
  .UseSeeding((context, _) =>
  {
    var appContext = (ApplicationDbContext)context;
    // Seeding de Roles
    DataSeeder.SeedData(appContext);
  })
);

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddResponseCaching(options =>
{
  options.MaximumBodySize = 1024 * 1024;
  options.UseCaseSensitivePaths = true;
});

builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
MapsterConfiguration.Register();



var secretKey = builder.Configuration.GetValue<string>("ApiSettings:SecretKey");
if (string.IsNullOrEmpty(secretKey))
{
  throw new InvalidOperationException("SecretKey no está configurada");
}

builder.Services.AddAuthentication(options =>
{
  options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
  options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
  options.RequireHttpsMetadata = false;
  options.SaveToken = true;
  options.TokenValidationParameters = new TokenValidationParameters
  {
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
    ValidateIssuer = false,
    ValidateAudience = false
  };
})
;

builder.Services.AddControllers(options =>
{
  options.CacheProfiles.Add(CacheProfiles.Default10, CacheProfiles.Profile10);

  options.CacheProfiles.Add(CacheProfiles.Default20, CacheProfiles.Profile20);
}
);
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
// builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
  // 1. Definimos el esquema tradicional de seguridad como "Bearer"
  options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
  {
    Description = "Nuestra API utiliza la Autenticación JWT usando el esquema Bearer. \r\n\r\n" +
                    "Ingresa unicamente el token generado.\r\n\r\n",
    Name = "Authorization",
    In = ParameterLocation.Header,
    Type = SecuritySchemeType.Http,
    Scheme = "bearer",
    BearerFormat = "JWT"
  });

  // 2. CORRECCIÓN CS1503: Usamos el nuevo patrón de función delegada (document => ...)
  options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
  {
    {
      new OpenApiSecuritySchemeReference("bearer", document),
      new List<string>()
    }
  });

  // Añadimos documentación
  options.SwaggerDoc("v1", new OpenApiInfo
  {
    Version = "v1",
    Title = "API Ecommerce",
    Description = "API para gestionar productos y usuarios",
    TermsOfService = new Uri("http://example.com/terms"),
    Contact = new OpenApiContact
    {
      Name = "DevTalles",
      Url = new Uri("https://devtalles.com")
    },
    License = new OpenApiLicense
    {
      Name = "Licencia de uso",
      Url = new Uri("http://example.com/license")
    }
  });

  options.SwaggerDoc("v2", new OpenApiInfo
  {
    Version = "v2",
    Title = "API Ecommerce v2",
    Description = "API en su versión 2 para la gestión de productos y usuarios",
    TermsOfService = new Uri("http://example.com/termsv2"),
    Contact = new OpenApiContact
    {
      Name = "DevTalles",
      Url = new Uri("https://devtalles.com")
    },
    License = new OpenApiLicense
    {
      Name = "Licencia de uso",
      Url = new Uri("http://example.com/licensev2")
    }
  });
});

var apiVersioningBuilder = builder.Services.AddApiVersioning(option =>
{
  option.AssumeDefaultVersionWhenUnspecified = true;
  option.DefaultApiVersion = new ApiVersion(1, 0);
  option.ReportApiVersions = true;
  // option.ApiVersionReader = ApiVersionReader.Combine(new QueryStringApiVersionReader("api-version")); //?api-version
});

apiVersioningBuilder.AddApiExplorer(option =>
{
  option.GroupNameFormat = "'v'VVV"; // v1, v2, v3...
  option.SubstituteApiVersionInUrl = true; // api/v{version}/products
});

builder.Services.AddCors(options =>
  {
    options.AddPolicy(PolicyNames.AllowSpecificOrigin,
    builder =>
      {
        builder.WithOrigins("*").AllowAnyMethod().AllowAnyHeader();
      }
    );
  }
);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
  // app.MapOpenApi();
  app.UseSwagger();
  app.UseSwaggerUI(options =>
  {
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
    options.SwaggerEndpoint("/swagger/v2/swagger.json", "v2");
  });
}

app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseCors(PolicyNames.AllowSpecificOrigin);

app.UseResponseCaching();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();