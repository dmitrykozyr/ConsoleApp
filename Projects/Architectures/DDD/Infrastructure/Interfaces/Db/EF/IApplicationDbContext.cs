using Domain.Models.DB;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Interfaces.Db;

public interface IApplicationDbContext
{
    DbSet<Customer> Customers { get; set; }
}
