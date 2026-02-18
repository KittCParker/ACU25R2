using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.Common;
using PX.Objects.CR;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.PaymentProcessor.Data;

namespace PX.Objects.AP
{
	public class APClosingProcess : FinPeriodClosingProcessBase<APClosingProcess, FinPeriod.aPClosed>
	{
		[PXHidden]
		public class APTran : PXBqlTable, IBqlTable
		{
			#region BranchID
			public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }

			/// <summary>
			/// Identifier of the <see cref="PX.Objects.GL.Branch">Branch</see>, to which the transaction belongs.
			/// </summary>
			/// <value>
			/// Corresponds to the <see cref="PX.Objects.GL.Branch.BranchID">Branch.BranchID</see> field.
			/// </value>
			[Branch(typeof(APRegister.branchID))]
			public virtual int? BranchID { get; set; }
			#endregion

			#region TranType
			public abstract class tranType : PX.Data.BQL.BqlString.Field<tranType> { }

			/// <summary>
			/// [key] The type of the transaction.
			/// </summary>
			/// <value>
			/// The field is determined by the type of the parent <see cref="APRegister">document</see>.
			/// For the list of possible values see <see cref="APRegister.DocType"/>.
			/// </value>
			[APDocType.List()]
			[PXDBString(3, IsKey = true, IsFixed = true)]
			[PXDBDefault(typeof(APRegister.docType))]
			[PXUIField(DisplayName = "Tran. Type", Visibility = PXUIVisibility.Visible, Visible = false)]
			public virtual string TranType { get; set; }
			#endregion
			#region RefNbr
			public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }

			/// <summary>
			/// [key] Reference number of the parent <see cref="APRegister">document</see>.
			/// </summary>
			[PXDBString(15, IsUnicode = true, IsKey = true)]
			[PXDBDefault(typeof(APRegister.refNbr))]
			[PXUIField(DisplayName = "Reference Nbr.", Visibility = PXUIVisibility.Visible, Visible = false)]
			[PXParent(typeof(Select<APRegister, Where<APRegister.docType, Equal<Current<APTran.tranType>>, And<APRegister.refNbr, Equal<Current<APTran.refNbr>>>>>))]
			public virtual string RefNbr { get; set; }
			#endregion

			#region FinPeriodID
			public abstract class finPeriodID : PX.Data.BQL.BqlString.Field<finPeriodID> { }

			/// <summary>
			/// <see cref="PX.Objects.GL.Obsolete.FinPeriod">Financial period</see>, which the line is associated with.
			/// </summary>
			/// <value>
			/// Defaults to the <see cref="APRegister.FinPeriodID">document's financial period</see>.
			/// </value>
			[FinPeriodID(
				branchSourceType: typeof(APTran.branchID),
				headerMasterFinPeriodIDType: typeof(APRegister.tranPeriodID))]
			public virtual string FinPeriodID { get; set; }
			#endregion
		}

		protected static BqlCommand OpenDocumentsQuery { get; } =
			PXSelectJoin<
				APRegister,
					LeftJoin<APAdjust,
						On<APAdjust.adjgDocType, Equal<APRegister.docType>,
						And<APAdjust.adjgRefNbr, Equal<APRegister.refNbr>>>,
					LeftJoin<Branch,
						On<APRegister.branchID, Equal<Branch.branchID>>,
					LeftJoin<APTran,
						On<APRegister.docType, Equal<APTran.tranType>,
						And<APRegister.refNbr, Equal<APTran.refNbr>>>,
					LeftJoin<TranBranch,
						On<APTran.branchID, Equal<TranBranch.branchID>>,
					LeftJoin<AdjustingBranch,
						On<APAdjust.adjgBranchID, Equal<AdjustingBranch.branchID>>,
					LeftJoin<AdjustedBranch,
						On<APAdjust.adjdBranchID, Equal<AdjustedBranch.branchID>>,
					LeftJoin<APInvoice,
						On<APRegister.docType, Equal<APInvoice.docType>,
						And<APRegister.refNbr, Equal<APInvoice.refNbr>>>,
					LeftJoin<APPayment,
						On<APRegister.docType, Equal<APPayment.docType>,
						And<APRegister.refNbr, Equal<APPayment.refNbr>>>,
					LeftJoin<GLTranDoc,
						On<APRegister.docType, Equal<GLTranDoc.tranType>,
						And<APRegister.refNbr, Equal<GLTranDoc.refNbr>,
						And<GLTranDoc.tranModule, Equal<BatchModule.moduleAP>>>>,
					LeftJoin<BAccountR,
						On<APRegister.vendorID, Equal<BAccountR.bAccountID>>,
					LeftJoin<CashAccount, 
						On<APPayment.cashAccountID, Equal<CashAccount.cashAccountID>>,
					LeftJoin<CashAccountBranch, 
						On<CashAccount.branchID, Equal<CashAccountBranch.branchID>>>>>>>>>>>>>>,
				Where2<Where<APRegister.voided, NotEqual<True>,
						And<APRegister.scheduled, NotEqual<True>,
						And<APRegister.rejected, NotEqual<True>,
						And2<Where<APPayment.externalPaymentCanceled, IsNull, Or<APPayment.externalPaymentCanceled, Equal<False>>>,
						And2<Where<APPayment.externalPaymentStatus, IsNull, Or<APPayment.externalPaymentStatus, NotEqual<PaymentStatus.voidPending>>>,
						And<Where<
							APAdjust.adjgFinPeriodID, IsNull,
							And2<Where<APRegister.released, NotEqual<True>, Or<APRegister.status, Equal<APDocStatus.underReclassification>>>,
							And2<Where2<WhereFinPeriodInRange<APRegister.finPeriodID, Branch.organizationID>,
								Or2<WhereFinPeriodInRange<APTran.finPeriodID, TranBranch.organizationID>,
								Or<WhereFinPeriodInRange<APRegister.finPeriodID, CashAccountBranch.organizationID>>>>,
							Or<APAdjust.released, Equal<False>, // explicit comparison with a False, a null value means no application, 
								And<Where2<WhereFinPeriodInRange<APAdjust.adjgFinPeriodID, AdjustingBranch.organizationID>,
										Or2<WhereFinPeriodInRange<APAdjust.adjgFinPeriodID, AdjustedBranch.organizationID>,
										Or<Where2<WhereFinPeriodInRange<APRegister.finPeriodID, CashAccountBranch.organizationID>,
											And<APRegister.released, NotEqual<True>>>>>>>>>>>>>>>>>, // Unreleased documents and applications
					Or<Where<APRegister.voided, NotEqual<True>,
						And<APRegister.prebooked, Equal<True>,
						And<APRegister.released, NotEqual<True>,
						And<APRegister.rejected, NotEqual<True>,
						And<Where2<WhereFinPeriodInRange<APRegister.finPeriodID, Branch.organizationID>,
								Or2<WhereFinPeriodInRange<APTran.finPeriodID, TranBranch.organizationID>,
								Or<WhereFinPeriodInRange<APRegister.finPeriodID, CashAccountBranch.organizationID>>>>>>>>>>>, // Prebooked documents
			OrderBy<
				Asc<APRegister.finPeriodID, // sorting, must be redundant relative to the grouping and precede it
				Asc<GLTranDoc.tranPeriodID, // sorting, must be redundant relative to the grouping and precede it
				Asc<APRegister.docType, // grouping
				Asc<APRegister.refNbr, // grouping
				Asc<GLTranDoc.lineNbr>>>>>>> // grouping
				.GetCommand();

		protected override UnprocessedObjectsCheckingRule[] CheckingRules { get; } = new UnprocessedObjectsCheckingRule[]
		{
			new UnprocessedObjectsCheckingRule
			{
				ReportID = "AP656100",
				ErrorMessage = Messages.PeriodHasUnreleasedDocs,
				CheckCommand = OpenDocumentsQuery
			},
		};

		public override List<(string ReportID, IPXResultset ReportData)> GetReportsData(int? organizationID, string fromPeriodID, string toPeriodID) =>
			CheckingRules
				.Select(checker =>
				(
					ReportID: checker.ReportID,
					ReportData: GetResultset(
						checker.CheckCommand,
						organizationID,
						fromPeriodID,
						toPeriodID,
						new [] { nameof(APRegister.docType) })
				))
				.Where(tuple => (tuple.ReportData?.GetRowCount() ?? 0) > 0)
				.ToList();
	}
}
