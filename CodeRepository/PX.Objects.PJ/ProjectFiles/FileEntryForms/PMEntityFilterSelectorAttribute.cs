#nullable enable

using System.Collections;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.PM.ProjectFiles.ProjectEntities;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public class PMEntityFilterSelectorAttribute : PXCustomSelectorAttribute
	{
		public PMEntityFilterSelectorAttribute() : base(typeof(PMProjectEntityWithDescription.linkedDocumentNoteID),
			typeof(PMProjectEntityWithDescription.linkType),
			typeof(PMProjectEntityWithDescription.linkedDocumentType),
			typeof(PMProjectEntityWithDescription.linkedDocumentNumber))
		{
			SubstituteKey = typeof(PMProjectEntityWithDescription.description);
		}

		public IEnumerable GetRecords()
		{
			var result = SelectFrom<PMProjectEntityWithDescription>
				.Where<
					PMProjectEntityWithDescription.projectID.IsEqual<PMProjectFilesFilter.projectID.FromCurrent>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkType.FromCurrent.IsEqual<PMLinkTypeID.all>
						.Or<PMProjectEntityWithDescription.linkType.IsEqual<PMProjectFilesFeedFilter.linkType.FromCurrent>>>>>
				.View.ReadOnly.Select(_Graph);
			var helper = new EntityHelper(_Graph);
			foreach (PMProjectEntityWithDescription entity in result)
			{
				var typeName = PMLinkTypeHelper.GetLinkedDocumentTypeName(entity.LinkType, entity.LinkedDocumentType!.Trim());
				var documentNumber = helper.GetEntityRowID(entity.LinkedDocumentNoteID, null);
				entity.LinkedDocumentNumber = documentNumber;
				entity.Description = $"{typeName} {documentNumber}";
				yield return entity;
			}
		}
	}

	[PXHidden]
	public class PMProjectEntityWithDescription : PMProjectEntity
	{
		[PXString]
		[PXUIField(DisplayName = "", Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual string? Description { get; set; }
		public abstract class description : BqlString.Field<description> {}

		public new abstract class createdByID : BqlGuid.Field<createdByID> {}
		public new abstract class createdByScreenID : BqlString.Field<createdByScreenID> {}
		public new abstract class createdDateTime : BqlDateTime.Field<createdDateTime> {}
		public new abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> {}
		public new abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> {}
		public new abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> {}
		public new abstract class linkedDocumentNoteID : BqlGuid.Field<linkedDocumentNoteID> {}
		public new abstract class linkedDocumentNumber : BqlString.Field<linkedDocumentNumber> {}
		public new abstract class linkedDocumentType : BqlString.Field<linkedDocumentType> {}
		public new abstract class linkType : BqlString.Field<linkType> {}
		public new abstract class projectID : BqlInt.Field<projectID> {}
		public new abstract class selected : BqlBool.Field<selected> {}
	}
}
