using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.DAC;

namespace PX.Objects.CN.Compliance.CL.DAC
{
    [Serializable]
    [PXCacheName("Compliance Attribute")]
    public class ComplianceAttribute : BaseCache, IBqlTable
    {
        [PXDBIdentity(IsKey = true)]
        public virtual int? AttributeId
        {
            get;
            set;
        }

        [PXDBInt]
        [PXSelector(typeof(Search<ComplianceAttributeType.complianceAttributeTypeID,
                Where<ComplianceAttributeType.type, NotEqual<ComplianceDocumentType.status>>>),
            SubstituteKey = typeof(ComplianceAttributeType.type))]
        [PXDefault]
        public virtual int? Type
        {
            get;
            set;
        }

        [PXDBString(255, IsUnicode = true)]
        [PXUIField(DisplayName = "Value")]
        [PXDefault]
        public virtual string Value
        {
            get;
            set;
        }

        public abstract class attributeId : BqlInt.Field<attributeId>
        {
        }

        public abstract class type : BqlInt.Field<type>
        {
        }

        public abstract class value : BqlString.Field<value>
        {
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
}
