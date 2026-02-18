#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Accumulator
{
	using static PXDataFieldAssign.AssignBehavior;

	/// <summary>
	/// Accumulator DAC for <see cref="AMToolMstCurySettings"/>.
	/// </summary>
	[PXHidden]
	[Serializable]
	[Accumulator(BqlTable = typeof(AMToolMstCurySettings))]
	public class ToolMstCurySettingsUpdate : PXBqlTable, IBqlTable
	{
		// Keys
		#region ToolID
		/// <inheritdoc cref="AMToolMst.ToolID"/>
		public abstract class toolID : PX.Data.BQL.BqlString.Field<toolID> { }

		/// <inheritdoc cref="AMToolMst.ToolID"/>
		[ToolIDField(IsKey = true)]
		public virtual string? ToolID { get; set; }
		#endregion
		#region CuryID
		/// <inheritdoc cref="AMToolMstCurySettings.CuryID"/>
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }

		/// <inheritdoc cref="AMToolMstCurySettings.CuryID"/>
		[PXDBString(IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Currency", Enabled = true)]
		public virtual string? CuryID { get; set; }
		#endregion

		// Accumulate
		#region ActualCost
		/// <inheritdoc cref="AMToolMstCurySettings.ActualCost"/>
		public abstract class actualCost : PX.Data.BQL.BqlDecimal.Field<actualCost> { }

		/// <inheritdoc cref="AMToolMstCurySettings.ActualCost"/>
		[PXDBPriceCost]
		[PXUIField(DisplayName = "Consumed Cost", Enabled = false)]
		public virtual Decimal? ActualCost { get; set; }
		#endregion

		// Update
		#region LastModifiedByID

		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }

		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }

		#endregion
		#region LastModifiedByScreenID

		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }

		[PXDBLastModifiedByScreenID()]
		public virtual string? LastModifiedByScreenID { get; set; }

		#endregion
		#region LastModifiedDateTime

		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }

		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }

		#endregion

		public class AccumulatorAttribute : PXAccumulatorAttribute
		{
			public AccumulatorAttribute()
			{
				SingleRecord = true;
			}

			protected override bool PrepareInsert(PXCache cache, object row, PXAccumulatorCollection columns)
			{
				if (!base.PrepareInsert(cache, row, columns))
					return false;

				columns.UpdateOnly = true;
				columns.Update<lastModifiedByID>(Replace);
				columns.Update<lastModifiedDateTime>(Replace);
				columns.Update<lastModifiedByScreenID>(Replace);

				return true;
			}
		}
	}
}
