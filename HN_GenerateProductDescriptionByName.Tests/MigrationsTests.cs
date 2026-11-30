using HN_GenerateProductDescriptionByName.Server;
using Microsoft.EntityFrameworkCore;

namespace HN_GenerateProductDescriptionByName.Tests
{
    public class MigrationsTests
    {
        [Fact]
        public void MigrationsMatchTheModel()
        {
            // Подключения к БД нет: сравниваются только модель и снимок миграций.
            // При расхождении Migrate() на старте боевого режима завершится ошибкой.
            var options = new DbContextOptionsBuilder<CustomDbContext>().UseNpgsql("Host=unused").Options;
            using var context = new CustomDbContext(options);

            Assert.False(context.Database.HasPendingModelChanges());
        }
    }
}
