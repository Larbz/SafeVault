using SafeVault.Models;

namespace SafeVault.Services;

public interface IVaultService
{
    IEnumerable<SecretItem> GetItems(int userId, bool isAdmin);
    SecretItem? GetItem(int id, int userId, bool isAdmin);
    SecretItem AddItem(SecretItem item);
    bool DeleteItem(int id, int userId, bool isAdmin);
}

public class VaultService : IVaultService
{
    private readonly List<SecretItem> _items = new()
    {
        new SecretItem { Id = 1, Title = "Admin Note", Content = "Sensitive admin data", OwnerId = 1 },
        new SecretItem { Id = 2, Title = "User Note", Content = "User personal data", OwnerId = 2 }
    };
    private int _nextId = 3;

    public IEnumerable<SecretItem> GetItems(int userId, bool isAdmin) => 
        isAdmin ? _items : _items.Where(i => i.OwnerId == userId);

    public SecretItem? GetItem(int id, int userId, bool isAdmin) => 
        _items.FirstOrDefault(i => i.Id == id && (isAdmin || i.OwnerId == userId));

    public SecretItem AddItem(SecretItem item)
    {
        item.Id = _nextId++;
        _items.Add(item);
        return item;
    }

    public bool DeleteItem(int id, int userId, bool isAdmin)
    {
        var item = GetItem(id, userId, isAdmin);
        if (item == null) return false;
        _items.Remove(item);
        return true;
    }
}
