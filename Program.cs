var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddRazorPages();
builder.Services.AddSession(); // Add this line

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseSession(); // Add this line
app.UseAuthorization();

app.MapRazorPages();
app.Run();
