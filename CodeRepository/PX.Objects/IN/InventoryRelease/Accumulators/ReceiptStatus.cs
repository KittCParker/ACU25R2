using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.GL;

namespace PX.Objects.IN.InventoryRelease.Accumulators
{
	using static PXDataFieldAssign.AssignBehavior;

	[PXHidden]
	[Accumulator]
	public class ReceiptStatus : INReceiptStatus
	{
		#region ReceiptID
		[PXDBLongIdentity]
		[PXDefault]
		public override long? ReceiptID
		{
			get => _ReceiptID;
			set => _ReceiptID = value;
		}
		public new abstract class receiptID : BqlLong.Field<receiptID> { }
		#endregion
		#region InventoryID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? InventoryID
		{
			get => _InventoryID;
			set => _InventoryID = value;
		}
		public new abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region CostSubItemID
		[SubItem(IsKey = true)]
		[PXDefault]
		public override int? CostSubItemID
		{
			get => _CostSubItemID;
			set => _CostSubItemID = value;
		}
		public new abstract class costSubItemID : BqlInt.Field<costSubItemID> { }
		#endregion
		#region CostSiteID
		[PXDBInt(IsKey = true)]
		[PXDefault]
		public override int? CostSiteID
		{
			get => _CostSiteID;
			set => _CostSiteID = value;
		}
		public new abstract class costSiteID : BqlInt.Field<costSiteID> { }
		#endregion
		#region AccountID

		[Account(IsKey = true)]
		[PXDefault]
		public override int? AccountID
		{
			get => _AccountID;
			set => _AccountID = value;
		}
		public new abstract class accountID : BqlInt.Field<accountID> { }
		#endregion
		#region SubID

		[SubAccount(typeof(accountID), IsKey = true)]
		[PXDefault]
		public override int? SubID
		{
			get => _SubID;
			set => _SubID = value;
		}
		public new abstract class subID : BqlInt.Field<subID> { }
		#endregion
		#region LayerType
		[PXDBString(1, IsFixed = true)]
		[PXDefault(INLayerType.Normal)]
		public override string LayerType
		{
			get => _LayerType;
			set => _LayerType = value;
		}
		public new abstract class layerType : BqlString.Field<layerType> { }
		#endregion
		#region ValMethod
		[PXDBString(1, IsFixed = true)]
		[PXDefault(INValMethod.FIFO)]
		public override string ValMethod
		{
			get => _ValMethod;
			set => _ValMethod = value;
		}
		public new abstract class valMethod : BqlString.Field<valMethod> { }
		#endregion
		#region DocType
		[PXDBString(1, IsKey = true, IsFixed = true)]
		[PXDefault]
		public override string DocType
		{
			get;
			set;
		}
		public new abstract class docType : BqlString.Field<docType> { }
		#endregion
		#region ReceiptNbr
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault]
		public override string ReceiptNbr
		{
			get => _ReceiptNbr;
			set => _ReceiptNbr = value;
		}
		public new abstract class receiptNbr : BqlString.Field<receiptNbr> { }
		#endregion
		#region LotSerialNbr
		[PXDBString(100, IsUnicode = true, IsKey = true)]
		[PXDefault("")]
		public override string LotSerialNbr
		{
			get => _LotSerialNbr;
			set => _LotSerialNbr = value;
		}
		public new abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region ReceiptDate
		[PXDBDate]
		[PXDefault]
		public override DateTime? ReceiptDate
		{
			get => _ReceiptDate;
			set => _ReceiptDate = value;
		}
		public new abstract class receiptDate : BqlDateTime.Field<receiptDate> { }
		#endregion
		#region OrigQty
		public new abstract class origQty : BqlDecimal.Field<origQty> { }
		#endregion
		#region QtyOnHand
		public new abstract class qtyOnHand : BqlDecimal.Field<qtyOnHand> { }
		#endregion
		#region OverrideOrigQty
		public abstract class overrideOrigQty : BqlBool.Field<overrideOrigQty> { }
		/// <summary>
		/// The unbound field is used only during inventory documents release for indicating that <see cref="INReceiptStatus.OrigQty"/> should be overriden.
		/// Used for PO Corrections scenarios when there are both Issue and Receipt transactions and we need to separate Receipts only.
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public bool? OverrideOrigQty
		{
			get;
			set;
		}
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

				var bal = (ReceiptStatus)row;
				columns.Update<origQty>(bal.OverrideOrigQty == true ? Replace : Initialize);
				columns.Update<qtyOnHand>(Summarize);
				columns.Restrict<qtyOnHand>(PXComp.GE, -((ReceiptStatus)row).QtyOnHand);

				return true;
			}

			public override bool PersistInserted(PXCache cache, object row)
			{
				try
				{
					return base.PersistInserted(cache, row);
				}
				catch (PXLockViolationException e)
				{
					ReceiptStatus newQty = (ReceiptStatus)row;

					BqlCommand cmd = new
						Select<ReceiptStatus,
						Where<
							inventoryID, Equal<Current<inventoryID>>,
							And<costSiteID, Equal<Current<costSiteID>>,
							And<costSubItemID, Equal<Current<costSubItemID>>,
							And<accountID, Equal<Current<accountID>>>>>>>();

					if (newQty.ValMethod == INValMethod.Specific)
					{
						cmd = cmd.WhereAnd<Where<
							subID, Equal<Current<subID>>,
							And<lotSerialNbr, Equal<Current<lotSerialNbr>>>>>();
					}
					else
					{
						cmd = cmd.WhereAnd<Where<subID, Equal<Current<subID>>>>();
					}

					ReceiptStatus oldQty = (ReceiptStatus)new PXView(cache.Graph, true, cmd).SelectSingleBound(new object[] { newQty });

					if ((oldQty?.QtyOnHand ?? 0) + (newQty.QtyOnHand ?? 0) < 0m)
						throw new PXRestartOperationException(e);

					throw;
				}
			}
		}
	}
}
