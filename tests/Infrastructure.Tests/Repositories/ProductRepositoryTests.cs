using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Infrastructure.Data;
using Infrastructure.Data.Repositories;
using Domain.Entities;
using Application.Interfaces;
using Moq;

namespace Infrastructure.Tests.Repositories;

public class ProductRepositoryTests
{
    private async Task<ApplicationDbContext> GetDbContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: System.Guid.NewGuid().ToString())
            .Options;

        var mockCurrentUserService = new Mock<ICurrentUserService>();
        mockCurrentUserService.Setup(c => c.Username).Returns("TestUser");

        var mockDateTime = new Mock<IDateTime>();
        mockDateTime.Setup(d => d.UtcNow).Returns(System.DateTime.UtcNow);

        var context = new ApplicationDbContext(options, mockCurrentUserService.Object, mockDateTime.Object);
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    [Fact]
    public async Task AddAsync_SavesProductToDatabase()
    {
        // Arrange
        using var context = await GetDbContextAsync();
        var repository = new ProductRepository(context);
        var product = new Product { ProductName = "Test Product" };

        // Act
        await repository.AddAsync(product);
        await context.SaveChangesAsync();

        // Assert
        var dbProduct = await context.Products.FirstOrDefaultAsync(p => p.ProductName == "Test Product");
        Assert.NotNull(dbProduct);
        Assert.Equal("Test Product", dbProduct.ProductName);
    }
}
