using AutoMapper;
using EMall.Core.Exceptions;
using EMall.Core.ServiceModels;
using EMall.Core.Services;
using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces;

namespace EMall.Tests;

[TestFixture]
public sealed class CartServiceTests
{
    private RecordingCartRepository _repository = null!;
    private CartService _service = null!;
    private IMapper _mapper = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new RecordingCartRepository();
        _mapper = TestMapper.Create();
        _service = new CartService(_repository, _mapper);
    }

    [Test]
    public async Task GetAllAsync_MapsItemsForTheRequestedOwner()
    {
        _repository.Items =
        [
            new CartItem
            {
                Id = 7,
                OwnerId = "customer-1",
                ProductId = 12,
                Quantity = 3,
                Product = new Product { ProductId = 12, ProductName = "Keyboard", Price = 49.5, StockQuantity = 8 }
            }
        ];

        var items = (await _service.GetAllAsync("customer-1")).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastOwnerId, Is.EqualTo("customer-1"));
            Assert.That(items, Has.Count.EqualTo(1));
            Assert.That(items[0].ProductId, Is.EqualTo(12));
            Assert.That(items[0].Quantity, Is.EqualTo(3));
            Assert.That(items[0].Product?.ProductName, Is.EqualTo("Keyboard"));
            Assert.That(items[0].Product?.StockQuantity, Is.EqualTo(8));
        });
    }

    [Test]
    public void GetAllAsync_NullOwner_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.GetAllAsync(null!));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void AddAsync_InvalidProductId_ThrowsAndDoesNotCallRepository(int productId)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.AddAsync("owner", productId, 1));
        Assert.That(_repository.AddCalls, Is.Zero);
    }

    [TestCase(0)]
    [TestCase(101)]
    public void AddAsync_InvalidQuantity_ThrowsAndDoesNotCallRepository(int quantity)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.AddAsync("owner", 1, quantity));
        Assert.That(_repository.AddCalls, Is.Zero);
    }

    [TestCase(1)]
    [TestCase(100)]
    public async Task AddAsync_BoundaryQuantity_IsForwarded(int quantity)
    {
        await _service.AddAsync("owner", 5, quantity);

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastOwnerId, Is.EqualTo("owner"));
            Assert.That(_repository.LastProductId, Is.EqualTo(5));
            Assert.That(_repository.LastQuantity, Is.EqualTo(quantity));
            Assert.That(_repository.AddCalls, Is.EqualTo(1));
        });
    }

    [Test]
    public void AddAsync_NullOwner_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.AddAsync(null!, 1, 1));
    }

    [Test]
    public void RemoveAsync_InvalidArguments_AreRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.ThrowsAsync<ServiceException>(() => _service.RemoveAsync(null!, 1));
            Assert.ThrowsAsync<ServiceException>(() => _service.RemoveAsync("owner", 0));
        });
        Assert.That(_repository.RemoveCalls, Is.Zero);
    }

    [Test]
    public async Task RemoveAsync_ValidArguments_AreForwarded()
    {
        await _service.RemoveAsync("owner", 8);

        Assert.That(_repository.LastProductId, Is.EqualTo(8));
        Assert.That(_repository.RemoveCalls, Is.EqualTo(1));
    }

    [Test]
    public void UpdateQuantityAsync_InvalidArguments_AreRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.ThrowsAsync<ServiceException>(() => _service.UpdateQuantityAsync(null!, 1, 2));
            Assert.ThrowsAsync<ServiceException>(() => _service.UpdateQuantityAsync("owner", 0, 2));
            Assert.ThrowsAsync<ServiceException>(() => _service.UpdateQuantityAsync("owner", 1, 0));
            Assert.ThrowsAsync<ServiceException>(() => _service.UpdateQuantityAsync("owner", 1, 101));
        });
        Assert.That(_repository.UpdateCalls, Is.Zero);
    }

    [Test]
    public async Task UpdateQuantityAsync_ValidArguments_AreForwarded()
    {
        await _service.UpdateQuantityAsync("owner", 3, 100);

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastProductId, Is.EqualTo(3));
            Assert.That(_repository.LastQuantity, Is.EqualTo(100));
            Assert.That(_repository.UpdateCalls, Is.EqualTo(1));
        });
    }

    [Test]
    public void ClearAsync_NullOwner_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.ClearAsync(null!));
        Assert.That(_repository.ClearCalls, Is.Zero);
    }

    [Test]
    public async Task ClearAsync_ValidOwner_IsForwarded()
    {
        await _service.ClearAsync("owner");

        Assert.That(_repository.LastOwnerId, Is.EqualTo("owner"));
        Assert.That(_repository.ClearCalls, Is.EqualTo(1));
    }

    [Test]
    public void MergeAsync_NullOwners_AreRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.ThrowsAsync<ServiceException>(() => _service.MergeAsync(null!, "user"));
            Assert.ThrowsAsync<ServiceException>(() => _service.MergeAsync("guest", null!));
        });
        Assert.That(_repository.MergeCalls, Is.Zero);
    }

    [Test]
    public async Task MergeAsync_ValidOwners_AreForwarded()
    {
        await _service.MergeAsync("guest", "user");

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastGuestId, Is.EqualTo("guest"));
            Assert.That(_repository.LastUserId, Is.EqualTo("user"));
            Assert.That(_repository.MergeCalls, Is.EqualTo(1));
        });
    }

    private sealed class RecordingCartRepository : ICartRepository
    {
        public IEnumerable<CartItem> Items { get; set; } = [];
        public string? LastOwnerId { get; private set; }
        public string? LastGuestId { get; private set; }
        public string? LastUserId { get; private set; }
        public int LastProductId { get; private set; }
        public int LastQuantity { get; private set; }
        public int AddCalls { get; private set; }
        public bool AddResult { get; set; } = true;
        public bool UpdateResult { get; set; } = true;
        public int RemoveCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int ClearCalls { get; private set; }
        public int MergeCalls { get; private set; }

        public Task<IEnumerable<CartItem>> GetAllAsync(string ownerId)
        {
            LastOwnerId = ownerId;
            return Task.FromResult(Items);
        }

        public Task<bool> AddAsync(string ownerId, int productId, int quantity)
        {
            LastOwnerId = ownerId;
            LastProductId = productId;
            LastQuantity = quantity;
            AddCalls++;
            return Task.FromResult(AddResult);
        }

        public Task RemoveAsync(string ownerId, int productId)
        {
            LastOwnerId = ownerId;
            LastProductId = productId;
            RemoveCalls++;
            return Task.CompletedTask;
        }

        public Task<bool> UpdateQuantityAsync(string ownerId, int productId, int quantity)
        {
            LastOwnerId = ownerId;
            LastProductId = productId;
            LastQuantity = quantity;
            UpdateCalls++;
            return Task.FromResult(UpdateResult);
        }

        public Task ClearAsync(string ownerId)
        {
            LastOwnerId = ownerId;
            ClearCalls++;
            return Task.CompletedTask;
        }

        public Task MergeAsync(string guestId, string loggedInUserId)
        {
            LastGuestId = guestId;
            LastUserId = loggedInUserId;
            MergeCalls++;
            return Task.CompletedTask;
        }
    }
}
