using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Objects.SO
{
	/// <summary>
	/// This PXDBQuantityWithOrigQtyAttribute is introduced to resolve
	/// potential rounding issues that may occur due to double unit conversions
	/// like from base UOM -> line UOM -> base UOM.
	/// 
	/// For example consider following chain of conversions
	/// BaseShippedQty(baseOrigQty) => ShippedQty(origQty) => UnbilledQty(qty) => BaseUnbilledQty(baseQty)
	/// </summary>
	public class PXDBQuantityWithOrigQtyAttribute : PXDBQuantityAttribute
	{
		private Type _origQtyField;
		private Type _baseOrigQtyField;

		public PXDBQuantityWithOrigQtyAttribute(Type uomField,
												Type baseQtyField,
												Type origQtyField,
												Type baseOrigQtyField) : base(uomField, baseQtyField)
		{
			_origQtyField = origQtyField ?? throw new ArgumentException(nameof(origQtyField));
			_baseOrigQtyField = baseOrigQtyField ?? throw new ArgumentException(nameof(baseOrigQtyField));
		}

		protected override decimal? CalcResultValue(PXCache sender, QtyConversionArgs e)
		{
			object origQty = sender.GetValue(e.Row, _origQtyField.Name);
			object baseOrigQty = sender.GetValue(e.Row, _baseOrigQtyField.Name);
			object qty = e.NewValue;

			if (Equals(qty, origQty))
				return (decimal?)baseOrigQty;
			else
				return base.CalcResultValue(sender, e);
		}
	}
}
