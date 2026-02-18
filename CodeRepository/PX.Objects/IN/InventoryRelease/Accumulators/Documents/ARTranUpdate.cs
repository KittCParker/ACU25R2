using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CM;

namespace PX.Objects.IN.InventoryRelease.Accumulators.Documents
{
	using static PXDataFieldAssign.AssignBehavior;

	[PXHidden]
	[Accumulator(BqlTable = typeof(AR.ARTran))]
	public class ARTranUpdate : PXBqlTable, IBqlTable
	{
		#region TranType
		[PXDBString(3, IsKey = true, IsFixed = true)]
		[PXDefault]
		public virtual string TranType
		{
			get;
			set;
		}
		public abstract class tranType : BqlString.Field<tranType> { }
		#endregion
		#region RefNbr
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault]
		public virtual string RefNbr
		{
			get;
			set;
		}
		public abstract class refNbr : BqlString.Field<refNbr> { }
		#endregion
		#region LineNbr
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public virtual int? LineNbr
		{
			get;
			set;
		}
		public abstract class lineNbr : BqlInt.Field<lineNbr> { }
		#endregion
		#region TranCost
		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? TranCost
		{
			get;
			set;
		}
		public abstract class tranCost : BqlDecimal.Field<tranCost> { }
		#endregion
		#region IsTranCostFinal
		[PXDBBool]
		public virtual bool? IsTranCostFinal
		{
			get;
			set;
		}
		public abstract class isTranCostFinal : BqlBool.Field<isTranCostFinal> { }
		#endregion
		#region InvtReleased
		public abstract class invtReleased : PX.Data.BQL.BqlBool.Field<invtReleased> { }

		[PXDBBool]
		public virtual bool? InvtReleased { get; set; }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
		#endregion
		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID
		{
			get;
			set;
		}
		public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
		#endregion
		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#region tstamp
		[PXDBTimestamp(ForbidChangesOfPersistedRecords = true)]
		public virtual byte[] tstamp
		{
			get;
			set;
		}
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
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
				columns.Update<tranCost>(Summarize);

				if (cache.GetValue<isTranCostFinal>(row) != null)
					columns.Update<isTranCostFinal>(Replace);

				if (cache.GetValue<invtReleased>(row) != null)
					columns.Update<invtReleased>(Replace);

				return true;
			}
		}
	}
}
