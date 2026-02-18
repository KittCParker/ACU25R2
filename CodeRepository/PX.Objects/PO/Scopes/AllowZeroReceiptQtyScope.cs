using PX.Common;
using System;

namespace PX.Objects.PO.Scopes
{
	[PXInternalUseOnly]
	public class AllowZeroReceiptQtyScope : IDisposable
	{
		private readonly static string scopeKeyPrefix = "AllowZeroReceiptQtyScope";
		private readonly string receiptKey;
		private static string GetKeyForReceipt(POReceipt receipt) => $"{receipt.ReceiptNbr}.{receipt.ReceiptType}";
		public AllowZeroReceiptQtyScope(POReceipt receipt)
		{
			receiptKey = GetKeyForReceipt(receipt);
			PXContext.SetSlot($"{scopeKeyPrefix}.{receiptKey}", true);
		}
		void IDisposable.Dispose()
		{
			PXContext.SetSlot($"{scopeKeyPrefix}.{receiptKey}", false);
		}
		public static bool IsActive(POReceipt receipt)
			=> PXContext.GetSlot<bool>($"{scopeKeyPrefix}.{GetKeyForReceipt(receipt)}");
	}
}
