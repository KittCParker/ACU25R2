#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.PM.ProjectFiles.ProjectEntities
{
	/// <summary>
	/// A relation between a project and its entities such as tasks, invoices, and purchase orders.
	/// </summary>
	[PXCacheName(Messages.PMProjectEntity)]
	public class PMProjectEntity : PXBqlTable, IBqlTable
	{
		/// <summary>
		/// A Boolean value that indicates whether the entity is selected in a table.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "")]
		public virtual bool? Selected { get; set; }
		public abstract class selected : BqlBool.Field<selected> {}

		/// <summary>
		/// An identifier of the project to which the entity belongs.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Project", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> {}

		/// <summary>
		/// A type of relation between a project and an entity.
		/// </summary>
		[PXDBString]
		[PXStringList]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual string? LinkType { get; set; }
		public abstract class linkType : BqlString.Field<linkType> {}

		/// <summary>
		/// A type of the entity.
		/// </summary>
		[PXDBString]
		[PXUIField(DisplayName = "Document Type", Enabled = false)]
		public virtual string? LinkedDocumentType { get; set; }
		public abstract class linkedDocumentType : BqlString.Field<linkedDocumentType> {}

		/// <summary>
		/// An identifier of the entity in the <see cref="PX.Data.Note">Note</see> table.
		/// </summary>
		[PXDBGuid(IsKey = true)]
		[PXUIField(DisplayName = "Document Number", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual Guid? LinkedDocumentNoteID { get; set; }
		public abstract class linkedDocumentNoteID : BqlGuid.Field<linkedDocumentNoteID> {}

		/// <summary>
		/// A string representation of the document number.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Document Number", Enabled = false)]
		public virtual string? LinkedDocumentNumber { get; set; }
		public abstract class linkedDocumentNumber : BqlString.Field<linkedDocumentNumber> {}

		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : BqlGuid.Field<createdByID> {}

		[PXDBCreatedByScreenID]
		public virtual string? CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : BqlString.Field<createdByScreenID> {}

		[PXDBCreatedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false)]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> {}

		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> {}

		[PXDBLastModifiedByScreenID]
		public virtual string? LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> {}

		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false)]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> {}
	}
}
