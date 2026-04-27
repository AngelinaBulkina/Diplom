using Microsoft.EntityFrameworkCore;
using PetShop.Models;

namespace PetShop.Data
{
    public static class DbInitializer
    {
        public static void Initialize(PetShopDbContext context)
        {
            //context.Database.EnsureCreated();
            //CreatePromoCodesTable(context);

            // Проверяем, есть ли уже категории
            //if (context.Categories.Any())
            //{
            //    // База уже инициализирована, но проверяем администратора
            //    EnsureAdminExists(context);
            //    return;
            //}

            // Добавляем категории
            //var categories = new Category[]
            //{
            //    new Category { Name = "Корм", Description = "Сухие и влажные корма для животных" },
            //    new Category { Name = "Игрушки", Description = "Игрушки для развлечения питомцев" },
            //    new Category { Name = "Аксессуары", Description = "Ошейники, поводки, миски и др." },
            //    new Category { Name = "Здоровье", Description = "Витамины, лекарства, средства ухода" },
            //    new Category { Name = "Здоровье123", Description = "Витамины, лекарства, средства ухода" },
            //    new Category { Name = "Наполнители", Description = "Наполнители для туалетов" }
            //};

            //foreach (var c in categories)
            //{
            //    context.Categories.Add(c);
            //}
            //context.SaveChanges();

            // Добавляем администратора
            //EnsureAdminExists(context);

            // Добавляем тестовые товары
            //var products = new Product[]
            //{
            //    new Product {
            //        Name = "Сухой корм для собак Premium",
            //        Description = "Высококачественный сухой корм для взрослых собак",
            //        Price = 2500.00m,
            //        StockQuantity = 50,
            //        CategoryID = categories[0].CategoryID,
            //        AnimalType = "Собака",
            //        Brand = "PremiumPet"
            //    },
            //    new Product {
            //        Name = "Игрушка-мяч для кошек",
            //        Description = "Прочная игрушка с кошачьей мятой",
            //        Price = 350.00m,
            //        StockQuantity = 100,
            //        CategoryID = categories[1].CategoryID,
            //        AnimalType = "Кошка",
            //        Brand = "CatFun"
            //    },
            //    new Product {
            //        Name = "Ошейник для собак",
            //        Description = "Нейлоновый ошейник с регулировкой",
            //        Price = 890.00m,
            //        StockQuantity = 30,
            //        CategoryID = categories[2].CategoryID,
            //        AnimalType = "Собака",
            //        Brand = "DogGear"
            //    },
            //    new Product {
            //        Name = "Корм для попугаев",
            //        Description = "Сбалансированный корм для волнистых попугаев",
            //        Price = 450.00m,
            //        StockQuantity = 25,
            //        CategoryID = categories[0].CategoryID,
            //        AnimalType = "Птица",
            //        Brand = "BirdFood"
            //    },
            //    new Product {
            //        Name = "Домик для хомяка",
            //        Description = "Пластиковый домик с тоннелями",
            //        Price = 1200.00m,
            //        StockQuantity = 15,
            //        CategoryID = categories[2].CategoryID,
            //        AnimalType = "Грызун",
            //        Brand = "RodentHome"
            //    }
            //};

            //foreach (var p in products)
            //{
            //    context.Products.Add(p);
            //}
            //context.SaveChanges();
            
        }
        private static void CreatePromoCodesTable(PetShopDbContext context)
        {
            try
            {
                context.Database.ExecuteSqlRaw(@"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PromoCodes')
                    BEGIN
                        CREATE TABLE PromoCodes (
                            Id INT PRIMARY KEY IDENTITY(1,1),
                            Code NVARCHAR(50) NOT NULL UNIQUE,
                            DiscountPercent DECIMAL(5,2) NOT NULL,
                            IsActive BIT NOT NULL DEFAULT 1,
                            CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                        );
                        
                        INSERT INTO PromoCodes (Code, DiscountPercent, IsActive)
                        VALUES ('ZOOSTORE15', 15, 1);
                    END
                ");
            }
            catch (Exception ex)
            {
                // Логируем ошибку, но не прерываем выполнение
                Console.WriteLine($"Ошибка при создании таблицы PromoCodes: {ex.Message}");
            }
        }

        /// <summary>
        /// Проверяет существование администратора в базе данных и добавляет его, если отсутствует
        /// </summary>
        public static void EnsureAdminExists(PetShopDbContext context)
        {
            // Проверяем, существует ли уже администратор с таким email
            if (!context.Users.Any(u => u.Email == "admin@petshop.ru"))
            {
                var adminUser = new User
                {
                    FullName = "Администратор",
                    Email = "admin@petshop.ru",
                    Phone = "+79999999999",
                    Password = BCrypt.Net.BCrypt.HashPassword("admin123", workFactor: 12),
                    Address = "Административный адрес",
                    IsAdmin = true
                };

                context.Users.Add(adminUser);
                context.SaveChanges();

                // Опционально: вывод в консоль для отладки
                Console.WriteLine("Администратор успешно добавлен в базу данных");
            }
            else
            {
                // Опционально: администратор уже существует
                Console.WriteLine("Администратор уже существует в базе данных");
            }
        }
    }
}