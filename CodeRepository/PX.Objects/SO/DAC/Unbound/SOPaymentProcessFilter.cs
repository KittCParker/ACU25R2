using PX.Data;
using PX.Objects.AR;
using System;

namespace PX.Objects.SO.DAC.Unbound
{
	[PXCacheName(Messages.SOPaymentProcessFilter)]
	public class SOPaymentProcessFilter : PXBqlTable, IBqlTable
	{
		#region Action
		public abstract class action : PX.Data.BQL.BqlString.Field<action>
		{
			public const string CaptureCCPayment = nameof(CaptureCCPayment);
			public const string ValidateCCPayment = nameof(ValidateCCPayment);
			public const string VoidExpiredCCPayment = nameof(VoidExpiredCCPayment);
			public const string ReAuthorizeCCPayment = nameof(ReAuthorizeCCPayment);
			public const string IncreaseCCPayment = nameof(IncreaseCCPayment);
			public const string IncreaseAndCaptureCCPayment = nameof(IncreaseAndCaptureCCPayment);

			public class ListAttribute : PXStringListAttribute
			{
				public ListAttribute() : base(
					new[] {
						Pair(CaptureCCPayment, Messages.CaptureCCPayment),
						Pair(ValidateCCPayment, Messages.ValidateCCPayment),
						Pair(VoidExpiredCCPayment, Messages.VoidExpiredCCPayment),
						Pair(ReAuthorizeCCPayment, Messages.ReAuthorizeCCPayment),
						Pair(IncreaseCCPayment, Messages.IncreaseCCPayment),
					})
				{ }
			}

			public class captureCCPayment : PX.Data.BQL.BqlString.Constant<captureCCPayment>
			{
				public captureCCPayment() : base(CaptureCCPayment) { }
			}

			public class validateCCPayment : PX.Data.BQL.BqlString.Constant<validateCCPayment>
			{
				public validateCCPayment() : base(ValidateCCPayment) { }
			}

			public class voidCCPayment : PX.Data.BQL.BqlString.Constant<voidCCPayment>
			{
				public voidCCPayment() : base(VoidExpiredCCPayment) { }
			}

			public class reAuthorizeCCPayment : PX.Data.BQL.BqlString.Constant<reAuthorizeCCPayment>
			{
				public reAuthorizeCCPayment() : base(ReAuthorizeCCPayment) { }
			}

			public class increaseCCPayment : PX.Data.BQL.BqlString.Constant<increaseCCPayment>
			{
				public increaseCCPayment() : base(IncreaseCCPayment) { }
			}
		}
		[PXString]
		[action.List]
		[PXUIField(DisplayName = "Action")]
		public virtual string Action
		{
			get;
			set;
		}
		#endregion
		#region StartDate
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }
		[PXDate]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDate
		{
			get;
			set;
		}
		#endregion
		#region EndDate
		public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }
		[PXDate]
		[PXUIField(DisplayName = "End Date")]
		[PXDefault(typeof(AccessInfo.businessDate), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual DateTime? EndDate
		{
			get;
			set;
		}
		#endregion
		#region CustomerID
		public abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }
		[Customer]
		public virtual Int32? CustomerID
		{
			get;
			set;
		}
		#endregion
		#region IncreaseBeforeCapture
		public abstract class increaseBeforeCapture : PX.Data.BQL.BqlBool.Field<increaseBeforeCapture> { }

		/// <summary>
		/// Increase before capture
		/// </summary>
		[PXUIField(DisplayName = "Increase Authorized Amount Before Capture")]
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IncreaseBeforeCapture
		{
			get;
			set;
		}
		#endregion
	}
}
