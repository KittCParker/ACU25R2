using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

namespace PX.Objects.SO.GraphExtensions
{
	public abstract class SpecialOrderCurrencyError<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public virtual string GetSpecialOrderCurrencyError(string currentCuryID, int? vendorID, int? branchID, bool onlyErrors)
		{
			if (currentCuryID == null)
				return null;

			var vendor = Vendor.PK.Find(Base, vendorID);
			var curyID = vendor?.CuryID;
			if (curyID == null)
			{
				branchID = PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>() ? branchID : null;
				curyID = GetBaseCuryID(branchID ?? Base.Accessinfo.BranchID);
			}

			string message = null;

			if (curyID != currentCuryID)
			{
				if (vendor?.AllowOverrideCury != true)
				{
					message = PO.Messages.CannotCreatePOOrderDueToVendorCurrency;
				}
				else if (onlyErrors != true)
				{
					message = PO.Messages.CreatedPOOrderWillHaveSOOrderCurrency;
				}
			}

			return message;
		}

		protected virtual string GetBaseCuryID(int? branchID)
		{
			return CommonServiceLocator.ServiceLocator.Current.GetInstance<Func<PXGraph, CM.Extensions.IPXCurrencyService>>()(Base).BaseCuryID(branchID);
		}
	}
}
