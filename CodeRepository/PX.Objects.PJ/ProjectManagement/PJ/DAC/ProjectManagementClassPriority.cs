using System;
using PX.Objects.PJ.Common.Descriptor;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.DAC;

namespace PX.Objects.PJ.ProjectManagement.PJ.DAC
{
    [Serializable]
    [PXPrimaryGraph(typeof(ProjectManagementClassMaint))]
    [PXCacheName(CacheNames.ProjectManagementClassPriority)]
    public class ProjectManagementClassPriority : BaseCache, IBqlTable
    {
        [PXDBIdentity(IsKey = true)]
        public int? PriorityId
        {
            get;
            set;
        }

        [PXDBString(10, IsUnicode = true)]
        [PXDefault(typeof(Search<ProjectManagementClass.projectManagementClassId,
            Where<ProjectManagementClass.projectManagementClassId,
                Equal<Current<ProjectManagementClass.projectManagementClassId>>>>))]
        public string ClassId
        {
            get;
            set;
        }

        [PXDBBool]
        [PXDefault(true)]
        [PXUIField(DisplayName = "Active")]
        public bool? IsActive
        {
            get;
            set;
        }

        [PXDBString(255, IsUnicode = true)]
        [PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
        [PXUIField(DisplayName = "Priority Name",
            Visibility = PXUIVisibility.SelectorVisible)]
        public string PriorityName
        {
            get;
            set;
        }

        [PXDBInt(MinValue = 1)]
        [PXUIField(DisplayName = "Sort Order")]
        public int? SortOrder
        {
            get;
            set;
        }

        [PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Default")]
        public bool? IsDefault
        {
            get;
            set;
        }

        [PXDBBool]
        [PXDefault(false)]
        public bool? IsSystemPriority
        {
            get;
            set;
        }

        [PXDBBool]
        [PXDefault(false)]
        public bool? IsHighestPriority
        {
            get;
            set;
        }

        public abstract class priorityId : BqlInt.Field<priorityId>
        {
        }

        public abstract class classId : BqlString.Field<classId>
        {
        }

        public abstract class isActive : BqlBool.Field<isActive>
        {
        }

        public abstract class priorityName : BqlString.Field<priorityName>
        {
        }

        public abstract class sortOrder : BqlInt.Field<sortOrder>
        {
        }

        public abstract class isDefault : BqlBool.Field<isDefault>
        {
        }

        public abstract class isSystemPriority : BqlBool.Field<isSystemPriority>
        {
        }

        public abstract class isHighestPriority : BqlBool.Field<isHighestPriority>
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
