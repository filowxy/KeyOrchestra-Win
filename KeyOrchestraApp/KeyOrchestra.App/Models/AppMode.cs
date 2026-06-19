namespace KeyOrchestra.App.Models;

public class AppMode
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "New Mode";
    public List<KeyBinding> Bindings { get; set; } = new();

    public AppMode Clone()
    {
        return new AppMode
        {
            Id = Id,
            Name = Name,
            Bindings = Bindings.Select(b => b.Clone()).ToList()
        };
    }
}