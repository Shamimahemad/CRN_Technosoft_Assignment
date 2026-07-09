using System.Collections.Generic;
using System.Threading.Tasks;
using Domain.Entities;

namespace Application.Interfaces;

public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> GetPagedAsync(int pageNumber, int pageSize);
    Task AddAsync(T entity);
    void Update(T entity);
    void Delete(T entity);
    Task<int> CountAsync();
}

public interface IProductRepository : IGenericRepository<Product>
{
    Task<Product?> GetProductWithItemsAsync(int id);
    Task<bool> ExistsAsync(string productName);
}

public interface IItemRepository : IGenericRepository<Item>
{
    Task<IEnumerable<Item>> GetItemsByProductIdAsync(int productId);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByUserWithRefreshTokensAsync(string username);
    Task<User?> GetUserByRefreshTokenAsync(string token);
    Task AddAsync(User user);
    void Update(User user);
}
