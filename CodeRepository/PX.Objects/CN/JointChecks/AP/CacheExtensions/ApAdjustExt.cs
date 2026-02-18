using PX.Data;
using PX.Data.BQL;
using PX.Objects.AP;
using PX.Objects.CM;
using PX.Objects.CS;
using System;

namespace PX.Objects.CN.JointChecks
{
    public sealed class ApAdjustExt : PXCacheExtension<APAdjust>
    {
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}

		#region JointPayeeExternalName
		[PXString(30)]
		[PXUIField(DisplayName = "Joint Payee Name")]
		public string JointPayeeExternalName
		{
			get;
			set;
		}

		public abstract class jointPayeeExternalName : BqlString.Field<jointPayeeExternalName>
		{
		}
		#endregion

		#region CuryJointAmountOwed
		[PXCurrency(typeof(APRegister.curyInfoID), typeof(ApAdjustExt.curyJointAmountOwed))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Joint Amount Owed", Enabled = false)]
		public decimal? CuryJointAmountOwed
		{
			get;
			set;
		}
		public abstract class curyJointAmountOwed : BqlDecimal.Field<curyJointAmountOwed> { }

		#endregion

		#region JointAmountOwed
		[PXBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public decimal? JointAmountOwed
		{
			get;
			set;
		}
		public abstract class jointAmountOwed : BqlDecimal.Field<jointAmountOwed> { }

		#endregion

		#region CuryJointBalance
		[PXCurrency(typeof(APRegister.curyInfoID), typeof(ApAdjustExt.curyJointBalance))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Joint Balance", Enabled = true)]
		public decimal? CuryJointBalance
		{
			get;
			set;
		}
		public abstract class curyJointBalance : BqlDecimal.Field<curyJointBalance>
		{
		}
		#endregion

		#region JointBalance
		[PXBaseCury]
		[PXUIField(DisplayName = "Joint Balance", Enabled = true)]
		public decimal? JointBalance
		{
			get;
			set;
		}
		public abstract class jointBalance : BqlDecimal.Field<jointBalance>
		{
		}
		#endregion

		#region IsAmountPaidCalculated
		/// <summary>
		/// An indicator of whether the <see cref="APAdjust.CuryAdjgAmt"/> value has been calculated previously by using the joint amount calculation method.
		/// Once the value has been set, it should not be recalculated.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public bool? IsAmountPaidCalculated
		{
			get;
			set;
		}
		public abstract class isAmountPaidCalculated : BqlBool.Field<isAmountPaidCalculated> { }
		#endregion
	}
}
