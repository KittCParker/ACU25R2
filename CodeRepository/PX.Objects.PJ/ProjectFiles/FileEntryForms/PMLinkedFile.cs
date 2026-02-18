#nullable enable

using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.SM;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	/// <summary>
	/// A user file linked to a project that is displayed in a list of project files.
	/// </summary>
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration
	[PXCacheName(Messages.PMLinkedFile)]
	public class PMLinkedFile : UploadFile
	{
		public new class PK : PrimaryKeyOf<PMLinkedFile>.By<fileID>
		{
			public static PMLinkedFile Find(PXGraph graph, Guid fileID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, fileID, options);
		}

		/// <summary>
		/// A Boolean value that indicates whether the file is selected in a table.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "")]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsChecked { get; set; }
		public abstract class isChecked : BqlBool.Field<isChecked> {}

		/// <summary>
		/// Whether all fields of <see cref="PX.Objects.PM.ProjectFiles.FileEntryForms.PMLinkedFile">PMLinkedFile</see> initialized.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Initialized")]
		public virtual bool? Initialized { get; set; }
		public abstract class initialized : BqlBool.Field<initialized> {}

		/// <summary>
		/// A URL for the image preview.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Image", Enabled = false)]
		public virtual string? ImageUrl { get; set; }
		public abstract class imageUrl : BqlString.Field<imageUrl> {}

		/// <summary>
		/// A type (an extension) of the user file.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "File Type", Enabled = false)]
		public virtual string? FileType { get; set; }
		public abstract class fileType : BqlString.Field<fileType> {}

		/// <summary>
		/// A value that indicates how the file is linked to a project.
		/// </summary>
		[PXString]
		[PXStringList]
		[PXUIField(DisplayName = "", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual string? LinkType { get; set; }
		public abstract class linkType : BqlString.Field<linkType> {}

		/// <summary>
		/// A type of the linked document.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Document Type", Enabled = false)]
		public virtual string? LinkedDocumentType { get; set; }
		public abstract class linkedDocumentType : BqlString.Field<linkedDocumentType> {}

		/// <summary>
		/// A string representation of the document number in the linked document.
		/// </summary>
		[PXGuid]
		[PXUIField(DisplayName = "Document Number", Enabled = false)]
		public virtual Guid? LinkedDocumentNumber { get; set; }
		public abstract class linkedDocumentNumber : BqlGuid.Field<linkedDocumentNumber> {}

		/// <summary>
		/// A document number of the linked document.
		/// </summary>
		[PXGuid]
		[PXUIField(DisplayName = "Document ID", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual Guid? LinkedDocumentNoteID { get; set; }
		public abstract class linkedDocumentNoteID : BqlGuid.Field<linkedDocumentNoteID> {}

		/// <summary>
		/// A version of the file.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Version", Enabled = false)]
		public virtual string? Version { get; set; }
		public abstract class version : BqlString.Field<version> {}

		/// <summary>
		/// A creation date of the file.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Creation Date", Enabled = false)]
		public virtual string? CreationDate { get; set; }
		public abstract class creationDate : BqlString.Field<creationDate> {}

		/// <summary>
		/// An indicator of whether a user can check out the file.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? CheckOutEnabled { get; set; }
		public abstract class checkoutEnabled : BqlBool.Field<checkoutEnabled> {}

		/// <summary>
		/// An indicator of whether a user can check in the file.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? CheckInEnabled { get; set; }
		public abstract class checkinEnabled : BqlBool.Field<checkinEnabled> {}

		/// <summary>
		/// An indicator of whether a user can unlink the file from a project.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? UnlinkFromEntityEnabled { get; set; }
		public abstract class unlinkFromEntityEnabled : BqlBool.Field<unlinkFromEntityEnabled> {}

		/// <summary>
		/// An indicator of whether a user can upload a new version of the file.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? CreateNewVersionEnabled { get; set; }
		public abstract class createNewVersionEnabled : BqlBool.Field<createNewVersionEnabled> {}

		/// <summary>
		/// An indicator of whether a user can link the file to another document.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? LinkToEntityEnabled { get; set; }
		public abstract class linkToEntityEnabled : BqlBool.Field<linkToEntityEnabled> {}

		/// <summary>
		/// An indicator of whether a user can delete the file.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? DeleteFileEnabled { get; set; }
		public abstract class deleteFileEnabled : BqlBool.Field<deleteFileEnabled> {}

		#region Redeclarations

		public new abstract class checkedOutBy :BqlGuid.Field<checkedOutBy> {}
		public new abstract class checkedOutComment : BqlString.Field<checkedOutComment> {}
		public new abstract class comment : BqlString.Field<comment> {}
		public new abstract class createdByID : BqlGuid.Field<createdByID> {}
		public new abstract class createdDateTime : BqlDateTime.Field<createdDateTime> {}
		public new abstract class data : BqlByteArray.Field<data> {}
		public new abstract class extansion : BqlString.Field<extansion> {}
		public new abstract class fileID : BqlGuid.Field<fileID> {}
		public new abstract class fileRevisionID : BqlInt.Field<fileRevisionID> {}
		public new abstract class isAccessRightsFromEntities : BqlBool.Field<isAccessRightsFromEntities> {}
		public new abstract class isHidden : BqlBool.Field<isHidden> {}
		public new abstract class isPublic : BqlBool.Field<isPublic> {}
		public new abstract class isSystem : BqlBool.Field<isSystem> {}
		public new abstract class lastExportDate : BqlDateTime.Field<lastExportDate> {}
		public new abstract class lastRevisionID : BqlInt.Field<lastRevisionID> {}
		public new abstract class name : BqlString.Field<name> {}
		public new abstract class noteID : BqlGuid.Field<noteID> {}
		public new abstract class originalName : BqlString.Field<originalName> {}
		public new abstract class primaryPageID : BqlGuid.Field<primaryPageID> {}
		public new abstract class primaryScreenID : BqlString.Field<primaryScreenID> {}
		public new abstract class revisionDate : BqlDateTime.Field<revisionDate> {}
		public new abstract class shortName : BqlString.Field<shortName> {}
		public new abstract class size : BqlInt.Field<size> {}
		public new abstract class sourceIsFolder : BqlBool.Field<sourceIsFolder> {}
		public new abstract class sourceLastExportDate : BqlDateTime.Field<sourceLastExportDate> {}
		public new abstract class sourceLastImportDate : BqlDateTime.Field<sourceLastImportDate> {}
		public new abstract class sourceLogin : BqlString.Field<sourceLogin> {}
		public new abstract class sourceMask : BqlString.Field<sourceMask> {}
		public new abstract class sourceNamingFormat : BqlString.Field<sourceNamingFormat> {}
		public new abstract class sourcePassword : BqlString.Field<sourcePassword> {}
		public new abstract class sourceType : BqlString.Field<sourceType> {}
		public new abstract class sourceUri : BqlString.Field<sourceUri> {}
		public new abstract class sshCertificateName : BqlString.Field<sshCertificateName> {}
		public new abstract class synchronizable : BqlBool.Field<synchronizable> {}
		// Acuminator disable once PX1068 PropertyAndBqlFieldTypesMismatch [non-db field]
		public new abstract class tagIDs : IBqlField {}
		public new abstract class tags : BqlString.Field<tags> {}
		public new abstract class Tstamp : BqlByteArray.Field<Tstamp> {}
		public new abstract class versioned : BqlBool.Field<versioned> {}

		#endregion
	}
}
