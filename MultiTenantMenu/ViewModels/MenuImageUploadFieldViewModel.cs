namespace MultiTenantMenu.ViewModels;

public sealed class MenuImageUploadFieldViewModel
{
    public string InputId { get; init; } = "menu-image";
    public string InputName { get; init; } = "ImageFile";
    public string Label { get; init; } = "تصویر";
    public string? CurrentImageUrl { get; init; }
    public string? RemoveInputName { get; init; }
    public int MinimumTargetKilobytes { get; init; } = 10;
    public int MaximumTargetKilobytes { get; init; } = 15;
    public int PreferredTargetKilobytes { get; init; } = 15;
}
