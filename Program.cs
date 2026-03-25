using Arbor.Data;
using Arbor.Domain.Entities;
using Arbor.Services.Tree;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IItemTreeBuilder, ItemTreeBuilder>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seed a default root item if the table has no roots.
// This prevents the tree view from rendering nothing when only child items exist.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
        .CreateLogger("TreeSeed");

    try
    {
        var hasAnyRoot = await db.Items.AsNoTracking().AnyAsync(i => i.ParentId == null);
        if (!hasAnyRoot)
        {
            db.Items.Add(new Item
            {
                Name = "Default Root",
                Weight = 1,
                ParentId = null
            });
            await db.SaveChangesAsync();

            logger.LogInformation("Seeded default root item because none existed.");
        }
    }
    catch (Exception ex)
    {
        // Avoid breaking the app if migrations haven't been applied yet.
        logger.LogWarning(ex, "Tree seed skipped (database may not be ready).");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
