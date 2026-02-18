using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of the project transaction history by date.
	/// The line contains actual <see cref="PMTran">project transaction</see> values aggregated by project key that are used in the date-sensitive cost analysis. 
	/// </summary>
	[PXCacheName(Messages.PMHistoryByDate)]
	[Serializable]
	public class PMHistoryByDate : PXBqlTable, IBqlTable, IProjectFilter
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMHistoryByDate>.By<projectID, projectTaskID, accountGroupID, inventoryID, costCodeID, date, periodID>
		{
			public static PMHistoryByDate Find(
				PXGraph graph,
				int? projectID,
				int? projectTaskID,
				int? accountGroupID,
				int? inventoryID,
				int? costCodeID,
				DateTime? date,
				string periodID,
				PKFindOptions options = PKFindOptions.None) => FindBy(graph, projectID, projectTaskID, accountGroupID, inventoryID, costCodeID, date, periodID, options);
		}

		public static class FK
		{
			public class Project : PMProject.PK.ForeignKeyOf<PMHistoryByDate>.By<projectID> { }

			public class ProjectTask : PMTask.PK.ForeignKeyOf<PMHistoryByDate>.By<projectID, projectTaskID> { }

			public class AccountGroup : PMAccountGroup.PK.ForeignKeyOf<PMHistoryByDate>.By<accountGroupID> { }

			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<PMHistoryByDate>.By<inventoryID> { }

			public class CostCode : PMCostCode.PK.ForeignKeyOf<PMHistoryByDate>.By<costCodeID> { }
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The <see cref="PMProject">project</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }

		/// <summary>
		/// The <see cref="PMTask">project task</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.taskID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}

		/// <exclude/>
		public int? TaskID => ProjectTaskID;
		#endregion

		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		/// <summary>
		/// The <see cref="PMAccountGroup">project account group</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMAccountGroup.GroupID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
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
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <summary>
		/// The <see cref="PMCostCode">project cost code</see> of the project transaction.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostCode.CostCodeID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		/// <summary>
		/// The project transaction date.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTran.Date"/> field.
		/// </value>
		[PXDBDate(IsKey = true)]
		public virtual DateTime? Date
		{
			get;
			set;
		}
		#endregion

		#region PeriodID
		public abstract class periodID : PX.Data.BQL.BqlString.Field<periodID> { }

		/// <summary>
		/// The financial period.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="GL.FinPeriods.TableDefinition.FinPeriod.FinPeriodID"/> field.
		/// </value>
		[GL.FinPeriodID(IsKey = true)]
		public virtual string PeriodID
		{
			get;
			set;
		}
		#endregion

		#region Year
		public abstract class year : PX.Data.BQL.BqlInt.Field<year> { }

		/// <summary>
		/// The year of the <see cref="Date"/>.
		/// </summary>
		[PXDBInt]
		[PXFormula(typeof(DatePart<DatePart.year, date>))]
		public int? Year { get; set; }
		#endregion

		#region Quarter
		public abstract class quarter : PX.Data.BQL.BqlInt.Field<quarter> { }

		/// <summary>
		/// The quarter of the <see cref="Year"/>.
		/// </summary>
		[PXDBInt]
		[PMQuartetOfTheYear(typeof(date))]
		public int? Quarter { get; set; }
		#endregion

		#region Month
		public abstract class month : PX.Data.BQL.BqlInt.Field<month> { }

		/// <summary>
		/// The month of the <see cref="Date"/>.
		/// </summary>
		[PXDBInt]
		[PXFormula(typeof(DatePart<DatePart.month, date>))]
		public int? Month { get; set; }
		#endregion

		#region Week
		public abstract class week : PX.Data.BQL.BqlInt.Field<week> { }

		/// <summary>
		/// The week of the <see cref="Month"/>.
		/// </summary>
		[PXDBInt]
		[PMWeekOfTheMonth(typeof(date))]
		public int? Week { get; set; }
		#endregion

		#region WeekOfYear
		public abstract class weekOfYear : PX.Data.BQL.BqlInt.Field<weekOfYear> { }

		/// <summary>
		/// The week of the <see cref="Year"/>.
		/// </summary>
		[PXDBInt]
		[PMWeekOfTheYear(typeof(date))]
		public int? WeekOfYear { get; set; }
		#endregion

		#region Day
		public abstract class day : PX.Data.BQL.BqlInt.Field<day> { }

		/// <summary>
		/// The day of the <see cref="Date"/>.
		/// </summary>
		[PXDBInt]
		[PXFormula(typeof(DatePart<DatePart.day, date>))]
		public int? Day { get; set; }
		#endregion

		#region ActualQty
		public abstract class actualQty : PX.Data.BQL.BqlDecimal.Field<actualQty> { }

		/// <summary>
		/// The total quantity of the corresponding project transactions.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? ActualQty
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmount
		public abstract class curyActualAmount : PX.Data.BQL.BqlDecimal.Field<curyActualAmount> { }

		/// <summary>
		/// The total amount of the corresponding project transactions.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Amount", Enabled = false)]
		public virtual decimal? CuryActualAmount
		{
			get;
			set;
		}
		#endregion

		#region ActualAmount
		public abstract class actualAmount : PX.Data.BQL.BqlDecimal.Field<actualAmount> { }

		/// <summary>
		/// The <see cref="CuryActualAmount">actual amount</see> in the base currency.
		/// </summary>
		[PXDBDecimal]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? ActualAmount
		{
			get;
			set;
		}
		#endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp()]
		public virtual byte[] tstamp
		{
			get;
			set;
		}
		#endregion

		#region GroupID
		public abstract class groupID : PX.Data.BQL.BqlInt.Field<groupID> { }

		/// <exclude/>
		[PXInt]
		[PXUnboundDefault(0)]
		public virtual int? GroupID
		{
			get;
			set;
		}
		#endregion
	}

	/// <exclude/>
	[PXBreakInheritance]
	[PMHistoryByDateAccum]
	[Serializable]
	[PXHidden]
	public class PMHistoryByDateAccum : PMHistoryByDate
	{
		#region ProjectID
		public new abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PXDBInt(IsKey = true)]
		public override int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region ProjectTaskID
		public new abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }

		[PXDBInt(IsKey = true)]
		public override int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion

		#region AccountGroupID
		public new abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		[PXDBInt(IsKey = true)]
		public override int? AccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		public new abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		[PXDBInt(IsKey = true)]
		public override int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region CostCodeID
		public new abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		[PXDBInt(IsKey = true)]
		public override int? CostCodeID
		{
			get;
			set;
		}
		#endregion

		#region Date
		public new abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		[PXDBDate(IsKey = true)]
		[PXDBDefault]
		public override DateTime? Date
		{
			get;
			set;
		}
		#endregion

		#region PeriodID
		public new abstract class periodID : PX.Data.BQL.BqlString.Field<periodID> { }

		[GL.FinPeriodID(IsKey = true)]
		public override string PeriodID
		{
			get;
			set;
		}
		#endregion
	}

	public class PMHistoryByDateAccumAttribute : PXAccumulatorAttribute
	{
		public PMHistoryByDateAccumAttribute()
		{
			base._SingleRecord = true;
		}

		protected override bool PrepareInsert(PXCache sender, object row, PXAccumulatorCollection columns)
		{
			if (!base.PrepareInsert(sender, row, columns))
			{
				return false;
			}

			PMHistoryByDate item = (PMHistoryByDate)row;

			columns.Update<PMHistoryByDate.actualQty>(item.ActualQty, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMHistoryByDate.curyActualAmount>(item.CuryActualAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMHistoryByDate.actualAmount>(item.ActualAmount, PXDataFieldAssign.AssignBehavior.Summarize);
			columns.Update<PMHistoryByDate.year>(item.Year, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMHistoryByDate.quarter>(item.Quarter, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMHistoryByDate.month>(item.Month, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMHistoryByDate.week>(item.Week, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMHistoryByDate.weekOfYear>(item.WeekOfYear, PXDataFieldAssign.AssignBehavior.Initialize);
			columns.Update<PMHistoryByDate.day>(item.Day, PXDataFieldAssign.AssignBehavior.Initialize);

			return true;
		}
	}
}
