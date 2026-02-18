using PX.Objects.Extensions.PerUnitTax;

namespace PX.Objects.PO
{
	/// <summary>
	/// A per-unit tax graph extension for <see cref="POOrderEntry"/> which will forbid edit of per-unit taxes in UI.
	/// </summary>
	public class PerUnitTaxDisableExt : PerUnitTaxDataEntryGraphExtension<POOrderEntry, POTaxTran>
	{
		public static bool IsActive() => IsActiveBase();
	}
}
