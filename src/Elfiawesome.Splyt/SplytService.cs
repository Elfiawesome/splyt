using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Elfiawesome.Splyt;

public class SplytService
{
	public static string GenerateReport(Project project)
	{
		var sb = new StringBuilder();
		sb.AppendLine("=========================================");
		sb.AppendLine($" SPLYT REPORT: {project.Name}");
		sb.AppendLine($" BASE CURRENCY: {project.BaseCurrency}");
		sb.AppendLine("=========================================");

		// Keeps track of the net balance of each person in the Base Currency.
		// Positive means they are owed money. Negative means they owe money.
		var balances = project.Persons.ToDictionary(p => p.Key, p => 0m);

		sb.AppendLine("\n--- RECEIPTS BREAKDOWN ---");
		foreach (var receipt in project.Receipts)
		{
			sb.AppendLine($"\nReceipt: {receipt.Title}");

			// Safety check: If NetAmount was left as 0, attempt to infer it from Full/Amount paid values
			foreach (var item in receipt.Items.Where(i => i.NetAmount == 0))
			{
				var hardCodedAmount = item.PaidBy.FirstOrDefault(p => p.Mode == Split.SplitMode.Full || p.Mode == Split.SplitMode.Amount);
				if (hardCodedAmount != null) item.NetAmount = hardCodedAmount.Value;
			}

			decimal subtotal = receipt.Subtotal;
			if (subtotal == 0 && receipt.Items.Count > 0)
			{
				// Absolute fallback to avoid divide by zero if items still have 0 NetAmount
				foreach (var item in receipt.Items) item.NetAmount = 1m;
				subtotal = receipt.Items.Count;
			}

			// Ratio elegantly absorbs tax, service charge, and rounding errors mathematically
			decimal receiptRatio = subtotal > 0 ? receipt.TotalAmount / subtotal : 0;

			// Handle Foreign Exchange
			decimal exchangeRate = 1m;
			if (receipt.Currency != project.BaseCurrency)
			{
				if (receipt.ExchangeRateOverride != null)
				{
					exchangeRate = receipt.ExchangeRateOverride.Rate;
				}
				else
				{
					var defaultRate = project.DefaultRates.FirstOrDefault(r => r.FromCurrency == receipt.Currency && r.ToCurrency == project.BaseCurrency);
					if (defaultRate != null) exchangeRate = defaultRate.Rate;
					else sb.AppendLine($"[!] Warning: No exchange rate found for {receipt.Currency} to {project.BaseCurrency}. Assuming 1:1.");
				}
			}

			sb.AppendLine($"Total Amount: {receipt.TotalAmount:F2} {receipt.Currency} (Subtotal: {subtotal:F2} {receipt.Currency})");
			if (exchangeRate != 1m) sb.AppendLine($"Exchange Rate applied: 1 {receipt.Currency} = {exchangeRate} {project.BaseCurrency}");

			foreach (var item in receipt.Items)
			{
				var itemPaid = CalculateSplits(item.PaidBy, item.NetAmount);
				var itemOwed = CalculateSplits(item.PaidFor, item.NetAmount);

				foreach (var paid in itemPaid)
				{
					decimal scaledPaid = paid.Value * receiptRatio;
					decimal convertedPaid = scaledPaid * exchangeRate;
					balances[paid.Key] += convertedPaid;
				}

				foreach (var owed in itemOwed)
				{
					decimal scaledOwed = owed.Value * receiptRatio;
					decimal convertedOwed = scaledOwed * exchangeRate;
					balances[owed.Key] -= convertedOwed;

					string personName = project.Persons.TryGetValue(owed.Key, out var person) ? person.Name : "Unknown";
					sb.AppendLine($"  - {personName} owes {scaledOwed:F2} {receipt.Currency} for '{item.Description}'");
				}
			}
		}

		sb.AppendLine("\n--- FINAL BALANCES ---");
		foreach (var kvp in balances)
		{
			string personName = project.Persons.TryGetValue(kvp.Key, out var person) ? person.Name : "Unknown";
			sb.AppendLine($"{personName}: {(kvp.Value > 0 ? "+" : "")}{kvp.Value:F2} {project.BaseCurrency}");
		}

		sb.AppendLine("\n--- SETTLEMENT INSTRUCTIONS ---");
		// Separate people into who owes money (Debtors) and who needs to be paid (Creditors)
		var debtors = balances.Where(b => b.Value < -0.01m).OrderBy(b => b.Value).ToList();
		var creditors = balances.Where(b => b.Value > 0.01m).OrderByDescending(b => b.Value).ToList();

		int dIndex = 0, cIndex = 0;
		bool hasSettlements = false;

		while (dIndex < debtors.Count && cIndex < creditors.Count)
		{
			var debtor = debtors[dIndex];
			var creditor = creditors[cIndex];

			// Settle as much as possible between the current debtor and creditor
			decimal amountToSettle = Math.Min(-debtor.Value, creditor.Value);

			if (amountToSettle > 0.00m)
			{
				string debtorName = project.Persons.TryGetValue(debtor.Key, out var p1) ? p1.Name : "Unknown";
				string creditorName = project.Persons.TryGetValue(creditor.Key, out var p2) ? p2.Name : "Unknown";
				sb.AppendLine($"{debtorName} pays {creditorName} {amountToSettle:F2} {project.BaseCurrency}");
				hasSettlements = true;
			}

			debtors[dIndex] = new KeyValuePair<Guid, decimal>(debtor.Key, debtor.Value + amountToSettle);
			creditors[cIndex] = new KeyValuePair<Guid, decimal>(creditor.Key, creditor.Value - amountToSettle);

			// Move pointers if settled up
			if (debtors[dIndex].Value >= -0.01m) dIndex++;
			if (creditors[cIndex].Value <= 0.01m) cIndex++;
		}

		if (!hasSettlements) sb.AppendLine("Everyone is settled up! No payments needed.");

		return sb.ToString();
	}

	/// <summary>
	/// Processes a list of splits (PaidBy or PaidFor) and figures out how much each person is responsible for.
	/// Prioritizes Absolute/Percentage/Full splits, then distributes whatever is remaining equally amongst "Even" splits.
	/// </summary>
	private static Dictionary<Guid, decimal> CalculateSplits(List<Split> splits, decimal totalAmount)
	{
		var result = new Dictionary<Guid, decimal>();
		decimal remaining = totalAmount;

		// Phase 1: Explicit Amounts & Percentages & Full
		foreach (var split in splits.Where(s => s.Mode != Split.SplitMode.Even))
		{
			decimal amount = 0;
			if (split.Mode == Split.SplitMode.Amount) amount = split.Value;
			else if (split.Mode == Split.SplitMode.Percentage) amount = totalAmount * (split.Value / 100m);
			else if (split.Mode == Split.SplitMode.Full) amount = totalAmount;

			result[split.PersonId] = result.GetValueOrDefault(split.PersonId) + amount;
			remaining -= amount;
		}

		// Phase 2: Distribute the rest evenly
		var evenSplits = splits.Where(s => s.Mode == Split.SplitMode.Even).ToList();
		if (evenSplits.Count > 0)
		{
			decimal evenAmount = remaining / evenSplits.Count;
			foreach (var split in evenSplits)
			{
				result[split.PersonId] = result.GetValueOrDefault(split.PersonId) + evenAmount;
			}
		}

		return result;
	}
}