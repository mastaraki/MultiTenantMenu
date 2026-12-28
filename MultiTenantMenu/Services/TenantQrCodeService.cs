using QRCoder;

namespace MultiTenantMenu.Services;

public sealed class TenantQrCodeService : ITenantQrCodeService
{
    private readonly ITenantUrlBuilder _urlBuilder;

    public TenantQrCodeService(ITenantUrlBuilder urlBuilder)
    {
        _urlBuilder = urlBuilder;
    }

    public byte[] GeneratePng(MultiTenantMenu.Data.Entities.Tenant tenant)
    {
        if (tenant == null)
            throw new ArgumentNullException(nameof(tenant));

        var qrUrl = _urlBuilder.BuildQrUrl(tenant);

        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.Q);
        var qrCode = new PngByteQRCode(qrData);

        return qrCode.GetGraphic(10);
    }
}
