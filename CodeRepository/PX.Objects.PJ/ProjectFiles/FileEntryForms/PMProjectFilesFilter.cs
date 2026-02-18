#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CT;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	[PXHidden]
	public class PMProjectFilesFilter : PXBqlTable, IBqlTable
	{
		[PXInt]
		[PXUIField(DisplayName = "Project")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXSelector(
			typeof(SelectFrom<PMProject>
				.Where<PMProject.baseType.IsEqual<CTPRType.project>
					.And<PMProject.nonProject.IsEqual<False>
					.And<MatchUserFor<PMProject>>>>
				.SearchFor<PMProject.contractID>),
			typeof(PMProject.contractCD), typeof(PMProject.description), typeof(PMProject.status),
			SubstituteKey = typeof(PMProject.contractCD),
			DescriptionField = typeof(PMProject.description))]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		[PXGuid]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false)]
		public virtual Guid? ActiveFileIDByTag { get; set; }
		public abstract class activeFileIDByTag : BqlGuid.Field<activeFileIDByTag> {}

		[PXGuid]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false)]
		public virtual Guid? ActiveFileIDByEntity { get; set; }
		public abstract class activeFileIDByEntity : BqlGuid.Field<activeFileIDByEntity> {}

		[PXGuid]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false)]
		public virtual Guid? ActiveEntityIDByEntity { get; set; }
		public abstract class activeEntityIDByEntity : BqlGuid.Field<activeEntityIDByEntity> {}

		[PXInt]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false)]
		public virtual int? ActiveFileVersionByTag { get; set; }
		public abstract class activeFileVersionByTag : BqlInt.Field<activeFileVersionByTag> {}

		[PXInt]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false)]
		public virtual int? ActiveFileVersionByEntity { get; set; }
		public abstract class activeFileVersionByEntity : BqlInt.Field<activeFileVersionByEntity> {}
	}
}
