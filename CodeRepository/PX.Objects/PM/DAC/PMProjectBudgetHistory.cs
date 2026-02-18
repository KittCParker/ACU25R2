using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;
using PX.Objects.CM.Extensions;
using System;

#nullable enable

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of the project budget history by date.
	/// </summary>
	[PXCacheName(Messages.PMProjectBudgetHistory)]
	public class PMProjectBudgetHistory : PXBqlTable, IBqlTable, IProjectFilter, IQuantify
	{
		#region Keys

		public class PK : PrimaryKeyOf<PMProjectBudgetHistory>.By<projectID, date, taskID, accountGroupID, costCodeID, inventoryID, changeOrderRefNbr>
		{
			public static PMProjectBudgetHistory Find(PXGraph graph, int? projectID, DateTime? date, int? taskID, int? accountGroupID, int? costCodeID, int? inventoryID, String changeOrderRefNbr, PKFindOptions options = PKFindOptions.None) => FindBy(graph, projectID, date, taskID, accountGroupID, costCodeID, inventoryID, changeOrderRefNbr, options);
		}

		public static class FK
		{
			public class Project : PMProject.PK.ForeignKeyOf<PMProjectBudgetHistory>.By<projectID> { }

			public class ProjectTask : PMTask.PK.ForeignKeyOf<PMProjectBudgetHistory>.By<projectID, taskID> { }

			public class AccountGroup : PMAccountGroup.PK.ForeignKeyOf<PMProjectBudgetHistory>.By<accountGroupID> { }

			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<PMProjectBudgetHistory>.By<inventoryID> { }

			public class CostCode : PMCostCode.PK.ForeignKeyOf<PMProjectBudgetHistory>.By<costCodeID> { }

		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		/// <summary>
		/// The project transaction date.
		/// </summary>
		[PXDBDate(IsKey = true)]
		public virtual DateTime? Date { get; set; }
		#endregion
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The <see cref="PMProject">project</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		///
		[PXParent(typeof(SelectFrom<PMProject>.
			Where<PMProject.contractID.IsEqual<PMProjectBudgetHistory.projectID.FromCurrent>>))]
		[PXDefault]
		[Project(typeof(Where<PMProject.nonProject, Equal<False>, And<PMProject.baseType, Equal<CT.CTPRType.project>>>), IsKey = true)]
		public virtual int? ProjectID { get; set; }
		#endregion
		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		/// <summary>
		/// The <see cref="PMTask">project task</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.taskID"/> field.
		/// </value>
		///
		[PXParent(typeof(Select<PMTask, Where<PMTask.projectID, Equal<Current<projectID>>, And<PMTask.taskID, Equal<Current<taskID>>>>>))]
		[ProjectTask(typeof(projectID), IsKey = true)]
		[PXForeignReference(typeof(CompositeKey<Field<projectID>.IsRelatedTo<PMTask.projectID>, Field<taskID>.IsRelatedTo<PMTask.taskID>>))]
		public virtual int? TaskID { get; set; }

		#endregion
		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		/// <summary>
		/// The <see cref="PMAccountGroup">project account group</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMAccountGroup.GroupID"/> field.
		/// </value>
		///
		[PXDefault]
		[AccountGroupAttribute(IsKey = true)]
		[PXForeignReference(typeof(Field<accountGroupID>.IsRelatedTo<PMAccountGroup.groupID>))]
		public virtual int? AccountGroupID { get; set; }
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <summary>
		/// The <see cref="IN.InventoryItem">inventory item</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="IN.InventoryItem.InventoryID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		[PMInventorySelector]
		[PXDefault]
		[PXForeignReference(typeof(Field<inventoryID>.IsRelatedTo<PX.Objects.IN.InventoryItem.inventoryID>))]
		public virtual int? InventoryID { get; set; }
		#endregion
		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <summary>
		/// The <see cref="PMCostCode">cost code</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostCode.CostCodeID"/> field.
		/// </value>
		[PXForeignReference(typeof(Field<costCodeID>.IsRelatedTo<PMCostCode.costCodeID>))]
		[CostCode(null, typeof(taskID), null, typeof(accountGroupID), true, IsKey = true, Filterable = false, SkipVerification = true)]
		[PXDefault]
		public virtual int? CostCodeID { get; set; }
		#endregion
		#region ChangeOrderRefNbr

		public abstract class changeOrderRefNbr : PX.Data.BQL.BqlString.Field<changeOrderRefNbr> { }
		/// <summary>
		/// The reference number of the related <see cref="PMChangeOrder">change order</see>.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMChangeOrder.RefNbr"/> field.
		/// </value>
		[PXDBString(15, IsKey = true)]
		public virtual String ChangeOrderRefNbr { get; set; }
		#endregion

		#region Type
		public abstract class type : PX.Data.BQL.BqlInt.Field<type> { }

		/// <inheritdoc cref="PMBudget.Type"/>
		[PXDBString(1, IsFixed = true)]
		[PMAccountType.List]
		public virtual string Type { get; set; }
		#endregion
		#region CuryInfoID
		public abstract class curyInfoID : PX.Data.BQL.BqlLong.Field<curyInfoID> { }

		/// <summary>
		/// The identifier of the <see cref="CurrencyInfo">currency info</see> object associated with the budget history line.
		/// </summary>
		[PXDBLong]
		[CurrencyInfo(typeof(PMProject.curyInfoID))]
		public virtual long? CuryInfoID
		{
			get;
			set;
		}
		#endregion
		#region UOM
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM>
		{
		}

		/// <summary>
		/// The <see cref="INUnit">unit of measure</see> of the budget line.
		/// </summary>
		[PXDefault(typeof(Search<
			InventoryItem.baseUnit,
			Where<InventoryItem.inventoryID, Equal<Current<PMBudget.inventoryID>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PMUnit(typeof(inventoryID))]
		public virtual String UOM
		{
			get;
			set;
		}
		#endregion

		#region RevisedBudgetQty
		public abstract class revisedBudgetQty : PX.Data.BQL.BqlDecimal.Field<revisedBudgetQty> { }

		/// <summary>
		/// Revised budget quantity.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? RevisedBudgetQty { get; set; }
		/// <exclude/>
		public virtual decimal? Qty {
			get { return RevisedBudgetQty; }
			set { RevisedBudgetQty = value; }
		}
		#endregion
		#region RevisedBudgetAmt
		public abstract class revisedBudgetAmt : PX.Data.BQL.BqlDecimal.Field<revisedBudgetAmt> { }

		/// <summary>
		/// Revised budget amount in the base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Amount", Enabled = false)]
		public virtual decimal? RevisedBudgetAmt { get; set; }
		#endregion
		#region CuryRevisedBudgetAmt
		public abstract class curyRevisedBudgetAmt : PX.Data.BQL.BqlDecimal.Field<curyRevisedBudgetAmt> { }

		/// <summary>
		/// Revised budget amount in the project currency.
		/// </summary>
		[PXDBCurrency(typeof(curyInfoID), typeof(revisedBudgetAmt))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Amount", Enabled = false)]
		public virtual decimal? CuryRevisedBudgetAmt { get; set; }
		#endregion
	}

	[PXHidden]
	[PMProjectBudgetHistoryAccum]
	public class PMProjectBudgetHistoryAccum : PMProjectBudgetHistory
	{
		#region Date
		public new abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		[PXDBDate(IsKey = true)]
		public override DateTime? Date { get; set; }
		#endregion
		#region ProjectID
		public new abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PXDefault]
		[PXDBInt(IsKey = true)]
		public override int? ProjectID { get; set; }
		#endregion
		#region TaskID
		public new abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }

		[PXDefault]
		[PXDBInt(IsKey = true)]
		public override int? TaskID { get; set; }

		#endregion
		#region AccountGroupID
		public new abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		[PXDefault]
		[PXDBInt(IsKey = true)]
		public override int? AccountGroupID { get; set; }
		#endregion
		#region InventoryID
		public new abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? InventoryID { get; set; }
		#endregion
		#region CostCodeID
		public new abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? CostCodeID { get; set; }
		#endregion
		#region ChangeOrderRefNbr
		public new abstract class changeOrderRefNbr : PX.Data.BQL.BqlString.Field<changeOrderRefNbr> { }
		[PXDBString(15, IsKey = true)]
		public override String ChangeOrderRefNbr { get; set; }
		#endregion

	}

	public class ProjectBudgetHistoryChangeOrderRef
	{
		public const string Empty = "X";

		public class empty : PX.Data.BQL.BqlString.Constant<empty>
		{
			public empty() : base(Empty) {; }
		}
	}
}
