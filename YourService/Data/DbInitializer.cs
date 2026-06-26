using YourService.Models;

namespace YourService.Data
{
    public static class DbInitializer
    {
        public static void Initialize(ApplicationDbContext context)
        {
            context.Database.EnsureCreated();

            if (context.Users.Any()) return;

            var managerUser = new User
            {
                FullName = "Иванов Иван Иванович",
                Email = "manager@service.ru",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("manager123"),
                Role = Role.Manager
            };
            var masterUser1 = new User
            {
                FullName = "Петров Сергей Михайлович",
                Email = "master1@service.ru",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("master123"),
                Role = Role.Master
            };
            var masterUser2 = new User
            {
                FullName = "Сидоров Алексей Владимирович",
                Email = "master2@service.ru",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("master123"),
                Role = Role.Master
            };
            var clientUser1 = new User
            {
                FullName = "Козлов Дмитрий Александрович",
                Email = "client1@mail.ru",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("client123"),
                Role = Role.Client
            };
            var clientUser2 = new User
            {
                FullName = "Новикова Анна Сергеевна",
                Email = "client2@mail.ru",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("client123"),
                Role = Role.Client
            };

            context.Users.AddRange(managerUser, masterUser1, masterUser2, clientUser1, clientUser2);
            context.SaveChanges();

            var master1 = new Master { UserId = masterUser1.Id, Specialization = "Ноутбуки и ПК" };
            var master2 = new Master { UserId = masterUser2.Id, Specialization = "Смартфоны и планшеты" };
            var client1 = new Client { UserId = clientUser1.Id, Phone = "+7 (901) 234-56-78" };
            var client2 = new Client { UserId = clientUser2.Id, Phone = "+7 (902) 345-67-89" };

            context.Masters.AddRange(master1, master2);
            context.Clients.AddRange(client1, client2);
            context.SaveChanges();

            var order1 = new RepairOrder
            {
                ClientId = client1.Id,
                MasterId = master1.Id,
                DeviceModel = "Ноутбук Dell Inspiron 15",
                DeviceSerial = "SN-001-DELL",
                ProblemDescription = "Не включается, синий экран смерти",
                Status = RepairStatus.InProgress,
                CreatedAt = DateTime.Now.AddDays(-3),
                UpdatedAt = DateTime.Now.AddDays(-1)
            };
            var order2 = new RepairOrder
            {
                ClientId = client1.Id,
                MasterId = null,
                DeviceModel = "Принтер HP LaserJet Pro",
                DeviceSerial = "SN-002-HP",
                ProblemDescription = "Не печатает, мигает красный индикатор",
                Status = RepairStatus.New,
                CreatedAt = DateTime.Now.AddDays(-1),
                UpdatedAt = DateTime.Now.AddDays(-1)
            };
            var order3 = new RepairOrder
            {
                ClientId = client2.Id,
                MasterId = master2.Id,
                DeviceModel = "Samsung Galaxy S21",
                DeviceSerial = "SN-003-SAM",
                ProblemDescription = "Разбит экран, не реагирует на касания",
                Status = RepairStatus.WaitingParts,
                CreatedAt = DateTime.Now.AddDays(-5),
                UpdatedAt = DateTime.Now.AddDays(-2)
            };

            context.RepairOrders.AddRange(order1, order2, order3);
            context.SaveChanges();

            context.WorkEntries.AddRange(
                new WorkEntry { RepairOrderId = order1.Id, Description = "Диагностика системной платы", Price = 500, CreatedAt = DateTime.Now.AddDays(-2) },
                new WorkEntry { RepairOrderId = order1.Id, Description = "Замена оперативной памяти 8GB DDR4", Price = 4500, CreatedAt = DateTime.Now.AddDays(-1) },
                new WorkEntry { RepairOrderId = order3.Id, Description = "Диагностика дисплейного модуля", Price = 300, CreatedAt = DateTime.Now.AddDays(-4) }
            );
            context.SaveChanges();
        }
    }
}
