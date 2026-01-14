using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace FinanzasPersonal.Data
{
    public class FinanzasDbContextFactory : IDesignTimeDbContextFactory<FinanzasDbContext>
    {
        public FinanzasDbContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("settings.json")
                .Build();

            var connectionString = configuration.GetSection("Database")["ConnectionString"];

            var optionsBuilder = new DbContextOptionsBuilder<FinanzasDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new FinanzasDbContext(optionsBuilder.Options);
        }
    }
}
