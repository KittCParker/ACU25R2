using PX.Objects.PJ.Common.Descriptor;
using PX.Data;
using PX.Objects.CN.Common.DAC;
using PX.Objects.CS;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;

namespace PX.Objects.PJ.DrawingLogs.PJ.DAC
{
    [PXPrimaryGraph(typeof(ProjectManagementSetupMaint))]
    [PXCacheName(CacheNames.DrawingLogPreference)]
    public class DrawingLogSetup : BaseCache, IBqlTable
    {
        [PXDBString(10, IsUnicode = true)]
        [PXDefault("DRAWINGLOG")]
        [PXSelector(typeof(Numbering.numberingID), DescriptionField = typeof(Numbering.descr))]
        [PXUIField(DisplayName = "Drawing Log Numbering Sequence")]
        public string DrawingLogNumberingSequenceId
        {
            get;
            set;
        }

        public abstract class drawingLogNumberingSequenceId : IBqlField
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
