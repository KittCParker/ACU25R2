using PX.Data;
using PX.Data.BQL;
using System;

namespace PX.Objects.PM.DAC
{
	public class DateSensitivePMBudgetKeysProjectionContainer
	{
		// This projection represents the final unified set of unique, date-sensitive project budget keys.
		/// <exclude/>
		[Serializable]
		[PXCacheName("Date-Sensitive Project Budget Keys Projection")]
		[PXProjection(typeof(
			MappedSelect<
				DateSensitivePMBudgetKeysProjection,
				From<
					DateSensitiveBudgetKeysSource,
					Union<DateSensitiveActualKeysSource>
				>
			>
		), Persistent = false)]
		public class DateSensitivePMBudgetKeysProjection : PXBqlTable, IBqlTable
		{
			#region ProjectID
			[PXDBInt(IsKey = true)]
			[PXUIField(DisplayName = "Project")]
			public virtual int? ProjectID { get; set; }
			public abstract class projectID : BqlInt.Field<projectID> { }
			#endregion

			#region TaskID
			[PXDBInt(IsKey = true)]
			[PXUIField(DisplayName = "Project Task")]
			public virtual int? TaskID { get; set; }
			public abstract class taskID : BqlInt.Field<taskID> { }
			#endregion

			#region AccountGroupID
			[PXDBInt(IsKey = true)]
			[PXUIField(DisplayName = "Account Group")]
			public virtual int? AccountGroupID { get; set; }
			public abstract class accountGroupID : BqlInt.Field<accountGroupID> { }
			#endregion

			#region CostCodeID
			[PXDBInt(IsKey = true)]
			[PXUIField(DisplayName = "Cost Code")]
			public virtual int? CostCodeID { get; set; }
			public abstract class costCodeID : BqlInt.Field<costCodeID> { }
			#endregion

			#region InventoryID
			[PXDBInt(IsKey = true)]
			[PXUIField(DisplayName = "Inventory Item")]
			public virtual int? InventoryID { get; set; }
			public abstract class inventoryID : BqlInt.Field<inventoryID> { }
			#endregion

			#region Date
			[PXDBDate(IsKey = true)]
			[PXUIField(DisplayName = "Date")]
			public virtual DateTime? Date { get; set; }
			public abstract class date : BqlDateTime.Field<date> { }
			#endregion
		}
	}

	// A virtual DAC to hold the unified, date-sensitive key structure from both budget and actual history.
	// This DAC serves as the target for the MappedSelect operation.
	/// <exclude/>
	[Serializable]
	[PXVirtual]
	[PXHidden]
	[PXCacheName("Date-Sensitive Project Unique Keys")]
	public class DateSensitiveProjectBudgetKeys : PXBqlTable, IBqlTable
	{
		#region ProjectID
		[PXDBInt(IsKey = true)]
		public virtual int? ProjectID { get; set; }
		public abstract class projectID : BqlInt.Field<projectID> { }
		#endregion

		#region TaskID
		[PXDBInt(IsKey = true)]
		public virtual int? TaskID { get; set; }
		public abstract class taskID : BqlInt.Field<taskID> { }
		#endregion

		#region AccountGroupID
		[PXDBInt(IsKey = true)]
		public virtual int? AccountGroupID { get; set; }
		public abstract class accountGroupID : BqlInt.Field<accountGroupID> { }
		#endregion

		#region CostCodeID
		[PXDBInt(IsKey = true)]
		public virtual int? CostCodeID { get; set; }
		public abstract class costCodeID : BqlInt.Field<costCodeID> { }
		#endregion

		#region InventoryID
		[PXDBInt(IsKey = true)]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion

		#region Date
		[PXDBDate(IsKey = true)]
		public virtual DateTime? Date { get; set; }
		public abstract class date : BqlDateTime.Field<date> { }
		#endregion
	}

	// Defines the field mapping from PMProjectBudgetHistory to the target DateSensitiveProjectBudgetKeys DAC.
	public class DateSensitiveBudgetHistoryMapper : BqlFieldMapper<PMProjectBudgetHistory, DateSensitiveProjectBudgetKeys> { }

	// Defines the field mapping from PMHistoryByDate to the target DateSensitiveProjectBudgetKeys DAC.
	public class DateSensitiveActualHistoryMapper : BqlFieldMapper<PMHistoryByDate, DateSensitiveProjectBudgetKeys>
	{
		// Default constructor to define the custom mapping.
		public DateSensitiveActualHistoryMapper()
		{
			Map<DateSensitiveProjectBudgetKeys.taskID.EqualTo<PMHistoryByDate.projectTaskID>>();
		}
	}

	// A BqlTableMapper that wraps PMProjectBudgetHistory and its field mapping logic.
	public class DateSensitiveBudgetKeysSource : BqlTableMapper<PMProjectBudgetHistory, DateSensitiveBudgetHistoryMapper> { }

	// A BqlTableMapper that wraps PMHistoryByDate and its field mapping logic.
	public class DateSensitiveActualKeysSource : BqlTableMapper<PMHistoryByDate, DateSensitiveActualHistoryMapper> { }
}
