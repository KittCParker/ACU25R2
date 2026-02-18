using PX.Data;
using PX.Objects.AR;
using System;
using PX.Objects.GL;
using static PX.Objects.GL.Branch;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;


namespace PX.Objects.Portals.SP.DAC
{
	/// <summary>
	/// ARStatement entity for the portal Generic Inquiry
	/// </summary>
	[PXCacheName(SPMessages.Statement)]
	[PXProjection(typeof(
		SelectFrom<ARStatement>
			.LeftJoin<Customer>.On<Customer.bAccountID.IsEqual<ARStatement.customerID>>
			.LeftJoin<Branch>.On<Branch.branchID.IsEqual<ARStatement.branchID>>
			.LeftJoin<BAccount>.On<BAccount.bAccountID.IsEqual<Branch.bAccountID>>), Persistent = false)]
	public class SPARStatement : PXBqlTable, IBqlTable
	{
		public class PK : PrimaryKeyOf<SPARStatement>.By<branchID, customerID, curyID, statementDate>
		{
			public static SPARStatement Find(PXGraph graph, Int32? branchID, Int32? customerID, String curyID, DateTime? statementDate, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, branchID, customerID, curyID, statementDate, options);
		}

		#region CustomerID
		public abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }

		/// <inheritdoc cref="ARStatement.CustomerID"/>
		[Customer(BqlTable = typeof(ARStatement))]
		public virtual Int32? CustomerID { get; set; }
		#endregion

		#region StatementCustomerID
		public abstract class statementCustomerID : PX.Data.BQL.BqlInt.Field<statementCustomerID> { }

		/// <inheritdoc cref="ARStatement.StatementCustomerID"/>
		[PXDBInt(BqlTable = typeof(ARStatement))]
		public virtual Int32? StatementCustomerID { get; set; }
		#endregion


		#region BranchID
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

		/// <inheritdoc cref="ARStatement.BranchID"/>
		[GL.Branch(IsKey = true, BqlTable = typeof(ARStatement))]
		public virtual Int32? BranchID { get; set; }
		#endregion

		#region BranchCD
		public abstract class branchCD : PX.Data.BQL.BqlString.Field<branchCD> { }

		/// <inheritdoc cref="Branch.BranchCD"/>
		[PXDBString(30, IsUnicode = true, BqlTable = typeof(Branch))]
		[PXUIField(DisplayName = "Branch ID", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String BranchCD { get; set; }
		#endregion

		#region AcctName
		public abstract class acctName : PX.Data.BQL.BqlString.Field<acctName> { }

		/// <inheritdoc cref="BAccount.AcctName"/>
		[PXDBString(60, IsUnicode = true, BqlTable = typeof(BAccount))]
		[PXUIField(DisplayName = "Branch")]
		public virtual String AcctName { get; set; }
		#endregion

		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		/// <inheritdoc cref="ARStatement.CuryID"/>
		[PXDBString(5, IsUnicode = true, BqlTable = typeof(ARStatement))]
		[PXUIField(DisplayName = "Currency ID")]
		public virtual String CuryID { get; set; }
		#endregion

		#region BaseCuryID
		public abstract class baseCuryID : PX.Data.BQL.BqlString.Field<baseCuryID> { }

		/// <inheritdoc cref="Branch.BaseCuryID"/>
		[PXDBString(5, IsUnicode = true, BqlTable = typeof(Branch))]
		[PXUIField(DisplayName = "Currency ID")]
		public virtual String BaseCuryID { get; set; }
		#endregion

		#region EndBalance
		public abstract class endBalance : PX.Data.BQL.BqlDecimal.Field<endBalance> { }

		/// <inheritdoc cref="ARStatement.EndBalance"/>
		[PXUIField(DisplayName = "Statement Balance", IsReadOnly = true)]
		[CuryText(typeof(baseCuryID))]
		[PXDBDecimal(2, BqlTable = typeof(ARStatement))]
		public virtual Decimal? EndBalance { get; set; }
		#endregion

		#region CuryEndBalance
		public abstract class curyEndBalance : PX.Data.BQL.BqlDecimal.Field<curyEndBalance> { }

		/// <inheritdoc cref="ARStatement.CuryEndBalance"/>
		[PXUIField(DisplayName = "Statement Balance", IsReadOnly = true)]
		[CuryText(typeof(curyID))]
		[PXDBDecimal(2, BqlTable = typeof(ARStatement))]
		public virtual Decimal? CuryEndBalance { get; set; }
		#endregion

		#region StatementCycleId
		public abstract class statementCycleId : PX.Data.BQL.BqlString.Field<statementCycleId> { }

		/// <inheritdoc cref="ARStatement.StatementCycleId"/>
		[PXDBString(10, IsUnicode = true, BqlTable = typeof(ARStatement))]
		[PXUIField(DisplayName = "Statement Cycle ID")]
		public virtual String StatementCycleId { get; set; }
		#endregion

		#region StatementDate
		public abstract class statementDate : PX.Data.BQL.BqlDateTime.Field<statementDate> { }

		/// <inheritdoc cref="ARStatement.StatementDate"/>
		[PXDBDate(IsKey = true, PreserveTime = false, BqlTable = typeof(ARStatement))]
		[PXUIField(DisplayName = "Statement Date")]
		public virtual DateTime? StatementDate { get; set; }
		#endregion

		#region StatementDateText
		public abstract class statementDateText : PX.Data.BQL.BqlString.Field<statementDateText> { }
		/// <summary>
		/// Displays <see cref="StatementDate" /> in a readable format.
		/// </summary>
		[PXString()]
		[PXUIField(DisplayName = "Statement Date")]
		public virtual String? StatementDateText { get; set; }
		#endregion
	}
}
