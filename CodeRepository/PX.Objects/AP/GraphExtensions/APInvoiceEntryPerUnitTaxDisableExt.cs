using PX.Objects.Extensions.PerUnitTax;

namespace PX.Objects.AP
{
	/// <summary>
	/// A per-unit tax graph extension for <see cref="APInvoiceEntry"/> which will forbid edit of per-unit taxes in UI.
	/// </summary>
	public class APInvoiceEntryPerUnitTaxDisableExt : PerUnitTaxDataEntryGraphExtension<APInvoiceEntry, APTaxTran>
	{
		public static bool IsActive() => IsActiveBase();
	}
}
