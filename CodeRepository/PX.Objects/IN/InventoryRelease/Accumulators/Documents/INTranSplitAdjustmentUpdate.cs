using System;
using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.IN.InventoryRelease.Accumulators.Documents
{
	using static PXDataFieldAssign.AssignBehavior;

	[PXHidden]
	[Accumulator(BqlTable = typeof(INTranSplit))]
	public class INTranSplitAdjustmentUpdate : PXBqlTable, IBqlTable
	{
		#region DocType
		[PXDBString(1, IsKey = true, IsFixed = true)]
		[PXDefault]
		public virtual string DocType
		{
			get;
			set;
		}
		public abstract class docType : BqlString.Field<docType> { }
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
		#region CostSiteID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public virtual int? CostSiteID
		{
			get;
			set;
		}
		public abstract class costSiteID : BqlInt.Field<costSiteID> { }
		#endregion
		#region CostSubItemID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public virtual int? CostSubItemID
		{
			get;
			set;
		}
		public abstract class costSubItemID : BqlInt.Field<costSubItemID> { }
		#endregion
		#region LotSerialNbr
		[PXDBString(100, IsKey = true, IsUnicode = true)]
		public virtual string LotSerialNbr
		{
			get;
			set;
		}
		public abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region AdditionalCost
		[PXDBDecimal(6)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? AdditionalCost
		{
			get;
			set;
		}
		public abstract class additionalCost : BqlDecimal.Field<additionalCost> { }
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

		public class AccumulatorAttribute : PXAccumulatorAttribute
		{
			public AccumulatorAttribute()
			{
				SingleRecord = false;
			}

			protected override bool PrepareInsert(PXCache cache, object row, PXAccumulatorCollection columns)
			{
				if (!base.PrepareInsert(cache, row, columns))
					return false;

				columns.UpdateOnly = true;
				columns.Update<additionalCost>(Summarize);

				var crow = (INTranSplitAdjustmentUpdate)row;
				if (string.IsNullOrEmpty(crow.LotSerialNbr))
					columns.Remove<lotSerialNbr>();

				return true;
			}
		}
	}
}
