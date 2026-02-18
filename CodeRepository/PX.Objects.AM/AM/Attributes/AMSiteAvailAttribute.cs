using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Attributes
{
	public class AMSiteAvailAttribute : SiteAvailAttribute
	{
		[Obsolete("This constructor is obsolete and will be removed in Acumatica 2025R1SP1. Use the constructor with the CostCenterType parameter instead.")]
		public AMSiteAvailAttribute(Type InventoryType, Type SubItemType) : base(InventoryType, SubItemType, typeof(CostCenter.freeStock))
		{
			InitializeRestrictor();
		}

		public AMSiteAvailAttribute(Type InventoryType, Type SubItemType, Type CostCenterType) : base(InventoryType, SubItemType, CostCenterType)
		{
			InitializeRestrictor();
		}

		private void InitializeRestrictor()
		{
			if (PXAccess.FeatureInstalled<CS.FeaturesSet.multipleBaseCurrencies>())
			{
				var restrictor = new PX.Objects.IN.Attributes.RestrictorWithParametersAttribute(typeof(Where<INSite.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>),
				Messages.BranchBaseCurrencyDifference,
				typeof(INSite.branchID), typeof(Current<AccessInfo.branchID>));
				_Attributes.Add(restrictor);
			}
		}
	}
}
