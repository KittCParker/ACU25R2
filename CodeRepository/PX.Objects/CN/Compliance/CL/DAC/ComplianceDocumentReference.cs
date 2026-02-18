using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CN.Common.DAC;

namespace PX.Objects.CN.Compliance.CL.DAC
{
    [PXCacheName("Compliance Document Reference")]
    public class ComplianceDocumentReference : BaseCache, IBqlTable
    {
        #region ComplianceDocumentReferenceId
        public abstract class complianceDocumentReferenceId : PX.Data.BQL.BqlGuid.Field<complianceDocumentReferenceId>
        {
        }

        [PXDBGuid(IsKey = true)]
        public virtual Guid? ComplianceDocumentReferenceId
        {
            get;
            set;
        }
        #endregion

        #region Type
        public abstract class type : PX.Data.BQL.BqlString.Field<type>
        {
        }

        [PXDBString]
        public virtual string Type
        {
            get;
            set;
        }
        #endregion

        #region ReferenceNumber

        public abstract class referenceNumber : PX.Data.BQL.BqlString.Field<referenceNumber>
        {
        }

        [PXDBString]
        public virtual string ReferenceNumber
        {
            get;
            set;
        }
        #endregion

        #region RefNoteId
        public abstract class refNoteId : PX.Data.BQL.BqlGuid.Field<refNoteId>
        {
        }
        [PXDBGuid]
        public virtual Guid? RefNoteId
        {
            get;
            set;
        } 
        #endregion

        [PXDBCreatedByID(Visibility = PXUIVisibility.Invisible)]
        public override Guid? CreatedById
        {
            get;
            set;
		}

		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }

		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
	}

	[PXHidden]
	[PXBreakInheritance]
	public class ComplianceDocumentPaymentReference : ComplianceDocumentReference
	{
		public new abstract class complianceDocumentReferenceId : PX.Data.BQL.BqlGuid.Field<complianceDocumentReferenceId>
		{
		}

		#region Type
		public new abstract class type : PX.Data.BQL.BqlString.Field<type>
		{
		}
		[PXDefault(typeof(APPayment.docType))]
		[PXDBString]
		public override string Type
		{
			get;
			set;
		}
		#endregion

		#region ReferenceNumber

		public new abstract class referenceNumber : PX.Data.BQL.BqlString.Field<referenceNumber>
		{
		}

		[PXDBDefault(typeof(APPayment.refNbr))]
		[PXDBString]
		public override string ReferenceNumber
		{
			get;
			set;
		}
		#endregion

		#region RefNoteId
		public new abstract class refNoteId : PX.Data.BQL.BqlGuid.Field<refNoteId>
		{
		}
		[PXDefault(typeof(APPayment.noteID))]
		[PXDBGuid]
		public override Guid? RefNoteId
		{
			get;
			set;
		}
		#endregion

		public new abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		public new abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }

		public new abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		public new abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		public new abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		public new abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		public new abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		public new abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
	}
}
