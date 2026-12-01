namespace PenaltyApp.Models;

public class Settings
{
    /// <summary>Пеня, % від вартості за кожен день прострочення.</summary>
    public decimal PenaltyPercent { get; set; } = 0.1m;

    /// <summary>Штраф, % від вартості частини, поставленої із запізненням понад поріг.</summary>
    public decimal FinePercent { get; set; } = 7m;

    /// <summary>Штраф нараховується, якщо днів прострочення БІЛЬШЕ за це число.</summary>
    public int FineThresholdDays { get; set; } = 30;
}

/// <summary>Одна фактична поставка, закрита накладною.</summary>
public class Part
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly? Date { get; set; }
    public decimal Qty { get; set; }
    public string Invoice { get; set; } = "";
    public DateOnly? InvoiceDate { get; set; }
}

/// <summary>Етап (частина) поставки за договором: своя дата, кількість і вартість; закривається накладними.</summary>
public class Stage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly? DueDate { get; set; }
    public decimal Qty { get; set; }
    public decimal Value { get; set; }
    public List<Part> Parts { get; set; } = new();

    public decimal Delivered => Parts.Sum(p => p.Qty);
    public decimal Remaining => Qty - Delivered;

    public static Stage CreateDefault() => new() { Parts = { new Part() } };
}

/// <summary>Поставка за договором до одного місця: один або кілька етапів.</summary>
public class Delivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Place { get; set; } = "";
    public string Unit { get; set; } = "кг";
    public List<Stage> Stages { get; set; } = new();

    public decimal TotalQty => Stages.Sum(s => s.Qty);
    public decimal TotalValue => Stages.Sum(s => s.Value);

    public static Delivery CreateDefault() => new() { Stages = { Stage.CreateDefault() } };
}

public class AppData
{
    public Settings Settings { get; set; } = new();
    public List<Delivery> Deliveries { get; set; } = new();

    public static AppData CreateDefault() => new() { Deliveries = { Delivery.CreateDefault() } };
}

public static class Units
{
    public static readonly string[] All =
        ["кг", "т", "г", "л", "м³", "шт", "уп.", "компл.", "м", "м²", "пог. м"];
}

/// <summary>Один розрахований рядок (одна накладна).</summary>
public record ResultRow(
    string Place,
    DateOnly Due,
    DateOnly Actual,
    decimal Qty,
    decimal Value,
    int Days,
    decimal Penalty,
    decimal Fine,
    bool OverThreshold,
    string Invoice = "",
    DateOnly? InvoiceDate = null,
    string Unit = "кг");
