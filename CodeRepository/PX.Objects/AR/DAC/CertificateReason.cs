using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.AR
{
	/// <summary>
	/// An unbound DAC that is used to collect certificate exemption reasons.
	/// </summary>
	[PXHidden]
	public partial class CertificateReason : PXBqlTable, IBqlTable
	{
		#region ReasonID
		public abstract class reasonID : PX.Data.BQL.BqlString.Field<reasonID> { }
		/// <summary>
		/// The exemption reason ID.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		public virtual string ReasonID { get; set; }
		#endregion

		#region ReasonName
		public abstract class reasonName : PX.Data.BQL.BqlString.Field<reasonName> { }
		/// <summary>
		/// A description of the exemption reason.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Exemption Reason")]
		public virtual string ReasonName { get; set; }
		#endregion
	}
}
