using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.TX;
using System;

namespace PX.Objects.AR
{
	/// <summary>
	/// An unbound DAC that is used to collect certificate templates.
	/// </summary>
	[PXHidden]
	public partial class CertificateTemplate : PXBqlTable, IBqlTable
	{
		#region TemplateID
		/// <summary>
		/// The certificate template ID.
		/// </summary>
		[PXDBString(15, IsKey = true, IsUnicode = true)]
		public virtual string TemplateID { get; set; }
		public abstract class templateID : PX.Data.BQL.BqlString.Field<templateID> { }
		#endregion

		#region TemplateName
		/// <summary>
		/// A description of the certificate template.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Template Name")]
		public virtual string TemplateName { get; set; }
		public abstract class templateName : PX.Data.BQL.BqlString.Field<templateName> { }
		#endregion
	}
}
