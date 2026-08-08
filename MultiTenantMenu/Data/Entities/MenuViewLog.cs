using MultiTenantMenu.Data.Entities;

public class MenuViewLog
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public DateTime ViewedAt { get; set; }
    public string UserAgent { get; set; }
    public string IpAddress { get; set; }
    public bool FromQr { get; set; }

    //Relations
    public Tenant Tenant { get; set; }

}
