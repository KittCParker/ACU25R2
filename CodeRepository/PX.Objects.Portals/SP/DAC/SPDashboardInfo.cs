using PX.Data;
using PX.Data.BQL;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.CS;
using System;
using PX.SM;
using static PX.Objects.AR.ARDocumentEnq;
using PX.Objects.IN;

namespace PX.Objects.Portals.SP.DAC
{
	[PXHidden]
	public class SPDashboardInfo : PXBqlTable, IBqlTable
	{
		#region OpenCases

		public abstract class openCases: BqlInt.Field<openCases> { }
		[PXInt]
		[PXDefault(0, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Open Cases", Enabled = false)]
		public virtual int? OpenCases { get; set; }

		#endregion

		#region Header
		public abstract class header : PX.Data.BQL.BqlString.Field<header> { }
		[PXString()]
		public virtual string? Header { get; set; }
		#endregion
	}
}
