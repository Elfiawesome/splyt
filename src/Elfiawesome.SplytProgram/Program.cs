using Elfiawesome.Splyt;

Guid PatrickId = Guid.NewGuid();
Guid ElfiyanId = Guid.NewGuid();
Guid WeiHaoId = Guid.NewGuid();
Guid RahmanId = Guid.NewGuid();

Project save = new()
{
	Name = "Johor Day Trip",
	BaseCurrency = "MYR",
	DefaultRates = [
		new("SGD", "MYR", 3.11m)
	],
	Persons = {
		[PatrickId] = new() { Name = "Patrick" },
		[ElfiyanId] = new() { Name = "Elfiyan" },
		[WeiHaoId] = new() { Name = "Wei_Hao" },
		[RahmanId] = new() { Name = "Rahman" }
	}
};


// Example of a receipt with service charge and tax and the total amount on receipt somehow having a rounding error
// In the end:
// Rahamn owes Wei Hao 11.9/3 MYR (10/3*10% for Service Charge, 10/3*7%, leftover being rounding & consolidation)
// Elfiyan owes Wei Hao 11.9/3 MYR (10/3*10% for Service Charge, 10/3*7%, leftover being rounding & consolidation)
// Wei hao paid himself 11.9/3 MYR (10/3*10% for Service Charge, 10/3*7%, leftover being rounding & consolidation)
var receipt1 = new Receipt()
{
	Title = "Ashes Brunit",
	Currency = "MYR",
	Items = [
		new ReceiptItem() {
			Description = "Macho Burger",
			PaidBy = [ new Split() { PersonId = WeiHaoId, Mode = Split.SplitMode.Full, Value = 10m} ],
			PaidFor = [
				new Split() { PersonId = RahmanId, Mode = Split.SplitMode.Even },
				new Split() { PersonId = WeiHaoId, Mode = Split.SplitMode.Even },
				new Split() { PersonId = ElfiyanId, Mode = Split.SplitMode.Even },
			],
		},
	],
	ServiceCharge = 10,
	TaxAmount = 7,
	TotalAmount = 11.9m,
};

save.Receipts.Add(receipt1);

// This should show the breakdown of everything
// Console.WriteLine(SplytService.GenerateReport(save));

decimal value1 = 1m / 3;
decimal value2 = 1m / 3;
decimal value3 = 1m / 3;
Console.WriteLine(value1+value2+value3);