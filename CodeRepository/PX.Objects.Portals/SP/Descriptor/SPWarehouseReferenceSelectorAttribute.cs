using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using System;
using System.Collections;
using PX.Data.BQL;
using System.Linq;
using PX.Objects.Portals.SP.DAC;

namespace PX.Objects.Portals
{
	#region SPWarehouseReferenceSelectorAttribute
	/// <summary>
	/// Custom Selector Attribute created specifically for <see cref="SPPortalMaint"/>  screen.
	/// For the portal screens themselves use <see cref="SPVisibleWarehouseSelectorAttribute"/>
	/// </summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
	public sealed class SPWarehouseReferenceSelectorAttribute : PXCustomSelectorAttribute
	{
		public SPWarehouseReferenceSelectorAttribute() : base(typeof(INSite.siteID), new Type[] { typeof(INSite.siteCD), typeof(INSite.descr) })
		{
			Headers = new string[] { "Warehouse ID", "Description" };
			SubstituteKey = typeof(INSite.siteCD);
			DescriptionField = typeof(INSite.descr);
		}

		public IEnumerable GetRecords()
		{
			foreach (PXResult<SPWarehouseReference, INSite> site in SelectFrom<SPWarehouseReference>
				.InnerJoin<INSite>
					.On<SPWarehouseReference.siteID.IsEqual<INSite.siteID>>
				.Where<INSite.active.IsEqual<True>
					.And<INSite.siteID.IsNotEqual<SiteAttribute.transitSiteID>>
					.And<SPWarehouseReference.portalID.IsEqual<SPPortal.portalID.FromCurrent>>
					.And<Match<INSite, Current<AccessInfo.userName>>>>.View.Select(_Graph))
			{
				yield return (INSite)site;
			}
		}
	}

	#endregion

	#region SPVisibleWarehouseSelectorAttribute
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
	public sealed class SPVisibleWarehouseSelectorAttribute : PXSelectorAttribute
	{
		public SPVisibleWarehouseSelectorAttribute() : 
			base(typeof(SelectFrom<INSite>
				.LeftJoin<SPSiteStatus>
					.On<SPSiteStatus.siteID.IsEqual<INSite.siteID>
					.And<SPSiteStatus.inventoryID.IsEqual<SPInventoryItem.inventoryID.FromCurrent>>>
				.Where<INSite.siteID.IsInSubselect<
						SelectFrom<SPWarehouseReference>
						.Where<SPWarehouseReference.portalID.IsEqual<SPPortal.portalID.FromCurrent>>
						.SearchFor<SPWarehouseReference.siteID>>
					.Or<INSite.siteID.IsIn<
						SPPortal.defaultStockItemWareHouse.FromCurrent,
						SPPortal.defaultNonStockItemWareHouse.FromCurrent>>>
				.SearchFor<INSite.siteID>), new Type[] 
				{ typeof(INSite.siteCD), typeof(INSite.descr), typeof(SPSiteStatus.qtyAvail) })
		{
			//Headers = new string[] { "Warehouse ID", "Description" };
			SubstituteKey = typeof(INSite.siteCD);
			DescriptionField = typeof(INSite.descr);
		}
	}
	#endregion
}
