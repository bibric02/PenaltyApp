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

/// <summary>Одна фактична частина поставки.</summary>
public class Part
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly? Date { get; set; }
    public decimal Qty { get; set; }
    public string Invoice { get; set; } = "";
    public DateOnly? InvoiceDate { get; set; }
}

/// <summary>Поставка за заявкою: загальна кількість/вартість і фактичні частини.</summary>
public class Delivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Place { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public decimal TotalQty { get; set; }
    public decimal TotalValue { get; set; }
    public List<Part> Parts { get; set; } = new();

    public decimal Delivered => Parts.Sum(p => p.Qty);
    public decimal Remaining => TotalQty - Delivered;
}

public class AppData
{
    public Settings Settings { get; set; } = new();
    public List<Delivery> Deliveries { get; set; } = new();

    public static AppData CreateDefault()
    {
        var d = new Delivery();
        d.Parts.Add(new Part());
        return new AppData { Deliveries = { d } };
    }
}

/// <summary>Один розрахований рядок (одна частина поставки).</summary>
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
    DateOnly? InvoiceDate = null);
