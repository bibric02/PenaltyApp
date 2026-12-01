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

/// <summary>Накладна: фактична поставка певної кількості в певну дату.</summary>
public class Part
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly? Date { get; set; }
    public decimal Qty { get; set; }
    public string Invoice { get; set; } = "";
    public DateOnly? InvoiceDate { get; set; }
}

/// <summary>Етап поставки за заявкою: до якої дати, скільки і за якою ціною.</summary>
public class Stage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly? DueDate { get; set; }
    public decimal Qty { get; set; }

    /// <summary>Ціна за одиницю (за 1 кг, 1 т…).</summary>
    public decimal Price { get; set; }

    /// <summary>Вартість етапу: рахується як Qty × Price, але її можна виправити вручну.</summary>
    public decimal Value { get; set; }

    /// <summary>Вартість виправлена вручну — не перераховувати її при зміні кількості.</summary>
    public bool ValueEdited { get; set; }

    /// <summary>Вартість за калькулятором: кількість × ціна.</summary>
    public decimal CalcValue => Round2(Qty * Price);

    public void SetQty(decimal v)
    {
        Qty = v;
        if (!ValueEdited && Price > 0) Value = CalcValue;
    }

    public void SetPrice(decimal v)
    {
        Price = v;
        ValueEdited = false;
        Value = CalcValue;
    }

    public void SetValue(decimal v)
    {
        Value = v;
        ValueEdited = Price > 0 && v != CalcValue;
    }

    public void ResetValue()
    {
        ValueEdited = false;
        Value = CalcValue;
    }

    private static decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}

/// <summary>
/// Поставка за договором до одного місця. Етапи (що і коли мали поставити) і накладні
/// (що фактично поставили) вводяться окремо; накладні зараховуються в етапи по черзі.
/// </summary>
public class Delivery
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Place { get; set; } = "";
    public string Unit { get; set; } = "кг";
    public List<Stage> Stages { get; set; } = new();
    public List<Part> Invoices { get; set; } = new();

    public decimal TotalQty => Stages.Sum(s => s.Qty);
    public decimal TotalValue => Stages.Sum(s => s.Value);
    public decimal Delivered => Invoices.Sum(p => p.Qty);
    public decimal Remaining => TotalQty - Delivered;

    public static Delivery CreateDefault() => new() { Stages = { new Stage() }, Invoices = { new Part() } };
}

public class AppData
{
    /// <summary>Назва розрахунку (для списку збережених).</summary>
    public string Name { get; set; } = "";

    /// <summary>Під яким записом у списку збережених лежить цей розрахунок (null — ще не зберігався).</summary>
    public Guid? SaveId { get; set; }

    public Settings Settings { get; set; } = new();
    public List<Delivery> Deliveries { get; set; } = new();

    /// <summary>Нічого не заповнено — можна замінити без питань.</summary>
    public bool IsEmpty => Name == "" && Deliveries.All(d =>
        d.Place == "" &&
        d.Stages.All(s => s.DueDate is null && s.Qty == 0 && s.Value == 0) &&
        d.Invoices.All(p => p.Date is null && p.Qty == 0 && p.Invoice == "" && p.InvoiceDate is null));

    public static AppData CreateDefault() => new() { Deliveries = { Delivery.CreateDefault() } };
}

public static class Units
{
    public static readonly string[] All =
        ["кг", "т", "г", "л", "м³", "шт", "уп.", "компл.", "м", "м²", "пог. м"];
}

/// <summary>Один розрахований рядок: накладна (або її частина, що припала на один етап).</summary>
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
    string Unit = "кг",
    Guid InvoiceId = default);

/// <summary>Запис у списку збережених розрахунків.</summary>
public class SavedCalc
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public DateTime SavedAt { get; set; }
    public AppData Data { get; set; } = new();
}
