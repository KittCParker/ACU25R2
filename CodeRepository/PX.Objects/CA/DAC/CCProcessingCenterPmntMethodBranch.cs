using System;

using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.GL;

namespace PX.Objects.CA
{
	/// <summary>
	/// Represents a mapping row for Payment Method, Branch, and Processing Center
	/// </summary>
	[PXCacheName(Messages.CCProcessintCenterPmntMethodBranch)]
	public partial class CCProcessingCenterPmntMethodBranch : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<CCProcessingCenterPmntMethodBranch>.By<paymentMethodID, branchID>
		{
			public static CCProcessingCenterPmntMethodBranch Find(PXGraph graph, string paymentMethodID, int? branchId) => FindBy(graph, paymentMethodID, branchId);
		}

		public static class FK
		{
			public class ProcessingCenterPmntMethod : CCProcessingCenterPmntMethod.PK.ForeignKeyOf<CCProcessingCenterPmntMethodBranch>.By<processingCenterID, paymentMethodID> { }
			public class ProcessingCenter : CCProcessingCenter.PK.ForeignKeyOf<CCProcessingCenterPmntMethodBranch>.By<processingCenterID> { }
			public class PaymentMethod : CA.PaymentMethod.PK.ForeignKeyOf<CCProcessingCenterPmntMethodBranch>.By<paymentMethodID> { }
			public class Branch : GL.Branch.PK.ForeignKeyOf<CCProcessingCenterPmntMethodBranch>.By<branchID> { }
		}
		#endregion

		#region ProcessingCenterID
		public abstract class processingCenterID : PX.Data.BQL.BqlString.Field<processingCenterID> { }
		/// <summary>
		/// This processing center will be used for payments created with <see cref="PaymentMethodID"/> payment method for <see cref="BranchID"/> branch>. 
		/// </summary>
		[PXDBString(10, IsUnicode = true, InputMask = ">aaaaaaaaaa")]
		[PXDefault]
		[PXSelector(typeof(Search<CCProcessingCenter.processingCenterID, Where<CCProcessingCenter.isActive, Equal<True>>>))]
		[PXParent(typeof(FK.ProcessingCenter))]
		[PXUIField(DisplayName = "Default Processing Center")]
		public virtual string ProcessingCenterID { get; set; }
		#endregion

		#region BranchID
		
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }
		/// <summary>
		/// Identifier of the branch
		/// </summary>
		[Branch(IsKey = true, Visibility = PXUIVisibility.SelectorVisible)]
		[PXUIField(DisplayName = "Branch")]
		public virtual int? BranchID { get; set; }
		#endregion

		#region PaymentMethodID
		public abstract class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID> { }
		/// <summary>
		/// Identifier of the processing center
		/// </summary>
		[PXDBString(10, IsUnicode = true, IsKey = true)]
		[PXDBDefault(typeof(PaymentMethod.paymentMethodID))]
		[PXParent(typeof(FK.PaymentMethod))]
		[PXParent(typeof(FK.ProcessingCenterPmntMethod))]
		public virtual string PaymentMethodID { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp]
		public virtual byte[] tstamp { get; set; }
		#endregion
	}
}

