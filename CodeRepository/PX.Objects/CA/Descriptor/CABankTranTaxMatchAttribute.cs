using System;
using PX.Data;
using PX.Objects.TX;

namespace PX.Objects.CA
{
	public class CABankTranTaxMatchAttribute : CABankTranTaxAttribute
	{
		public CABankTranTaxMatchAttribute(Type parentType, Type taxType, Type taxSumType, Type calcMode = null, Type parentBranchIDField = null)
			: base(parentType, taxType, taxSumType, calcMode, parentBranchIDField) { }

		protected override object GetCurrent(PXGraph graph)
		{
			return ((CABankMatchingProcess)graph).CABankTran.Current;
		}

		public override void CacheAttached(PXCache sender)
		{
			if (sender.Graph is CABankMatchingProcess)
			{
				base.CacheAttached(sender);
			}
			else
			{
				this.TaxCalc = TaxCalc.NoCalc;
			}
		}
	}
}
