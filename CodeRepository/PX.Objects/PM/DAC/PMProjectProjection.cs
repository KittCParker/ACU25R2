using PX.Data;
using PX.Data.BQL;
using PX.Objects.CT;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Project Template projection based on PMProject
	/// </summary>
	[PXCacheName(Messages.PMProjectTemplate)]
	[Serializable]
	[PXProjection(typeof(Select<PMProject,
		Where<PMProject.baseType, Equal<CTPRType.projectTemplate>,
			And<PMProject.nonProject, Equal<False>>>>), Persistent = false)]
	public class PMProjectTemplate : PXBqlTable, IBqlTable
	{
		#region ContractID
		public new abstract class contractID : BqlInt.Field<contractID> { }

		/// <summary>The project template ID.</summary>
		[PXDBIdentity(BqlField = typeof(PMProject.contractID))]
		public virtual int? ContractID { get; set; }
		#endregion

		#region ContractID
		public abstract class contractCD : BqlString.Field<contractCD> { }

		/// <inheritdoc cref="PMProject.ContractCD" />
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty False alert.
		[PXDimensionSelector(
			ProjectAttribute.DimensionName,
			typeof(Search<PMProjectTemplate.contractCD>),
			typeof(PMProjectTemplate.contractCD),
			typeof(PMProjectTemplate.contractCD))]
		[PXDBString(IsUnicode = true, IsKey = true, InputMask = "", BqlField = typeof(PMProject.contractCD))]
		[PXUIField(DisplayName = "Project ID")]
		public virtual string ContractCD { get; set; }
		#endregion

		#region Description
		public new abstract class description : BqlString.Field<description> { }

		/// <inheritdoc cref="PMProject.Description" />
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty False alert.
		[PXDBLocalizableString(BqlField = typeof(PMProject.description))]
		[PXUIField(DisplayName = "Description")]
		public virtual string Description { get; set; }
		#endregion

		#region Status
		public new abstract class status : BqlString.Field<status> { }

		/// <inheritdoc cref="PMProject.Status" />
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty False alert.
		[PXDBString(1, IsFixed = true, BqlField = typeof(PMProject.status))]
		[ProjectStatus.TemplStatusList()]
		[PXUIField(DisplayName = "Status")]
		public virtual string Status { get; set; }
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }

		[PXDBCreatedDateTime(BqlField = typeof(PMProject.createdDateTime))]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime)]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : BqlGuid.Field<createdByID> { }

		[PXDBCreatedByID(BqlField = typeof(PMProject.createdByID))]
		public virtual Guid? CreatedByID { get; set; }
		#endregion

		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime(BqlField = typeof(PMProject.lastModifiedDateTime))]
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime)]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID(BqlField = typeof(PMProject.lastModifiedByID))]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion

		#region ProjectGroupID
		public new abstract class projectGroupID : BqlString.Field<projectGroupID> { }

		/// <inheritdoc cref="PMProject.ProjectGroupID"/>
		[PXDBString(BqlField = typeof(PMProject.projectGroupID))]
		[PXUIField(DisplayName = "Project Group")]
		public virtual string ProjectGroupID { get; set; }
		#endregion
	}
}
