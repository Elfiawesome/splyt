namespace Elfiawesome.Splyt;

// Project State
public class Project
{
	/// <summary>Project Name</summary>
	public string Name { get; set; } = "";

	/// <summary>Default Currency when adding new receipts</summary>
	public string BaseCurrency { get; set; } = "USD";

	/// <summary>Default Rates used when doing final calculations</summary>
	public List<CurrencyRate> DefaultRates { get; set; } = [];

	/// <summary>Map of people in this project</summary>
	public Dictionary<Guid, Person> Persons { get; set; } = [];

	/// <summary>All receipts</summary>
	public List<Receipt> Receipts { get; set; } = [];
}

public class Person
{
	public Guid Id { get; set; } = Guid.NewGuid();
	public string Name { get; set; } = "";
}

public class Receipt
{
	public Guid Id { get; set; } = Guid.NewGuid();
	/// <summary>Title (eg. Macdonald Shop)</summary>
	public string Title { get; set; } = "";
	/// <summary>Additional information (eg. Ate food with friends...)</summary>
	public string Description { get; set; } = "";
	/// <summary>Date when purchased</summary>
	public DateTime Date { get; set; }
	/// <summary>Currency to be used for conversion later</summary>
	public string Currency { get; set; } = "USD";
	/// <summary>Overridable conversion</summary>
	public CurrencyRate? ExchangeRateOverride { get; set; }

	/// <summary>Total calculated by each item</summary>
	public decimal Subtotal => Items.Sum(i => i.NetAmount);

	/// <summary>GST or Tax in percentage (eg. 8 for 8%)</summary>
	public decimal TaxAmount { get; set; } = 0; // eg. 20
	/// <summary>Service Charge in percentage (eg. 10 for 20%)</summary>
	public decimal ServiceCharge { get; set; } = 0; // in percentage eg. 10

	/// <summary>The authoratative amount in the receipt. Can be different from subtotal. Will be used with proportionately to get the amount per person</summary>
	public decimal TotalAmount { get; set; }

	public List<FilePointer> SupportingDocs { get; set; } = [];
	public List<ReceiptItem> Items { get; set; } = [];
}

public class ReceiptItem
{
	public Guid Id { get; set; } = Guid.NewGuid();

	/// <summary>Item description eg. Macdonald Big Mac</summary>
	public string Description { get; set; } = "";

	/// <summary>Raw item amount as per receipt item. If PaidBy or PaidFor uses Amount or Percentage, the amount must match or be 100%, or else, it is invalid</summary>
	public decimal NetAmount { get; set; }

	/// <summary>The amount paid. Typically by one person per receipt</summary>
	public List<Split> PaidBy { get; set; } = [];
	/// <summary>The amount paid for. Can be for multiple people</summary>
	public List<Split> PaidFor { get; set; } = [];
}

public class Split
{
	public Guid PersonId { get; set; }
	public SplitMode Mode { get; set; }
	public decimal Value { get; set; } // absolute amount if Mode == Amount, percentage (0-100) if Percentage. Unused if Even.

	public enum SplitMode { Amount, Percentage, Even, Full }
}

public record class CurrencyRate(string FromCurrency, string ToCurrency, decimal Rate);

// Relative file path
public record class FilePointer(string Path);