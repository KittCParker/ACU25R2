using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CM.Extensions;
using PX.Objects.CR;
using PX.Objects.IN;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a line of the project financial vision.
	/// The records of this type are created dynamically through the Project Financial Vision (PM405000) form
	/// (which corresponds to the <see cref="ProjectDateSensitiveCostsInquiry"/> graph).
	/// </summary>
	[PXCacheName(Messages.PMProjectFinancialVisionLine)]
	[PXPrimaryGraph(typeof(ProjectDateSensitiveCostsInquiry))]
	[Serializable]
	public class PMDateSensitiveDataRevisionLine : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMDateSensitiveDataRevisionLine>.By<projectID, curveID, pointNumber>
		{
			public static PMDateSensitiveDataRevisionLine Find(
				PXGraph graph,
				int? projectID,
				string curveID,
				int? pointNumber,
				PKFindOptions options = PKFindOptions.None) => FindBy(graph, projectID, curveID, pointNumber, options);
		}

		public static class FK
		{
			public class Project : PMProject.PK.ForeignKeyOf<PMDateSensitiveDataRevisionLine>.By<projectID> { }

			public class ProjectTask : PMTask.PK.ForeignKeyOf<PMDateSensitiveDataRevisionLine>.By<projectID, projectTaskID> { }

			public class AccountGroup : PMAccountGroup.PK.ForeignKeyOf<PMDateSensitiveDataRevisionLine>.By<accountGroupID> { }

			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<PMDateSensitiveDataRevisionLine>.By<inventoryID> { }

			public class CostCode : PMCostCode.PK.ForeignKeyOf<PMDateSensitiveDataRevisionLine>.By<costCodeID> { }
		}
		#endregion

		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		/// <summary>
		/// The project identifier.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDefault(typeof(PMDateSensitiveDataRevisionLine.projectID))]
		public virtual int? ProjectID
		{
			get;
			set;
		}
		#endregion

		#region CurveID
		public abstract class curveID : PX.Data.BQL.BqlString.Field<curveID> { }

		/// <summary>
		/// The curve identifier.
		/// </summary>
		[PXDBString(IsKey = true)]
		public string CurveID { get; set; }
		#endregion

		#region PointNumber
		public abstract class pointNumber : PX.Data.BQL.BqlInt.Field<pointNumber> { }

		/// <summary>
		/// The point number.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXUIField(DisplayName = "Period Nbr.", Enabled = false)]
		public int? PointNumber { get; set; }
		#endregion

		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }

		/// <summary>
		/// The identifier of the project task to which corresponds the line.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMTask.TaskID" /> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(ProjectTaskAttribute.DimensionName, typeof(Search<PMTask.taskID, Where<PMTask.projectID, Equal<Current<projectID>>>>), typeof(PMTask.taskCD))]
		[PXUIField(DisplayName = "Project Task", Enabled = false)]
		public virtual int? ProjectTaskID
		{
			get;
			set;
		}
		#endregion

		#region AccountGroupID
		public abstract class accountGroupID : PX.Data.BQL.BqlInt.Field<accountGroupID> { }

		/// <summary>
		/// The identifier of the account group to which corresponds the line.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMAccountGroup.groupID" /> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(AccountGroupAttribute.DimensionName, typeof(Search<PMAccountGroup.groupID>), typeof(PMAccountGroup.groupCD))]
		[PXUIField(DisplayName = "Account Group", Enabled = false)]
		public virtual int? AccountGroupID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <summary>
		/// The identifier of the inventory item to which corresponds the line.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="InventoryItem.inventoryID" /> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(InventoryAttribute.DimensionName, typeof(Search<InventoryItem.inventoryID>), typeof(InventoryItem.inventoryCD))]
		[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion

		#region CostCodeID
		public abstract class costCodeID : PX.Data.BQL.BqlInt.Field<costCodeID> { }

		/// <summary>
		/// The identifier of the cost code to which corresponds the line.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMCostCode.costCodeID" /> field.
		/// </value>
		[PXDBInt]
		[PXDimensionSelector(CostCodeAttribute.COSTCODE, typeof(Search<PMCostCode.costCodeID>), typeof(PMCostCode.costCodeCD))]
		[PXUIField(DisplayName = "Cost Code", Enabled = false, FieldClass = CostCodeAttribute.COSTCODE)]
		public virtual int? CostCodeID
		{
			get;
			set;
		}
		#endregion

		#region Date
		public abstract class date : PX.Data.BQL.BqlDateTime.Field<date> { }

		/// <summary>
		/// The date to which corresponds the line.
		/// </summary>
		[PXDBDate]
		[PXUIField(DisplayName = "Date", Enabled = false)]
		public virtual DateTime? Date
		{
			get;
			set;
		}
		#endregion

		#region Year
		public abstract class year : PX.Data.BQL.BqlInt.Field<year> { }

		/// <summary>
		/// The year to which corresponds the line.
		/// </summary>
		[PXDBInt]
		[PXUIField(DisplayName = "Year", Enabled = false)]
		public int? Year { get; set; }
		#endregion

		#region Quarter
		public abstract class quarter : PX.Data.BQL.BqlInt.Field<quarter> { }

		/// <summary>
		/// The quarter of the <see cref="Year"/> to which corresponds the line.
		/// </summary>
		[PXDBInt]
		[PXUIField(DisplayName = "Quarter", Enabled = false)]
		public int? Quarter { get; set; }
		#endregion

		#region Month
		public abstract class month : PX.Data.BQL.BqlInt.Field<month> { }

		/// <summary>
		/// The month to which corresponds the line.
		/// </summary>
		[PXDBInt]
		[PXUIField(DisplayName = "Month", Enabled = false)]
		[Month.List]
		public int? Month { get; set; }
		#endregion

		#region Day
		public abstract class day : PX.Data.BQL.BqlInt.Field<day> { }

		/// <summary>
		/// The day of the <see cref="Month"/> to which corresponds the line.
		/// </summary>
		[PXDBInt]
		[PXUIField(DisplayName = "Day", Enabled = false)]
		public int? Day { get; set; }
		#endregion

		#region ActualQty
		public abstract class actualQty : PX.Data.BQL.BqlDecimal.Field<actualQty> { }

		/// <summary>
		/// The total quantity of the project transaction released by the <see cref="Date"/>.
		/// </summary>
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Actual Quantity", Enabled = false)]
		public virtual decimal? ActualQty
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmount
		public abstract class curyActualAmount : PX.Data.BQL.BqlDecimal.Field<curyActualAmount> { }

		/// <summary>
		/// The total amount of the project transaction released by the <see cref="Date"/>.
		/// The amount is shown in the project currency.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(actualAmount))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Actual Amount", Enabled = false)]
		public virtual decimal? CuryActualAmount
		{
			get;
			set;
		}
		#endregion

		#region ActualAmount
		public abstract class actualAmount : PX.Data.BQL.BqlDecimal.Field<actualAmount> { }

		/// <summary>
		/// The total amount of the project transaction released by the <see cref="Date"/> in base currency.
		/// </summary>
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual decimal? ActualAmount
		{
			get;
			set;
		}
		#endregion

		#region ActualQtyDiff
		public abstract class actualQtyDiff : PX.Data.BQL.BqlDecimal.Field<actualQtyDiff> { }

		/// <summary>
		/// The quantity delta in the period to which corresponds the line.
		/// </summary>
		[PXDBQuantity]
		[PXUIField(DisplayName = "Actual PTD Quantity", Enabled = false)]
		public virtual decimal? ActualQtyDiff
		{
			get;
			set;
		}
		#endregion

		#region CuryActualAmountDiff
		public abstract class curyActualAmountDiff : PX.Data.BQL.BqlDecimal.Field<curyActualAmountDiff> { }

		/// <summary>
		/// The amount delta in the period to which corresponds the line.
		/// The amount is shown in the project currency.
		/// </summary>
		[PXDBCurrency(typeof(PMProject.curyInfoID), typeof(actualAmountDiff))]
		[PXUIField(DisplayName = "Actual PTD Amount", Enabled = false)]
		public virtual decimal? CuryActualAmountDiff
		{
			get;
			set;
		}
		#endregion

		#region ActualAmountDiff
		public abstract class actualAmountDiff : PX.Data.BQL.BqlDecimal.Field<actualAmountDiff> { }

		/// <summary>
		/// The amount delta in the period to which corresponds the line in base currency.
		/// </summary>
		[PXDBBaseCury]
		public virtual decimal? ActualAmountDiff
		{
			get;
			set;
		}
		#endregion

		#region System Columns
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }

		/// <exclude/>
		[PXDBTimestamp()]
		public virtual byte[] tstamp
		{
			get;
			set;
		}
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }

		/// <exclude/>
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion

		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }

		/// <exclude/>
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID
		{
			get;
			set;
		}
		#endregion

		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }

		/// <exclude/>
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		/// <exclude/>
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		#endregion

		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		/// <exclude/>
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		/// <exclude/>
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}
		#endregion
		#endregion
	}
}
