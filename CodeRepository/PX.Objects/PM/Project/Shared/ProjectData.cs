using PX.Data;
using PX.Objects.CM.Extensions;
using PX.Objects.CS;
using System;

namespace PX.Objects.PM
{
	/// <exclude/>
	[Serializable]
	[PXCacheName(Messages.PMProjectBalance)]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PMProjectBalanceRecord : PXBqlTable, IBqlTable
	{
		public const int EmptyInventoryID = 0;

		#region RecordID
		public abstract class recordID : PX.Data.BQL.BqlInt.Field<recordID> { }
		protected Int32? _RecordID;
		[PXInt(IsKey = true)]
		public virtual Int32? RecordID
		{
			get
			{
				return this._RecordID;
			}
			set
			{
				this._RecordID = value;
			}
		}
		#endregion
		#region AccountGroup
		public abstract class accountGroup : PX.Data.BQL.BqlString.Field<accountGroup> { }
		protected string _AccountGroup;
		[PXString]
		[PXUIField(DisplayName = "Account Group")]
		public virtual string AccountGroup
		{
			get
			{
				return this._AccountGroup;
			}
			set
			{
				this._AccountGroup = value;
			}
		}
		#endregion
		#region SortOrder
		public abstract class sortOrder : PX.Data.BQL.BqlInt.Field<sortOrder> { }
		protected Int32? _SortOrder;
		[PXInt()]
		public virtual Int32? SortOrder
		{
			get
			{
				return this._SortOrder;
			}
			set
			{
				this._SortOrder = value;
			}
		}
		#endregion

		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		protected String _Description;
		[PXString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Description")]
		public virtual String Description
		{
			get
			{
				return this._Description;
			}
			set
			{
				this._Description = value;
			}
		}
		#endregion
		#region CuryAmount
		public abstract class curyAmount : PX.Data.BQL.BqlDecimal.Field<curyAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(amount))]
		[PXUIField(DisplayName = "Original Budgeted Amount")]
		public virtual Decimal? CuryAmount
		{
			get;
			set;
		}
		#endregion
		#region Amount
		public abstract class amount : PX.Data.BQL.BqlDecimal.Field<amount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Original Budgeted Amount in Base Currency")]
		public virtual Decimal? Amount
		{
			get;
			set;
		}
		#endregion

		#region CuryDraftCOAmount
		public abstract class curyDraftCOAmount : PX.Data.BQL.BqlDecimal.Field<curyDraftCOAmount>
		{
		}

		[PXCurrency(typeof(PMProject.curyInfoID), typeof(draftCOAmount))]
		[PXUIField(DisplayName = "Potential CO Amount")]
		public virtual Decimal? CuryDraftCOAmount
		{
			get;
			set;
		}
		#endregion
		#region DraftCOAmount
		public abstract class draftCOAmount : PX.Data.BQL.BqlDecimal.Field<draftCOAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Potential CO Amount in Base Currency")]
		public virtual Decimal? DraftCOAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryBudgetedCOAmount
		public abstract class curyBudgetedCOAmount : PX.Data.BQL.BqlDecimal.Field<curyBudgetedCOAmount>
		{
		}

		[PXCurrency(typeof(PMProject.curyInfoID), typeof(budgetedCOAmount))]
		[PXUIField(DisplayName = "Budgeted CO Amount")]
		public virtual Decimal? CuryBudgetedCOAmount
		{
			get;
			set;
		}
		#endregion
		#region BudgetedCOAmount
		public abstract class budgetedCOAmount : PX.Data.BQL.BqlDecimal.Field<budgetedCOAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Budgeted CO Amount in Base Currency")]
		public virtual Decimal? BudgetedCOAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryRevisedAmount
		public abstract class curyRevisedAmount : PX.Data.BQL.BqlDecimal.Field<curyRevisedAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(revisedAmount))]
		[PXUIField(DisplayName = "Revised Budgeted Amount")]
		public virtual Decimal? CuryRevisedAmount
		{
			get;
			set;
		}
		#endregion
		#region RevisedAmount
		public abstract class revisedAmount : PX.Data.BQL.BqlDecimal.Field<revisedAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Revised Budgeted Amount")]
		public virtual Decimal? RevisedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmount
		public abstract class curyActualAmount : PX.Data.BQL.BqlDecimal.Field<curyActualAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(baseActualAmount))]
		[PXUIField(DisplayName = "Actual Amount", Enabled = false)]
		public virtual Decimal? CuryActualAmount
		{
			get;
			set;
		}
		#endregion
		#region ActualAmount
		public abstract class actualAmount : PX.Data.BQL.BqlDecimal.Field<actualAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Hist. Actual Amount in Base Currency", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		public virtual Decimal? ActualAmount
		{
			get;
			set;
		}
		#endregion
		#region BaseActualAmount
		public abstract class baseActualAmount : PX.Data.BQL.BqlDecimal.Field<baseActualAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Actual Amount", Enabled = false)]
		public virtual Decimal? BaseActualAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryInclTaxAmount
		public new abstract class curyInclTaxAmount : PX.Data.BQL.BqlDecimal.Field<curyInclTaxAmount>
		{
		}

		/// <summary>
		/// The inclusive tax amount in project currency calculated from data <see cref="ARTran.CuryTaxAmt"/>.
		/// </summary>
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(inclTaxAmount))]
		[PXUIField(DisplayName = "Inclusive Tax Amount", Visible = false, Enabled = false)]
		public virtual Decimal? CuryInclTaxAmount
		{
			get;
			set;
		}
		#endregion
		#region InclTaxAmount
		public new abstract class inclTaxAmount : PX.Data.BQL.BqlDecimal.Field<inclTaxAmount>
		{
		}

		/// <summary>
		/// The inclusive tax amount in the base currency calculated from data <see cref="ARTran.TaxAmt"/>.
		/// </summary>
		[PXBaseCury]
		[PXUIField(DisplayName = "Inclusive Tax Amount in Base Currency", Visible = false, Enabled = false)]
		public virtual decimal? InclTaxAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryCommittedAmount
		public abstract class curyCommittedAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(committedAmount))]
		[PXUIField(DisplayName = "Revised Committed Amount", Enabled = false)]
		public virtual Decimal? CuryCommittedAmount
		{
			get;
			set;
		}
		#endregion
		#region CommittedAmount
		public abstract class committedAmount : PX.Data.BQL.BqlDecimal.Field<committedAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Revised Committed Amount in Base Currency", Enabled = false)]
		public virtual Decimal? CommittedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryCommittedOpenAmount
		public abstract class curyCommittedOpenAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedOpenAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(committedOpenAmount))]
		[PXUIField(DisplayName = "Committed Open Amount", Enabled = false)]
		public virtual Decimal? CuryCommittedOpenAmount
		{
			get;
			set;
		}
		#endregion
		#region CommittedOpenAmount
		public abstract class committedOpenAmount : PX.Data.BQL.BqlDecimal.Field<committedOpenAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Committed Open Amount in Base Currency", Enabled = false)]
		public virtual Decimal? CommittedOpenAmount
		{
			get;
			set;
		}
		#endregion
		#region CuryCommittedInvoicedAmount
		public abstract class curyCommittedInvoicedAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedInvoicedAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(committedInvoicedAmount))]
		[PXUIField(DisplayName = "Committed Invoiced Amount", Enabled = false)]
		public virtual Decimal? CuryCommittedInvoicedAmount
		{
			get;
			set;
		}
		#endregion
		#region CommittedInvoicedAmount
		public abstract class committedInvoicedAmount : PX.Data.BQL.BqlDecimal.Field<committedInvoicedAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Committed Invoiced Amount in Base Currency", Enabled = false)]
		public virtual Decimal? CommittedInvoicedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryOriginalCommittedAmount
		public abstract class curyOriginalCommittedAmount : PX.Data.BQL.BqlDecimal.Field<curyOriginalCommittedAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(originalCommittedAmount))]
		[PXUIField(DisplayName = "Original Committed Amount")]
		public virtual Decimal? CuryOriginalCommittedAmount
		{
			get;
			set;
		}
		#endregion
		#region OriginalCommittedAmount
		public abstract class originalCommittedAmount : PX.Data.BQL.BqlDecimal.Field<originalCommittedAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Original Committed Amount in Base Currency")]
		public virtual Decimal? OriginalCommittedAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryCommittedCOAmount
		public abstract class curyCommittedCOAmount : PX.Data.BQL.BqlDecimal.Field<curyCommittedCOAmount>
		{
		}
		[PXCurrency(typeof(PMProject.curyInfoID), typeof(committedCOAmount))]
		[PXUIField(DisplayName = "Committed CO Amount")]
		public virtual Decimal? CuryCommittedCOAmount
		{
			get;
			set;
		}
		#endregion
		#region CommittedCOAmount
		public abstract class committedCOAmount : PX.Data.BQL.BqlDecimal.Field<committedCOAmount> { }
		[PXBaseCury]
		[PXUIField(DisplayName = "Committed CO Amount in Base Currency")]
		public virtual Decimal? CommittedCOAmount
		{
			get;
			set;
		}
		#endregion

		#region CuryActualPlusOpenCommittedAmount
		public abstract class curyActualPlusOpenCommittedAmount : PX.Data.BQL.BqlDecimal.Field<curyActualPlusOpenCommittedAmount>
		{
		}

		[PXCurrency(typeof(PMProject.curyInfoID), typeof(actualPlusOpenCommittedAmount))]
		[PXUIField(DisplayName = "Actual + Open Committed Amount", Enabled = false)]
		public virtual decimal? CuryActualPlusOpenCommittedAmount
		{
			get
			{
				if (CuryActualAmount.HasValue || CuryInclTaxAmount.HasValue || CuryCommittedOpenAmount.HasValue)
					return CuryActualAmount.GetValueOrDefault() + CuryInclTaxAmount.GetValueOrDefault() + CuryCommittedOpenAmount.GetValueOrDefault();

				return null;
			}
		}
		#endregion
		#region ActualPlusOpenCommittedAmount
		public abstract class actualPlusOpenCommittedAmount : PX.Data.BQL.BqlDecimal.Field<actualPlusOpenCommittedAmount> { }

		[PXBaseCury]
		[PXUIField(DisplayName = "Actual + Open Committed Amount in Base Currency", Enabled = false)]
		public virtual decimal? ActualPlusOpenCommittedAmount
		{
			get
			{
				if (ActualAmount.HasValue || CommittedOpenAmount.HasValue)
					return ActualAmount.GetValueOrDefault() + CommittedOpenAmount.GetValueOrDefault();

				return null;
			}
		}
		#endregion
		#region CuryVarianceAmount
		public abstract class curyVarianceAmount : PX.Data.BQL.BqlDecimal.Field<curyVarianceAmount>
		{
		}

		[PXCurrency(typeof(PMProject.curyInfoID), typeof(varianceAmount))]
		[PXUIField(DisplayName = "Variance Amount", Enabled = false)]
		public virtual decimal? CuryVarianceAmount
		{
			get
			{
				if (CuryRevisedAmount.HasValue || CuryActualPlusOpenCommittedAmount.HasValue)
					return CuryRevisedAmount.GetValueOrDefault() - CuryActualPlusOpenCommittedAmount.GetValueOrDefault();

				return null;
			}
		}
		#endregion
		#region VarianceAmount
		public abstract class varianceAmount : PX.Data.BQL.BqlDecimal.Field<varianceAmount> { }

		[PXBaseCury]
		[PXUIField(DisplayName = "Variance Amount", Enabled = false)]
		public virtual decimal? VarianceAmount
		{
			get
			{
				if (RevisedAmount.HasValue || ActualPlusOpenCommittedAmount.HasValue)
					return RevisedAmount.GetValueOrDefault() - ActualPlusOpenCommittedAmount.GetValueOrDefault();

				return null;
			}
		}
		#endregion


		#region Performance
		public abstract class performance : PX.Data.BQL.BqlDecimal.Field<performance> { }
		protected decimal? _Performance;
		[PXDecimal(2)]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Performance (%)", Enabled = false)]
		public virtual decimal? Performance
		{
			get
			{
				if (!CuryRevisedAmount.HasValue)
					return null;

				if (CuryRevisedAmount != 0)
					return (CuryActualAmount.GetValueOrDefault() + CuryInclTaxAmount.GetValueOrDefault()) / CuryRevisedAmount.GetValueOrDefault() * 100m;

				return 0.0m;
			}
		}
		#endregion
	}

	/// <exclude/>
	[PXCacheName(Messages.CostBudgetFilter)]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class CostBudgetFilter : PXBqlTable, IBqlTable
	{
		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		protected Int32? _ProjectTaskID;
		[ProjectTask(typeof(PMProject.contractID), AlwaysEnabled = true, DirtyRead = true)]
		public virtual Int32? ProjectTaskID
		{
			get
			{
				return this._ProjectTaskID;
			}
			set
			{
				this._ProjectTaskID = value;
			}
		}
		#endregion
		#region GroupByTask
		public abstract class groupByTask : PX.Data.BQL.BqlBool.Field<groupByTask> { }
		[PXDBBool()]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Group by Task")]
		public virtual Boolean? GroupByTask
		{
			get;
			set;
		}
		#endregion
	}

	/// <exclude/>
	[PXCacheName(Messages.RevenueBudgetFilter)]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class RevenueBudgetFilter : PXBqlTable, IBqlTable
	{
		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		protected Int32? _ProjectTaskID;
		[ProjectTask(typeof(PMProject.contractID), AlwaysEnabled = true, DirtyRead = true)]
		public virtual Int32? ProjectTaskID
		{
			get
			{
				return this._ProjectTaskID;
			}
			set
			{
				this._ProjectTaskID = value;
			}
		}
		#endregion
		#region GroupByTask
		public abstract class groupByTask : PX.Data.BQL.BqlBool.Field<groupByTask> { }
		[PXDBBool()]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Group by Task")]
		public virtual Boolean? GroupByTask
		{
			get;
			set;
		}
		#endregion
		#region CuryAmountToInvoiceTotal
		public abstract class curyAmountToInvoiceTotal : PX.Data.BQL.BqlDecimal.Field<curyAmountToInvoiceTotal> { }
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(RevenueBudgetFilter.amountToInvoiceTotal))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Pending Invoice Amount Total")]
		public virtual decimal? CuryAmountToInvoiceTotal
		{
			get;
			set;
		}
		#endregion
		#region AmountToInvoiceTotal
		public abstract class amountToInvoiceTotal : PX.Data.BQL.BqlDecimal.Field<amountToInvoiceTotal> { }
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Pending Invoice Amount Total in Base Currency")]
		public virtual decimal? AmountToInvoiceTotal
		{
			get;
			set;
		}
		#endregion
	}
}
