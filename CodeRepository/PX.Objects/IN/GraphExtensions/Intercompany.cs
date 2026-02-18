using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.SO;
using PX.Objects.IN.Services;

namespace PX.Objects.IN.GraphExtensions
{
	public class Intercompany : PXGraphExtension<INReleaseProcess>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.interBranch>()
			&& PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();

		/// Overrides <seealso cref="INReleaseProcess.GetCogsAcctID(InventoryAccountServiceParams)"/>
		[PXOverride]
		public int? GetCogsAcctID(InventoryAccountServiceParams @params,
			Func<InventoryAccountServiceParams, int?> base_GetCogsAcctID)
		{
			var tran = @params.INTran;
			var item = @params.Item;

			if (tran?.BAccountID != null && tran?.SOOrderType != null)
			{
				Customer customer = Customer.PK.Find(Base, tran.BAccountID);
				if (customer != null && customer.IsBranch == true)
				{			
					SOOrderType ordertype = SOOrderType.PK.Find(Base, tran.SOOrderType);
					if (ordertype != null)
					{
						switch (ordertype.IntercompanyCOGSAcctDefault)
						{
							case SOIntercompanyAcctDefault.MaskItem:
								return item?.COGSAcctID;
							case SOIntercompanyAcctDefault.MaskLocation:
								if (customer.COGSAcctID == null)
								{
									throw new PXException(Messages.CustomerGOGSAccountIsEmpty);
								}
								return customer.COGSAcctID;
						}
					}
					return null;
				}
			}

			return base_GetCogsAcctID(@params);
		}
	}
}
