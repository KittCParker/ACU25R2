using PX.Data;
using PX.Objects.Common.Exceptions;
using PX.Objects.CS;

namespace PX.Objects.IN.InventoryRelease.Accumulators.CostStatuses.Abstraction
{
	public class CostSiteIDAttribute : PXForeignSelectorAttribute
	{
		public CostSiteIDAttribute()
			: base(typeof(INTran.locationID))
		{ }

		protected override object GetValueExt(PXCache cache, object row)
		{
			int? costSiteID = (int?)cache.GetValue(row, _FieldOrdinal);

			string result = string.Empty;

			INLocation loc = INLocation.PK.Find(cache.Graph, costSiteID);
			INSite site;
			if (loc == null)
			{
				loc = PXSelectReadonly<INLocation, Where<INLocation.siteID, Equal<Required<INLocation.siteID>>>>.SelectWindowed(cache.Graph, 0, 1, costSiteID);
				if (loc == null)
				{
					var insetup = (INSetup)PXSetup<INSetup>.SelectWindowed(cache.Graph, 0, 1);
					if (insetup.TransitSiteID == costSiteID)
					{
						site = INSite.PK.Find(cache.Graph, costSiteID);
						return site.SiteCD;
					}

					var costCenter = INCostCenter.PK.Find(cache.Graph, costSiteID);
					if (costCenter == null)
					{
						throw new PXSetPropertyException((IBqlTable)row,
							PXMessages.LocalizeFormat(ErrorMessages.ValueDoesntExist, Messages.INLocation, nameof(INLocation.siteID) + " = " + costSiteID));
					}

					site = INSite.PK.Find(cache.Graph, costCenter.SiteID);
					if (site == null)
						throw new RowNotFoundException(cache.Graph.Caches[typeof(INSite)], costCenter.SiteID);

					result = $"{costCenter.CostCenterCD} ";
				}
				else
					site = INSite.PK.Find(cache.Graph, loc.SiteID);
			}
			else
				site = INSite.PK.Find(cache.Graph, loc.SiteID);

			object siteCD = site.SiteCD;
			cache.Graph.Caches<INSite>().RaiseFieldSelecting<INSite.siteCD>(loc, ref siteCD, true);

			if (siteCD is PXStringState siteStringState && string.IsNullOrEmpty(siteStringState.InputMask) == false)
			{
				result += PX.Common.Mask.Format(siteStringState.InputMask, (string)siteStringState.Value);
			}
			else if (siteCD is PXFieldState siteState && siteState.Value is string)
			{
				result += (string)siteState.Value;
			}

			if (loc?.LocationID == costSiteID)
			{
				object locationCD = loc.LocationCD;
				cache.Graph.Caches<INLocation>().RaiseFieldSelecting<INLocation.locationCD>(loc, ref locationCD, true);

				if (locationCD is PXStringState locationStringState && string.IsNullOrEmpty(locationStringState.InputMask) == false)
				{
					result += " ";
					result += PX.Common.Mask.Format(locationStringState.InputMask, (string)locationStringState.Value);
				}
				else if (locationCD is PXFieldState locationState && locationState.Value is string)
				{
					result += " ";
					result += (string)locationState.Value;
				}
			}

			return result;
		}
	}
}
