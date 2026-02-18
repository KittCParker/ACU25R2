#nullable enable
using PX.Commerce.Core.API;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality to compare instances of the type <see cref="BankTransaction"/> for equality.
/// </summary>
public class BankTransactionEqualityComparer : IEqualityComparer<BankTransaction>
{
	/// <inheritdoc/>
	public bool Equals(BankTransaction bankTransactionCurrent, BankTransaction bankTransactionToCompare)
	{
		return bankTransactionCurrent.ExtRefNbr?.Value == bankTransactionToCompare.ExtRefNbr?.Value
			&& bankTransactionCurrent.PayeePayer?.Value == bankTransactionToCompare.PayeePayer?.Value
			&& bankTransactionCurrent.TranDesc?.Value == bankTransactionToCompare.TranDesc?.Value;
	}

	/// <inheritdoc/>
	public int GetHashCode(BankTransaction bankTransaction)
	{
		return HashCode.Combine(
			bankTransaction.ExtRefNbr?.Value,
			bankTransaction.PayeePayer?.Value,
			bankTransaction.TranDesc?.Value);
	}
}
