using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TodoApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ToDoDbContext>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the token only, without the word Bearer"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
var jwt = builder.Configuration.GetSection("JWT");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["issuer"],
            ValidAudience = jwt["audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwt["secret"]!))
        };
    });

builder.Services.AddAuthorization();
var app = builder.Build();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapPost("/register", (ToDoDbContext context, User user) =>
{
    if (context.Users.Any(u => u.Username == user.Username))
        return Results.Conflict("Username already exists");

    context.Users.Add(new User { Username = user.Username, Password = user.Password });
    context.SaveChanges();
    return Results.Ok();
});
app.MapPost("/login", (ToDoDbContext context, User user) =>
{
    var existing = context.Users.FirstOrDefault(u =>
        u.Username == user.Username && u.Password == user.Password);
    if (existing is null) return Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, existing.Id.ToString()),
        new Claim(ClaimTypes.Name, existing.Username)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["secret"]!));

    var token = new JwtSecurityToken(
        issuer: jwt["issuer"],
        audience: jwt["audience"],
        claims: claims,
        expires: DateTime.UtcNow.AddHours(1),
        signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
});
app.MapGet("/items", (ToDoDbContext context) => context.Items).RequireAuthorization();
app.MapGet("/items/{id}", (ToDoDbContext context, int id) => context.Items.Where((i) => i.Id == id)).RequireAuthorization();
app.MapPost("/items", (ToDoDbContext context, Item item) =>
{
    context.Items.Add(item);
    context.SaveChanges();
    return item;
}).RequireAuthorization();
app.MapPut("/items/{id}", (ToDoDbContext context, int id, Item item) =>
{
    var existing = context.Items.Find(id);
    if (existing is null) return Results.NotFound();
    if (item.Name is not null) existing.Name = item.Name;
    existing.IsComplete = item.IsComplete;
    context.SaveChanges();
    return Results.Ok(existing);
}).RequireAuthorization();
app.MapDelete("/items/{id}", (ToDoDbContext context, int id) =>
{
    var existing = context.Items.Find(id);
    if (existing is null) return Results.NotFound();
    context.Remove(existing);
    context.SaveChanges();
    return Results.Ok(existing);
}).RequireAuthorization();
app.MapGet("/", () => Results.Redirect("/swagger"));
app.Run();
