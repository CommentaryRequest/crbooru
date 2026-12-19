using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;
using CRbooru.Models;
using CRbooru.Data;
using CRbooru.Services;
using CRbooru.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Configure database
var connectionString = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<CRbooruContext>(options => options.UseNpgsql(connectionString)
    .UseSeeding((context, _) => {
        if (!context.Set<User>().Any(u => u.Role == UserRole.System)) {
            context.Set<User>().Add(new User {
                Name = User.SYSTEM_USER_NAME,
                Role = UserRole.System
            });
            context.SaveChanges();
        }
    })
    .UseAsyncSeeding(async (context, _, cancellationToken) => {
        if (!await context.Set<User>().AnyAsync(u => u.Role == UserRole.System, cancellationToken)) {
            context.Set<User>().Add(new User {
                Name = User.SYSTEM_USER_NAME,
                Role = UserRole.System
            });
            await context.SaveChangesAsync(cancellationToken);
        }
    }));

var imagesRoot = Path.Combine(builder.Environment.ContentRootPath, "Storage", "Images");
builder.Services.AddSingleton(new StorageOptions(imagesRoot));

// Model services
builder.Services.AddScoped<MediaAssetService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<TagService>();
builder.Services.AddScoped<UploadService>();
builder.Services.AddScoped<UploadMediaAssetService>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<PostUpdateService>();
builder.Services.AddScoped<PostCreateService>();
builder.Services.AddScoped<PostVersionService>();
builder.Services.AddScoped<PoolService>();
builder.Services.AddScoped<PoolUpdateService>();
builder.Services.AddScoped<PoolPostService>();
builder.Services.AddScoped<PoolVersionService>();
builder.Services.AddScoped<TagImplicationService>();
builder.Services.AddScoped<ArtistCommentaryService>();
builder.Services.AddScoped<ArtistCommentaryVersionService>();

// Authentication
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddAuthentication("CRbooruSession")
    .AddCookie("CRbooruSession", options =>
    {
        options.LoginPath = "/users/login";
    });

// Configuration
builder.Services.Configure<SiteSettings>(builder.Configuration.GetSection("Site"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles(new StaticFileOptions {
    FileProvider = new PhysicalFileProvider(
        Path.Combine(app.Environment.ContentRootPath, "Assets")
    ),
    RequestPath = ""
});

Directory.CreateDirectory(imagesRoot);
app.UseStaticFiles(new StaticFileOptions {
    FileProvider = new PhysicalFileProvider(imagesRoot),
    RequestPath = "/images"
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
