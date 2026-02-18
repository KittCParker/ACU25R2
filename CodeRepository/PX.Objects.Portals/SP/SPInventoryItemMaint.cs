using PX.Data;
using PX.Data.BQL.Fluent;
using PX.SP;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.IN;
using System;
using System.Collections;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;
using PX.Data.BQL;
using PX.Objects.AR;

namespace PX.Objects.Portals
{
#nullable disable
	public class SPInventoryItemMaint : PXGraph<SPInventoryItemMaint, SPInventoryItem>
	{
		public SPInventoryItemMaint()
		{
			this.SPInventoryItem.AllowInsert = false;
			this.SPInventoryItem.AllowDelete = false;
		}

		public SelectFrom<SPInventoryItem>.View SPInventoryItem;
		

		#region SPInventoryItem events
		protected virtual IEnumerable sPInventoryItem()
		{
			return GetExtension<SPInventoryItemMaintExt>()?.FetchItems();
		}
		#endregion
		
	}
#nullable restore

	public class SPInventoryItemMaintExt : SPInventoryItemExt<SPInventoryItemMaint,SPInventoryItem>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
	}
}
