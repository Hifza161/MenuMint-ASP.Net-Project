using Dapper;
using MenuMint.Interfaces;
using MenuMint.Models;
using Microsoft.AspNetCore.Identity;

namespace MenuMint.Data;

// Creates sample owners, restaurants and menus so the app and the admin pages have real data.
// Controlled by "SeedDemoData" in appsettings.json. Skips owners that already exist,
// so a new entry in the list below is added on the next start without touching the rest.
public static class DemoDataSeeder
{
    private const string DemoPassword = "Demo12345";
    private const string Dishes = "/images/dishes/";

    private record DemoItem(string Name, string Description, decimal Price, string Emoji,
        string? Image = null, bool Available = true);
    private record DemoCategory(string Name, DemoItem[] Items);
    private record DemoRestaurant(string Owner, string Email, string Name, string Description,
        string Address, string Phone, int DaysAgo, bool Active, DemoCategory[] Menu, string? Logo = null);

    private static readonly DemoRestaurant[] Restaurants =
    {
        // ---- Featured demo restaurant: all nine dishes with photos ----
        new("Hifza Rasool", "owner@menumint.com", "Saffron & Salt",
            "Wood-fired pizza, smash burgers and desserts worth the detour.",
            "Liberty Market, Lahore", "0300 5550100", 12, true,
            new DemoCategory[]
            {
                new("Starters", new DemoItem[]
                {
                    new("Bruschetta", "Tomato, basil, olive oil", 650, "🥖", Dishes + "bruschetta.jpg"),
                    new("Crispy Wings", "Smoky BBQ glaze", 850, "🍗", Dishes + "crispy-wings.jpg")
                }),
                new("Main Course", new DemoItem[]
                {
                    new("Margherita Pizza", "Fresh basil, mozzarella", 1450, "🍕", Dishes + "margherita-pizza.jpg"),
                    new("Smash Burger", "Double patty, house sauce", 1250, "🍔", Dishes + "smash-burger.jpg"),
                    new("Alfredo Pasta", "Creamy parmesan sauce", 1350, "🍝", Dishes + "alfredo-pasta.jpg", Available: false)
                }),
                new("Desserts", new DemoItem[]
                {
                    new("Lava Cake", "Warm chocolate center", 750, "🍰", Dishes + "lava-cake.jpg"),
                    new("Mango Kulfi", "Pistachio topping", 450, "🍨", Dishes + "mango-kulfi.jpg")
                }),
                new("Beverages", new DemoItem[]
                {
                    new("Mint Margarita", "Fresh mint, lime, soda", 550, "🍹", Dishes + "mint-margarita.jpg"),
                    new("Cold Coffee", "Iced, creamy, bold", 600, "☕", Dishes + "cold-coffee.jpg")
                })
            },
            Logo: "/images/scenes/logo.jpg"),   // used only if that file exists

        new("Ahmed Raza", "ahmed@kbh.pk", "Karachi Biryani House",
            "Slow-cooked biryani and Karachi street classics.", "Dolmen Road, Karachi", "0321 5550101", 3, true,
            new DemoCategory[]
            {
                new("Biryani", new DemoItem[]
                {
                    new("Chicken Biryani", "Layered basmati, tender chicken", 650, "🍛"),
                    new("Beef Biryani", "Rich, spicy and slow cooked", 750, "🍛"),
                    new("Egg Biryani", "Mild and fragrant", 480, "🥚")
                }),
                new("Sides", new DemoItem[]
                {
                    new("Raita", "Cool yoghurt with cucumber", 120, "🥣"),
                    new("Kachumber Salad", "Fresh and crunchy", 150, "🥗")
                })
            }),
        new("Sana Malik", "sana@tikka.pk", "Lahore Tikka Corner",
            "Charcoal-grilled tikka and fresh naan.", "MM Alam Road, Lahore", "0300 5550102", 20, true,
            new DemoCategory[]
            {
                new("Grill", new DemoItem[]
                {
                    new("Chicken Tikka", "Four pieces, mint chutney", 780, "🍗"),
                    new("Seekh Kabab", "Hand-minced beef, spiced", 720, "🍢"),
                    new("Malai Boti", "Creamy, melt-in-the-mouth", 850, "🍖")
                }),
                new("Bread", new DemoItem[]
                {
                    new("Garlic Naan", "Baked fresh in the tandoor", 90, "🫓"),
                    new("Roghni Naan", "Soft, with sesame seeds", 80, "🫓")
                })
            }),
        new("Usman Tariq", "usman@brewbite.com", "Brew & Bite Café",
            "Specialty coffee, pastries and quiet corners.", "Gulberg III, Lahore", "0333 5550103", 35, true,
            new DemoCategory[]
            {
                new("Coffee", new DemoItem[]
                {
                    new("Flat White", "Double shot, silky milk", 520, "☕"),
                    new("Cold Brew", "Steeped for 18 hours", 580, "🧊", Dishes + "cold-coffee.jpg"),
                    new("Mocha", "Dark chocolate and espresso", 560, "☕")
                }),
                new("Bakery", new DemoItem[]
                {
                    new("Butter Croissant", "Flaky and warm", 350, "🥐"),
                    new("Blueberry Muffin", "Baked every morning", 320, "🧁")
                })
            }),
        new("Maria Khan", "maria@greenfork.pk", "The Green Fork",
            "Fresh bowls, salads and plant-forward plates.", "F-7 Markaz, Islamabad", "0345 5550104", 58, true,
            new DemoCategory[]
            {
                new("Bowls", new DemoItem[]
                {
                    new("Quinoa Bowl", "Roasted veg, tahini dressing", 1150, "🥗"),
                    new("Chickpea Bowl", "Spiced chickpeas, avocado", 1050, "🥙")
                }),
                new("Drinks", new DemoItem[]
                {
                    new("Green Juice", "Spinach, apple, ginger", 480, "🥤"),
                    new("Mint Lemonade", "Fresh and tangy", 320, "🍋", Dishes + "mint-margarita.jpg")
                })
            }),
        new("Bilal Hussain", "bilal@spice.pk", "Spice Route",
            "Regional curries from across the subcontinent.", "Clifton Block 5, Karachi", "0312 5550105", 75, false,
            new DemoCategory[]
            {
                new("Curries", new DemoItem[]
                {
                    new("Butter Chicken", "Creamy tomato gravy", 980, "🍛"),
                    new("Dal Makhani", "Slow-simmered black lentils", 720, "🍲")
                })
            }),
        new("Ayesha Noor", "ayesha@dd.pk", "Dessert Dreams",
            "Cakes, kulfi and everything sweet.", "DHA Phase 6, Lahore", "0301 5550106", 110, true,
            new DemoCategory[]
            {
                new("Cakes", new DemoItem[]
                {
                    new("Red Velvet Slice", "Cream cheese frosting", 620, "🍰"),
                    new("Chocolate Fudge", "Dense and glossy", 640, "🍫", Dishes + "lava-cake.jpg")
                }),
                new("Frozen", new DemoItem[]
                {
                    new("Pistachio Kulfi", "Traditional, slow-frozen", 380, "🍨", Dishes + "mango-kulfi.jpg"),
                    new("Mango Sorbet", "Alphonso mango", 340, "🥭")
                })
            })
    };

    public static async Task SeedAsync(IServiceProvider sp)
    {
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");
        var env = sp.GetRequiredService<IWebHostEnvironment>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var setup = sp.GetRequiredService<IRestaurantSetupService>();
        var restaurants = sp.GetRequiredService<IRestaurantRepository>();
        var categories = sp.GetRequiredService<ICategoryRepository>();
        var items = sp.GetRequiredService<IMenuItemRepository>();
        var factory = sp.GetRequiredService<IDbConnectionFactory>();

        foreach (var demo in Restaurants)
        {
            if (await users.FindByEmailAsync(demo.Email) is not null) continue;

            var user = new ApplicationUser
            {
                UserName = demo.Email,
                Email = demo.Email,
                FullName = demo.Owner,
                EmailConfirmed = true,
                IsActive = demo.Active
            };

            var created = await users.CreateAsync(user, DemoPassword);
            if (!created.Succeeded)
            {
                logger.LogWarning("Demo owner {Email} was not created: {Errors}", demo.Email,
                    string.Join("; ", created.Errors.Select(e => e.Description)));
                continue;
            }
            await users.AddToRoleAsync(user, "Owner");

            var rid = await setup.CreateForOwnerAsync(user.Id, demo.Name);

            var r = (await restaurants.GetByIdAsync(rid))!;
            r.Description = demo.Description;
            r.Address = demo.Address;
            r.Phone = demo.Phone;

            // A logo is only used if the file really exists in wwwroot
            if (demo.Logo is not null &&
                File.Exists(Path.Combine(env.WebRootPath, demo.Logo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))))
                r.LogoPath = demo.Logo;

            await restaurants.UpdateProfileAsync(r);
            if (!demo.Active) await restaurants.SetActiveAsync(rid, false);

            // Spread the sign-up dates over several months so the admin chart has something to show
            using (var db = factory.CreateConnection())
            {
                await db.ExecuteAsync(
                    "UPDATE dbo.Restaurants SET CreatedAt = @createdAt WHERE RestaurantId = @rid",
                    new { rid, createdAt = DateTime.UtcNow.AddDays(-demo.DaysAgo) });
            }

            foreach (var cat in demo.Menu)
            {
                var categoryId = await categories.CreateAsync(rid, cat.Name);
                foreach (var it in cat.Items)
                {
                    await items.CreateAsync(new MenuItem
                    {
                        RestaurantId = rid,
                        CategoryId = categoryId,
                        Name = it.Name,
                        Description = it.Description,
                        Price = it.Price,
                        Emoji = it.Emoji,
                        ImagePath = it.Image,
                        IsAvailable = it.Available
                    });
                }
            }

            logger.LogInformation("Seeded demo restaurant '{Name}' (/m/{Slug})", demo.Name, r.Slug);
        }
    }
}