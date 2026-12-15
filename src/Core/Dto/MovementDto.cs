namespace Core.Dto;

public record MovementDto(string Sku, int Quantity, string Type); // Type: "IN" або "OUT"
