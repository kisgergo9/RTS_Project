public interface IResourceWallet
{
    int GetAmount(ResourceType resource);
    bool TrySpend(ResourceType resource, int amount);
    void Add(ResourceType resource, int amount);
}
