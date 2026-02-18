using PX.Commerce.Amazon.Constants;
using PX.Common;
using PX.Data;
using System;
using System.Linq;

namespace PX.Commerce.Amazon
{
	#region BCAmazonMarketPlaceAttribute
	public class BCAmazonMarketPlaceAttribute : PXStringListAttribute, IPXRowSelectedSubscriber
	{
		Type _region;

		public BCAmazonMarketPlaceAttribute(Type region)
		{
			_region = region;
		}

		public void RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			BCBindingAmazon row = e.Row as BCBindingAmazon;
			if (row == null) return;
			string endpoint = (String)sender.GetValue(row, _region.Name);
			if (string.IsNullOrWhiteSpace(endpoint))
				return;

			Region region = AmazonUrlProvider.GetRegionBy(endpoint);
			PXStringListAttribute.SetList<BCBindingAmazon.marketplace>(sender, row,
				region.Marketplaces.Select(x => x.MarketplaceValue).ToArray(),
				region.Marketplaces.Select(x => x.MarketplaceLabel).ToArray());
		}
	}
	#endregion

	#region BCAmazonEndpointAttribute
	public class BCAmazonRegionAttribute : PXStringListAttribute
	{
		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			_AllowedValues = AmazonUrlProvider.Regions;
			_AllowedLabels = AmazonUrlProvider.RegionCaptions;
		}
	}
	#endregion

	#region MyRegion
	public static class AuthType
	{
		public const string Cloud = "CLD";
		public const string Self = "SLF";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(new string[] { Cloud, Self },
										  new string[] { AmazonCaptions.CloudAuth, AmazonCaptions.SelfAuth })
			{ }
		}
	}
	#endregion

	#region FeeTypesList
	public class FeeTypesListAttribute : PXStringListAttribute
	{
		public FeeTypesListAttribute()
			: base([FeeType.OrderRelated, FeeType.NonOrderRelated, FeeType.RefundRelated],
				   [AmazonCaptions.OrderFeeType, AmazonCaptions.NonOrderFeeType, AmazonCaptions.RefundFeeType])
		{ }
	}
	#endregion
}
