namespace ASMP.Application.Modules.Inventory.Dtos;

public sealed record InventoryExportFileDto(byte[] Content, string ContentType, string FileName);
