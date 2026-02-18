using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.PR.Override
{
	// This table was added to enable the use of BAccount table in the context of PROrganizationMaintExt and PRBranchMaintExt
	[PXHidden]
	public class BAccount : PXBqlTable, PX.Data.IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<BAccount>.By<bAccountID>
		{
			public static BAccount Find(PXGraph graph, int? bAccountID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, bAccountID, options);

		}
		#endregion

		#region BAccountID
		/// <summary>
		/// The BAccount ID.
		/// </summary>
		public abstract class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }
		protected Int32? _BAccountID;
		[PXDBIdentity()]
		[PXReferentialIntegrityCheck]
		public virtual Int32? BAccountID { get; set; }
		#endregion

		#region TaxRegistrationID
		public abstract class taxRegistrationID : PX.Data.BQL.BqlString.Field<taxRegistrationID> { }
		protected String _TaxRegistrationID;

		/// <summary>
		/// The registration ID of the company in the state tax authority.
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXPersonalDataField]
		public virtual String TaxRegistrationID { get; set; }
		#endregion

		#region RegisteredEntityForReporting
		/// <summary>
		/// The registered entity for government payroll reporting.
		/// </summary>
		[PXDBBool]
		public virtual bool? RegisteredEntityForReporting { get; set; }
		public abstract class registeredEntityForReporting : PX.Data.BQL.BqlBool.Field<registeredEntityForReporting> { }
		#endregion
	}
}
