namespace GameApi.Models;

public sealed class TopupPackage
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Price { get; set; }
    public int Xu { get; set; }
    public int BonusXu { get; set; }
    public bool IsActive { get; set; }
}
