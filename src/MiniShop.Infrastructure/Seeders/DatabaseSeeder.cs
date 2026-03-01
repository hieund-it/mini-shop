using MiniShop.Core.Constants;
using MiniShop.Core.Entities;
using MiniShop.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MiniShop.Infrastructure.Seeders;

public class DatabaseSeeder
{
    private readonly MiniShopContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;
    private const int BATCH_SIZE = 10000;
    private const int PRODUCT_COUNT = 5000;
    private const int ORDER_COUNT = 500000;

    public DatabaseSeeder(MiniShopContext context, ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        try
        {
            // Seed Users
            if (!_context.Users.Any())
            {
                _logger.LogInformation("🔄 Đang tạo tài khoản mặc định...");
                await SeedUsersAsync();
            }

            // Seed Products
            if (!_context.Products.Any())
            {
                _logger.LogInformation("🔄 Đang tạo 5,000 sản phẩm...");
                await SeedProductsAsync();
            }

            // Seed Orders with OrderItems
            if (!_context.Orders.Any())
            {
                _logger.LogInformation("🔄 Đang tạo 500,000 đơn hàng với ~1,000,000 chi tiết đơn...");
                await SeedOrdersAsync();
            }

            _logger.LogInformation("✅ Database đã được seeding thành công!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Lỗi khi seeding database: {Message}", ex.Message);
            throw;
        }
    }

    private async Task SeedUsersAsync()
    {
        // Seed passwords are read from environment variables.
        // These accounts are development-only (seeder is gated to IsDevelopment in Program.cs).
        // Set SEED_ADMIN_PASSWORD / SEED_USER_PASSWORD env vars to override the dev defaults.
        var adminPassword = Environment.GetEnvironmentVariable("SEED_ADMIN_PASSWORD") ?? "Dev@Admin1!";
        var userPassword = Environment.GetEnvironmentVariable("SEED_USER_PASSWORD") ?? "Dev@User1!";

        var users = new List<User>
        {
            new User
            {
                Username = "admin",
                Email = "admin@minishop.com",
                FullName = "Administrator",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Role = Roles.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new User
            {
                Username = "user1",
                Email = "user1@minishop.com",
                FullName = "Nguyễn Văn A",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(userPassword),
                Role = Roles.User,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new User
            {
                Username = "user2",
                Email = "user2@minishop.com",
                FullName = "Trần Thị B",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(userPassword),
                Role = Roles.User,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        await _context.Users.AddRangeAsync(users);
        await _context.SaveChangesAsync();
        _logger.LogInformation("✅ Đã tạo 3 tài khoản mặc định (admin/user1/user2)");
    }

    private async Task SeedProductsAsync()
    {
        var productNames = new[] 
        { 
            "Laptop", "Desktop", "Monitor", "Keyboard", "Mouse", "Headphone", "SSD", "RAM", 
            "GPU", "CPU", "Motherboard", "Case", "PSU", "Cooler", "Fan", "Webcam"
        };

        var brands = new[] 
        { 
            "Dell", "HP", "ASUS", "Apple", "Samsung", "LG", "Logitech", "Corsair", "Kingston", 
            "Intel", "AMD", "NVIDIA", "Western Digital", "Canon", "Nikon", "Sony"
        };

        var products = new List<Product>();
        var random = new Random();

        for (int i = 1; i <= PRODUCT_COUNT; i++)
        {
            var name = $"{brands[random.Next(brands.Length)]} {productNames[random.Next(productNames.Length)]} {i}";
            var price = Math.Round((decimal)(random.Next(50, 5000) + random.NextDouble()), 2);
            var quantity = random.Next(1, 100);

            products.Add(new Product
            {
                Name = name,
                Description = $"Mô tả sản phẩm {i}: Sản phẩm chất lượng cao với giá tốt nhất thị trường",
                Price = price,
                Quantity = quantity,
                CreatedAt = DateTime.UtcNow.AddDays(-random.Next(0, 365)),
                UpdatedAt = DateTime.UtcNow
            });

            if (products.Count >= BATCH_SIZE)
            {
                await _context.Products.AddRangeAsync(products);
                await _context.SaveChangesAsync();
                _logger.LogInformation("  ✓ Đã tạo {Count} sản phẩm...", i);
                products.Clear();
            }
        }

        if (products.Count > 0)
        {
            await _context.Products.AddRangeAsync(products);
            await _context.SaveChangesAsync();
        }
        _logger.LogInformation("✅ Đã tạo xong {Count} sản phẩm", PRODUCT_COUNT);
    }

    private async Task SeedOrdersAsync()
    {
        var firstNames = new[] 
        { 
            "Nguyễn", "Trần", "Hoàng", "Phạm", "Lê", "Đỗ", "Võ", "Bùi", "Đặng", "Vũ",
            "Hồ", "Tô", "Tạ", "Phan", "Dương", "Thái", "Tuyết", "Kiều", "Bá", "Bùi"
        };

        var lastNames = new[] 
        { 
            "Văn A", "Thị B", "Minh C", "Quốc D", "Thị E", "Anh F", "Phương G", "Linh H",
            "Tuấn I", "Hải J", "Tâm K", "Khánh L", "Mạnh M", "Nam N", "Oanh O", "Phúc P"
        };

        var domains = new[] { "example.com", "gmail.com", "yahoo.com", "company.com", "mail.com" };
        var orderBatch = new List<Order>();
        var random = new Random();

        // Load tất cả products vào memory một lần
        var products = await _context.Products.AsNoTracking().ToListAsync();
        var totalProducts = products.Count;

        for (int i = 1; i <= ORDER_COUNT; i++)
        {
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];
            var customerName = $"{firstName} {lastName}";
            var email = $"{firstName.ToLower()}.{lastName.ToLower().Replace(" ", "")}@{domains[random.Next(domains.Length)]}";
            var phone = $"+84{random.Next(900000000, 999999999)}";

            var order = new Order
            {
                CustomerName = customerName,
                CustomerEmail = email,
                CustomerPhone = phone,
                TotalAmount = 0,
                Status = (OrderStatus)random.Next(0, 4),
                CreatedAt = DateTime.UtcNow.AddDays(-random.Next(0, 365)),
                UpdatedAt = DateTime.UtcNow
            };

            // Tạo 2 order items per order (tổng ~1 triệu order items)
            var orderItems = new List<OrderItem>();
            decimal orderTotal = 0;

            for (int j = 0; j < 2; j++)
            {
                var product = products[random.Next(totalProducts)];
                var quantity = random.Next(1, 5);
                var itemTotal = product.Price * quantity;

                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = quantity,
                    UnitPrice = product.Price,
                    Total = itemTotal
                });

                orderTotal += itemTotal;
            }

            order.TotalAmount = orderTotal;
            order.OrderItems = orderItems;
            orderBatch.Add(order);

            if (orderBatch.Count >= BATCH_SIZE)
            {
                await _context.Orders.AddRangeAsync(orderBatch);
                await _context.SaveChangesAsync();
                _logger.LogInformation("  ✓ Đã tạo {OrderCount} đơn hàng (~{ItemCount} order items)...", i, i * 2);
                orderBatch.Clear();
            }
        }

        if (orderBatch.Count > 0)
        {
            await _context.Orders.AddRangeAsync(orderBatch);
            await _context.SaveChangesAsync();
        }
        _logger.LogInformation("✅ Đã tạo xong {OrderCount} đơn hàng (~{ItemCount} order items)", ORDER_COUNT, ORDER_COUNT * 2);
    }
}
