using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.DAC;
using PX.Objects.CS;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;

namespace PX.Objects.PJ.PhotoLogs.PJ.DAC
{
    [Serializable]
    [PXPrimaryGraph(typeof(ProjectManagementSetupMaint))]
    [PXCacheName("Photo Log Preferences")]
    public class PhotoLogSetup : BaseCache, IBqlTable
    {
        [PXDBString(10, IsUnicode = true)]
        [PXDefault("PHOTOLOG")]
        [PXSelector(typeof(Numbering.numberingID), DescriptionField = typeof(Numbering.descr))]
        [PXUIField(DisplayName = "Photo Log Numbering Sequence")]
        public string PhotoLogNumberingId
        {
            get;
            set;
        }

        [PXDBString(10, IsUnicode = true)]
        [PXDefault("PHOTO")]
        [PXSelector(typeof(Numbering.numberingID), DescriptionField = typeof(Numbering.descr))]
        [PXUIField(DisplayName = "Photo Numbering Sequence")]
        public string PhotoNumberingId
        {
            get;
            set;
        }

        public abstract class photoLogNumberingId : BqlString.Field<photoLogNumberingId>
        {
        }

        public abstract class photoNumberingId : BqlString.Field<photoNumberingId>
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
