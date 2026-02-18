using System;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Objects.EP;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.AP
{
	[PXCacheName(Messages.APSetupApproval)]
	public class APSetupApproval : PXBqlTable, IBqlTable, IAssignedMap
	{
		#region Keys
		public class PK : PrimaryKeyOf<APSetupApproval>.By<approvalID>
		{
			public static APSetupApproval Find(PXGraph graph, int? approvalID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, approvalID, options);
		}
		public static class FK
		{
			public class PendingApprovalNotification : PX.SM.Notification.PK.ForeignKeyOf<APSetupApproval>.By<assignmentNotificationID> { }
		}

		public class EPSetting : EPApprovalSettings<APSetupApproval, docType, APDocType, APDocStatus.hold, APDocStatus.pendingApproval, APDocStatus.rejected> { }
		#endregion
		#region ApprovalID
		public abstract class approvalID : PX.Data.BQL.BqlInt.Field<approvalID> { }

		[PXDBIdentity(IsKey = true)]
		public virtual int? ApprovalID
		{
			get;
			set;
		}
		#endregion
		#region AssignmentMapID
		public abstract class assignmentMapID : PX.Data.BQL.BqlInt.Field<assignmentMapID> { }

		[PXDefault]
		[PXDBInt]
		[PXSelector(typeof(
			SelectFrom<EPAssignmentMap>
				.Where<
					APSetupApproval.docType.FromCurrent.IsEqual<APDocType.invoice>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPInvoice>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.creditAdj>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPInvoice>>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.debitAdj>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPInvoice>>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.prepaymentRequest>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPInvoice>>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.quickCheck>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPQuickCheck>>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.check>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPPayment>>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.prepayment>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPPayment>>>
					.Or<APSetupApproval.docType.FromCurrent.IsEqual<APDocType.prepaymentInvoice>
						.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeAPInvoice>>>
				>
				.SearchFor<EPAssignmentMap.assignmentMapID>),
			DescriptionField = typeof(EPAssignmentMap.name),
			SubstituteKey = typeof(EPAssignmentMap.name))]

		[PXUIField(DisplayName = "Approval Map")]
		public virtual int? AssignmentMapID
		{
			get;
			set;
		}
		#endregion
		#region AssignmentNotificationID
		public abstract class assignmentNotificationID : PX.Data.BQL.BqlInt.Field<assignmentNotificationID> { }
		[PXDBInt]
		[PXSelector(typeof(PX.SM.Notification.notificationID), DescriptionField = typeof(PX.SM.Notification.name))]
		[PXUIField(DisplayName = "Pending Approval Notification")]
		public virtual int? AssignmentNotificationID { get; set; }
		#endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp]
		public virtual byte[] tstamp
		{
			get;
			set;
		}
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		[PXDBCreatedByID]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}
		#endregion
		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		[PXDBBool]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Active")]
		public virtual bool? IsActive
		{
			get;
			set;
		}
		#endregion
		#region DocType
		public abstract class docType : PX.Data.BQL.BqlString.Field<docType> { }
		protected String _DocType;
		[PXDBString(3, IsFixed = true)]
		[PXDefault(APDocType.Invoice)]
		[APDocType.APApprovalDocTypeList]
		[PXUIField(DisplayName = "Type", Visibility = PXUIVisibility.SelectorVisible, Enabled = true, TabOrder = 0)]
		[PXFieldDescription]
		public virtual String DocType
		{
			get
			{
				return this._DocType;
			}
			set
			{
				this._DocType = value;
			}
		}
		#endregion
	}
}
