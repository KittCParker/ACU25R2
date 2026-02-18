using PX.Data;

namespace PX.Objects.IN.Attributes
{
	/// <summary>
	/// Special attribute for synchronization of the links to <see cref="INCostCenter"/> in dependent tables.
	/// Derived from <see cref="PXDBDefaultAttribute"/> but suppresses the FieldDefaulting logic,
	/// takes <see cref="CostCenter.FreeStock"/> as a default value.
	/// </summary>
	public class CostCenterDBDefaultAttribute : PXDBDefaultAttribute
	{
		public CostCenterDBDefaultAttribute()
			: base(typeof(INCostCenter.costCenterID))
		{
		}

		public override void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			e.NewValue = CostCenter.FreeStock;
			e.Cancel = true;
		}
	}
}
