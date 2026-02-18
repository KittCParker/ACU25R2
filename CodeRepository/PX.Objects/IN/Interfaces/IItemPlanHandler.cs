using System;
using PX.Data;
using PX.Common;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.Abstraction;

namespace PX.Objects.IN
{
	public interface IItemPlanHandler<TItemType>
		where TItemType : class, IItemPlanMaster, IBqlTable, new()
	{
		AvailabilitySigns GetAvailabilitySigns<TNode>(TItemType data)
			where TNode : class, IQtyAllocatedBase, IBqlTable, new();

		IDisposable ReleaseModeScope();
	}

	public class AvailabilitySigns
	{
		public Sign SignQtyAvail { get; private set; }
		public Sign SignQtyHardAvail { get; private set; }
		public Sign SignQtyActual { get; private set; }

		public AvailabilitySigns()
		{
		}

		public AvailabilitySigns(decimal signQtyAvail, decimal signQtyHardAvail, decimal signQtyActual)
		{
			SignQtyAvail = Sign.Of(signQtyAvail);
			SignQtyHardAvail = Sign.Of(signQtyHardAvail);
			SignQtyActual = Sign.Of(signQtyActual);
		}
	}
}
