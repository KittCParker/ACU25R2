#nullable enable
using PX.Data;
using PX.Objects.AM.Attributes;
using System;

namespace PX.Objects.AM.Accumulator
{
	using static PXDataFieldAssign.AssignBehavior;

	/// <summary>
	/// Accumulator DAC for <see cref="AMToolMst"/>.
	/// </summary>
	[PXHidden]
	[Serializable]
	[Accumulator(BqlTable = typeof(AMToolMst))]
	public class ToolMstUpdate : PXBqlTable, IBqlTable
	{
		// Keys
		#region ToolID
		/// <inheritdoc cref="AMToolMst.ToolID"/>
		public abstract class toolID : PX.Data.BQL.BqlString.Field<toolID> { }

		/// <inheritdoc cref="AMToolMst.ToolID"/>
		[ToolIDField(IsKey = true)]
		public virtual string? ToolID { get; set; }
		#endregion

		// Accumulate
		#region ActualUses
		/// <inheritdoc cref="AMToolMst.ActualUses"/>
		public abstract class actualUses : PX.Data.BQL.BqlDecimal.Field<actualUses> { }

		/// <inheritdoc cref="AMToolMst.ActualUses"/>
		[PXDBDecimal(4)]
		[PXUIField(DisplayName = "Total Uses", Enabled = false)]
		public virtual Decimal? ActualUses { get; set; }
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
