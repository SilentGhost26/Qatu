using Qatu.Domain.Entities;

namespace qatu.tests.unit.domain.entities;

public class CartTests
{
    private static readonly Guid ProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void AddProduct_WithinStock_AddsOneItemWithoutReservingStock(int quantity)
    {
        var cart = new Cart();
        var product = CreateProduct(ProductId);

        var added = cart.AddProduct(product, quantity);

        Assert.Same(added, Assert.Single(cart.Items));
        Assert.Same(cart, added.Cart);
        Assert.Same(product, added.Product);
        Assert.Equal(ProductId, added.ProductId);
        Assert.Equal(quantity, added.Quantity);
        Assert.Equal(5, product.InStock);
    }

    [Fact]
    public void AddProduct_AlreadyInCart_IncreasesTheExistingItemWithoutDuplicatingIt()
    {
        var cart = CreateCartWithItem();
        var existing = Assert.Single(cart.Items);

        var added = cart.AddProduct(existing.Product, 3);

        Assert.Same(existing, added);
        Assert.Same(existing, Assert.Single(cart.Items));
        Assert.Equal(5, existing.Quantity);
        Assert.Equal(5, existing.Product.InStock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(6)]
    public void AddProduct_InvalidQuantity_DoesNotAddAnItem(int quantity)
    {
        var cart = new Cart();
        var product = CreateProduct(ProductId);

        Assert.Throws<ArgumentOutOfRangeException>(() => cart.AddProduct(product, quantity));

        Assert.Empty(cart.Items);
        Assert.Equal(5, product.InStock);
    }

    [Fact]
    public void AddProduct_AccumulatedQuantityExceedsStock_LeavesTheExistingItemUnchanged()
    {
        var cart = CreateCartWithItem();
        var existing = Assert.Single(cart.Items);

        Assert.Throws<ArgumentOutOfRangeException>(() => cart.AddProduct(existing.Product, 4));

        Assert.Same(existing, Assert.Single(cart.Items));
        Assert.Equal(2, existing.Quantity);
        Assert.Equal(5, existing.Product.InStock);
    }

    [Fact]
    public void AddProduct_AnotherProduct_KeepsBothQuantitiesIndependent()
    {
        var cart = CreateCartWithItem();
        var original = Assert.Single(cart.Items);

        var added = cart.AddProduct(CreateProduct(OtherProductId), 3);

        Assert.Equal(2, cart.Items.Count);
        Assert.Contains(original, cart.Items);
        Assert.Equal(2, original.Quantity);
        Assert.Equal(3, added.Quantity);
        Assert.Equal(OtherProductId, added.ProductId);
    }

    [Fact]
    public void RemoveProduct_ExistingItem_RemovesOnlyTheRequestedProduct()
    {
        var cart = CreateCartWithItem();
        var removedItem = Assert.Single(cart.Items);
        var retained = new CartItem { ProductId = OtherProductId, Product = CreateProduct(OtherProductId), Quantity = 3 };
        cart.Items.Add(retained);

        var removed = cart.RemoveProduct(ProductId);

        Assert.Same(removedItem, removed);
        Assert.Same(retained, Assert.Single(cart.Items));
        Assert.Equal(3, retained.Quantity);
        Assert.Equal(5, removedItem.Product.InStock);
    }

    [Fact]
    public void RemoveProduct_MissingItem_LeavesTheCartUnchanged()
    {
        var cart = CreateCartWithItem();
        var existing = Assert.Single(cart.Items);

        var removed = cart.RemoveProduct(OtherProductId);

        Assert.Null(removed);
        Assert.Same(existing, Assert.Single(cart.Items));
        Assert.Equal(2, existing.Quantity);
    }

    [Fact]
    public void CalculateTotal_AfterRemovingAnItem_ExcludesItsAmount()
    {
        var cart = CreateCartWithItem();
        cart.Items.Add(new CartItem { ProductId = OtherProductId, Product = CreateProduct(OtherProductId), Quantity = 3 });

        cart.RemoveProduct(ProductId);

        Assert.Equal(37.50m, cart.CalculateTotal());
    }

    private static Cart CreateCartWithItem()
    {
        var cart = new Cart();
        cart.Items.Add(new CartItem { Cart = cart, ProductId = ProductId, Product = CreateProduct(ProductId), Quantity = 2 });
        return cart;
    }

    private static Product CreateProduct(Guid id)
    {
        return new Product { Id = id, ProductCode = "QAT-001", ProductName = "Tea",
            Description = "Tea box", InStock = 5, CostPrice = 10m, MarkupPercentage = 25m };
    }
}
