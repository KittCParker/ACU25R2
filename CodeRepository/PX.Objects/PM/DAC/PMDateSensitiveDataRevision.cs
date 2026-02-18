using PX.Data;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents the Project Financial Vision filter on the Project Financial Vision (PM405000) form
	/// (which corresponds to the <see cref="ProjectDateSensitiveCostsInquiry"/> graph).
	/// </summary>
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PMDateSensitiveDataRevision : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The project identifier.
		/// </summary>
		[Project(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, Equal<False>>>), WarnIfCompleted = false, Required = true)]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region Period
		public abstract class period : PX.Data.BQL.BqlString.Field<period> { }

		/// <summary>
		/// The period type of the date sensitive data analysis.
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(ProjectDateSensitivePeriod.Year)]
		[PXUIField(DisplayName = "Period")]
		[ProjectDateSensitivePeriod.List]
		public virtual string Period
		{
			get;
			set;
		}
		#endregion

		#region AccountGroups
		public abstract class accountGroups : PX.Data.BQL.BqlString.Field<accountGroups> { }

		/// <summary>
		/// The account group type of the date sensitive data analysis.
		/// </summary>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(ProjectDateSensitiveAccountGroups.Expense)]
		[PXUIField(DisplayName = "Account Group Type")]
		[ProjectDateSensitiveAccountGroups.List]
		public virtual string AccountGroups
		{
			get;
			set;
		}
		#endregion

		#region StartDate
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }

		/// <summary>
		/// The start date of time range of the date sensitive data analysis.
		/// </summary>
		[PXDBDate]
		[PXUIField(DisplayName = "Start Date")]
		public virtual DateTime? StartDate
		{
			get;
			set;
		}
		#endregion

		#region EndDate
		public abstract class endDate : PX.Data.BQL.BqlDateTime.Field<endDate> { }

		/// <summary>
		/// The end date of time range of the date sensitive data analysis.
		/// </summary>
		[PXDBDate]
		[PXUIField(DisplayName = "End Date")]
		public virtual DateTime? EndDate
		{
			get;
			set;
		}
		#endregion

		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }

		/// <summary>
		/// The value of the filter by project task.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.TaskID" /> field.
		/// </value>
		[ProjectTask(typeof(PMDateSensitiveDataRevision.projectID), SkipDefaultTask = true, AllowNull = true)]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion

		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		/// <summary>
		/// The value of the filter by account group.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMAccountGroup.GroupID" /> field.
		/// </value>
		[AccountGroup(typeof(Where<Match<PMAccountGroup, Current<AccessInfo.userName>>.And<PMAccountGroup.type.IsEqual<accountGroups.FromCurrent>>>))]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <summary>
		/// The value of the filter by inventory group.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="IN.InventoryItem.InventoryID" /> field.
		/// </value>
		[PXDBInt]
		[PXUIField(DisplayName = "Inventory ID")]
		[PMInventorySelector(Filterable = true)]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <summary>
		/// The value of the filter by cost code.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostCode.CostCodeID" /> field.
		/// </value>
		[CostCode(Filterable = false, SkipVerification = true)]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion

		#region GroupByProjectTaskID
		public abstract class groupByProjectTaskID : PX.Data.BQL.BqlBool.Field<groupByProjectTaskID> { }

		/// <summary>
		/// A Boolean value that indicates whether the data should be grouped by project task.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Group by Project Task")]
		public virtual bool? GroupByProjectTaskID
		{
			get;
			set;
		}
		#endregion

		#region GroupByProjectTaskID
		public abstract class groupByAccountGroupID : PX.Data.BQL.BqlBool.Field<groupByAccountGroupID> { }

		/// <summary>
		/// A Boolean value that indicates whether the data should be grouped by account group.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Group by Account Group")]
		public virtual bool? GroupByAccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region GroupByInventoryID
		public abstract class groupByInventoryID : PX.Data.BQL.BqlBool.Field<groupByInventoryID> { }

		/// <summary>
		/// A Boolean value that indicates whether the data should be grouped by inventory item.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Group by Inventory ID")]
		public virtual bool? GroupByInventoryID
		{
			get;
			set;
		}
		#endregion

		#region GroupByCostCodeID
		public abstract class groupByCostCodeID : PX.Data.BQL.BqlBool.Field<groupByCostCodeID> { }

		/// <summary>
		/// A Boolean value that indicates whether the data should be grouped by cost code.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Group by Cost Code", FieldClass = CostCodeAttribute.COSTCODE)]
		public virtual bool? GroupByCostCodeID
		{
			get;
			set;
		}
		#endregion
	}

	public class ProjectDateSensitivePeriod
	{
		public static readonly string[] Values =
		{
			Day,
			Month,
			Quarter,
			Year
		};

		public static readonly string[] Labels =
		{
			Messages.Day,
			Messages.Month,
			Messages.Quarter,
			Messages.Year
		};

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(Values, Labels) { }
		}

		public const string Day = "D";
		public const string Month = "M";
		public const string Quarter = "Q";
		public const string Year = "Y";
	}

	public class ProjectDateSensitiveAccountGroups
	{
		public const string Expense = GL.AccountType.Expense;
		public const string Revenue = GL.AccountType.Income;

		public static readonly string[] Values =
		{
			Expense,
			Revenue
		};

		public static readonly string[] Labels =
		{
			Messages.AccountGroupTypeExpense,
			Messages.AccountGroupTypeRevenue,
		};

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(Values, Labels) { }
		}
	}
}
