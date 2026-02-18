#nullable enable

using System;

using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;

namespace PX.Objects.PM
{
	public class POOrderEntryProjectExternalTax : PXGraphExtension<POOrderEntryExternalTax, POOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>()
			&& PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>()
			&& new ProjectSettingsManager().CalculateProjectSpecificTaxes;

		/// Overrides <seealso cref="POOrderEntryExternalTax.GetToAddress(POOrder, POLine)"/>
		[PXOverride]
		public IAddressLocation? GetToAddress(POOrder? order, POLine? line,
			Func<POOrder?, POLine?, IAddressLocation?> base_GetToAddress)
		{
			if (line == null || order?.ProjectID == null || order.ProjectID == ProjectDefaultAttribute.NonProject())
				return base_GetToAddress(order, line);

			if (order.OrderType != POOrderType.RegularOrder || order.ShipAddressID == null)
				return base_GetToAddress(order, line);

			var address = POShipAddress.PK.Find(Base, order.ShipAddressID);
			return address ?? base_GetToAddress(order, line);
		}
	}
}
