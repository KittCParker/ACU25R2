#nullable enable
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.EP;
using System;

namespace PX.Objects.AM.Projections
{
	/// <summary>
	/// PXProjection using <see cref="AMWC"/>, <see cref="AMShift"/>, <see cref="AMShiftFirst"/>,, <see cref="AMLaborCode"/>, and <see cref="EPShiftCode"/>.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(SelectFrom<AMWC>
		.InnerJoin<AMShiftFirst>
			.On<AMWC.wcID.IsEqual<AMShiftFirst.wcID>>
		.InnerJoin<AMShift>
			.On<AMShiftFirst.wcID.IsEqual<AMShift.wcID>
				.And<AMShiftFirst.shiftCD.IsEqual<AMShift.shiftCD>>>
		.InnerJoin<AMLaborCode>
			.On<AMShift.laborCodeID.IsEqual<AMLaborCode.laborCodeID>>
		.InnerJoin<EPShiftCode>
			.On<AMShift.shiftCD.IsEqual<EPShiftCode.shiftCD>>))]
	public class AMWCShiftLaborCode : PXBqlTable, IBqlTable
	{
		#region WcID
		/// <inheritdoc cref="AMWC.WcID"/>
		public abstract class wcID : PX.Data.BQL.BqlString.Field<wcID> { }

		/// <inheritdoc cref="AMWC.WcID"/>
		[WorkCenterIDField(IsKey = true, BqlField = typeof(AMWC.wcID))]
		public virtual string? WcID { get; set; }

		#endregion
		#region ShiftCD
		/// <inheritdoc cref="AMShift.ShiftCD"/>
		public abstract class shiftCD : PX.Data.BQL.BqlString.Field<shiftCD> { }

		/// <inheritdoc cref="AMShift.ShiftCD"/>
		[ShiftCDField(BqlField = typeof(AMShift.shiftCD))]
		public virtual string? ShiftCD { get; set; }
		#endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXDBGuid(BqlField = typeof(AMWC.noteID))]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region LaborCodeID
		/// <inheritdoc cref="AMLaborCode.LaborCodeID"/>
		public abstract class laborCodeID : PX.Data.BQL.BqlString.Field<laborCodeID> { }

		/// <inheritdoc cref="AMLaborCode.LaborCodeID"/>
		[PXDBString(15, BqlField = typeof(AMLaborCode.laborCodeID))]
		[PXUIField(DisplayName = "Labor Code")]
		public virtual string? LaborCodeID { get; set; }
		#endregion
		#region LaborAccountID
		/// <inheritdoc cref="AMLaborCode.LaborAccountID"/>
		public abstract class laborAccountID : PX.Data.BQL.BqlInt.Field<laborAccountID> { }

		/// <inheritdoc cref="AMLaborCode.LaborAccountID"/>
		[PXDBInt(BqlField = typeof(AMLaborCode.laborAccountID))]
		[PXUIField(DisplayName = "Labor Account")]
		public virtual int? LaborAccountID { get; set; }
		#endregion
		#region LaborSubID
		/// <inheritdoc cref="AMLaborCode.LaborSubID"/>
		public abstract class laborSubID : PX.Data.BQL.BqlInt.Field<laborSubID> { }

		/// <inheritdoc cref="AMLaborCode.LaborSubID"/>
		[PXDBInt(BqlField = typeof(AMLaborCode.laborSubID))]
		[PXUIField(DisplayName = "Labor Sub")]
		public virtual int? LaborSubID { get; set; }
		#endregion
		#region ShiftID
		/// <inheritdoc cref="EPShiftCode.ShiftID"/>
		public abstract class shiftID : BqlInt.Field<shiftID> { }

		/// <inheritdoc cref="EPShiftCode.ShiftID"/>
		[PXDBInt(BqlField = typeof(EPShiftCode.shiftID))]
		public int? ShiftID { get; set; }
		#endregion

		#region ShiftDifferentialCost (unbound)
		/// <inheritdoc cref="ShiftDifferentialCost"/>
		public abstract class shiftDifferentialCost : PX.Data.BQL.BqlDecimal.Field<shiftDifferentialCost> { }

		/// <summary>
		/// Workcenter cost with shift differential.
		/// </summary>
		[PXDecimal(6)]
		public virtual decimal? ShiftDifferentialCost { get; set; }
		#endregion
	}
}
