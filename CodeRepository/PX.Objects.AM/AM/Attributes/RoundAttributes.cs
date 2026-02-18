using System;
using PX.Data;

namespace PX.Objects.AM.Attributes
{
	#region RoundUnboundDefaultAttribute
	/// <summary>
	/// Does the same as PXUnboundDefaultAttribute, but calls RaiseFieldUpdating always to trigger the rounding mechanism from PXDecimal inherited attributes.
	/// </summary>
	public class RoundUnboundDefaultAttribute : PXUnboundDefaultAttribute
	{
		public RoundUnboundDefaultAttribute(TypeCode converter, string constant, Type sourceType)
			: base(converter, constant, sourceType)
		{
			_PersistingCheck = PXPersistingCheck.Nothing;
		}

		public override void RowSelecting(PXCache sender, PXRowSelectingEventArgs e)
		{
			if (e.Row != null)
			{
				bool res = sender.RaiseFieldDefaulting(_FieldName, e.Row, out object val);
				sender.RaiseFieldUpdating(_FieldName, e.Row, ref val);
				sender.SetValue(e.Row, _FieldOrdinal, val);
			}
		}

	}
	#endregion

}
