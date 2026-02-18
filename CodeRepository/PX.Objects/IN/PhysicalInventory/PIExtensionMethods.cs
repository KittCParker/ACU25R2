using System;

namespace PX.Objects.IN.PhysicalInventory
{
	public static class PIExtensionMethods
	{
		public static decimal GetBookQty(this IStatus status)
		{
			//If client has not completed return with created shipment, then QtyActual may exeed QtyOnHand
			// and the cliend will face with PI Adjustment release problems
			return Math.Min((decimal)status.QtyActual, (decimal)status.QtyOnHand);
		}
	}
}
