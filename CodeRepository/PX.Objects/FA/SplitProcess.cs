using System;
using System.Collections;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using static PX.Objects.FA.FATran.FK;

namespace PX.Objects.FA
{
	public class SplitProcess : PXGraph<SplitProcess>
	{
		[InjectDependency]
		public IFABookPeriodRepository FABookPeriodRepository { get; set; }

		[InjectDependency]
		public IFABookPeriodUtils FABookPeriodUtils { get; set; }

		public PXCancel<SplitFilter> Cancel;
		public PXFilter<SplitFilter> Filter;
		public PXFilteredProcessing<SplitParams, SplitFilter> Splits;
		public PXSelectJoin<Numbering, InnerJoin<FASetup, On<FASetup.assetNumberingID, Equal<Numbering.numberingID>>>> assetNumbering;
		public PXSetup<FASetup> fasetup; 

		public SplitProcess()
		{
			object setup = fasetup.Current;

			if (fasetup.Current.UpdateGL != true)
			{
				throw new PXSetupNotEnteredException<FASetup>(Messages.OperationNotWorkInInitMode, PXUIFieldAttribute.GetDisplayName<FASetup.updateGL>(fasetup.Cache));
			}
		}

		public IEnumerable splits(PXAdapter adapter)
		{
			return Splits.Cache.Inserted;
		}

		[PXCancelButton]
		[PXUIField(MapEnableRights = PXCacheRights.Select)]
		protected virtual IEnumerable cancel(PXAdapter adapter)
		{
			foreach (object filter in new PXCancel<SplitFilter>(this, nameof(this.Cancel)).Press(adapter))
			{
				yield return Filter.Cache.Insert();
				yield break;
			}
		}

		public void SplitFilter_SplitDate_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			SplitFilter filter = (SplitFilter) e.Row;
			if (filter == null) return;

			FABookBalance bal = PXSelect<FABookBalance, Where<FABookBalance.assetID, Equal<Current<SplitFilter.assetID>>>, OrderBy<Desc<FABookBalance.updateGL>>>.SelectSingleBound(this, new object[] { filter });
			if(bal != null)
			{
				if(string.IsNullOrEmpty(bal.CurrDeprPeriod) && !string.IsNullOrEmpty(bal.LastDeprPeriod))
				{
					e.NewValue = FABookPeriodUtils.GetFABookPeriodStartDate(FABookPeriodUtils.PeriodPlusPeriodsCount(bal.LastDeprPeriod, 1, bal.BookID, bal.AssetID), bal.BookID, bal.AssetID);
				}
				else
				{
					FABookPeriod todayPeriod = FABookPeriodRepository.FindFABookPeriodOfDate(Accessinfo.BusinessDate, bal.BookID, bal.AssetID);
					e.NewValue = string.CompareOrdinal(bal.CurrDeprPeriod, todayPeriod.FinPeriodID) > 0 ? FABookPeriodUtils.GetFABookPeriodStartDate(bal.CurrDeprPeriod, bal.BookID, bal.AssetID) : Accessinfo.BusinessDate;
				}
			}
			else
			{
				e.NewValue = Accessinfo.BusinessDate;
			}
		}

		public void _(Events.FieldVerifying<SplitFilter.splitDate> e) 
		{
			SplitFilter filter = (SplitFilter)e.Row;
			if (filter == null) return;

			FADetails details = PXSelect<FADetails, Where<FADetails.assetID, Equal<Required<FADetails.assetID>>>>.Select(this, filter.AssetID);

			if (details?.ReceiptDate != null && details.ReceiptDate.Value.CompareTo((DateTime?)e.NewValue) > 0)
			{
				throw new PXSetPropertyException(Messages.FixedAssetCannotBeSplitInSateLessThanPurchaseDate, details.ReceiptDate.Value.ToShortDateString());
			}
		}

		public void _(Events.RowUpdated<SplitFilter> e)
		{
			if (e.Row == null) return;

			if (e.Row.DeprBeforeSplit != true && string.IsNullOrEmpty(PXUIFieldAttribute.GetErrorOnly<SplitFilter.splitDate>(e.Cache, e.Row)))
			{
				foreach (FABookBalance bookBal in PXSelect<FABookBalance, Where<FABookBalance.assetID, Equal<Required<FixedAsset.assetID>>>>.Select(this, e.Row.AssetID))
				{
					FABookPeriod bookPeriod = FABookPeriodRepository.FindFABookPeriodOfDate(e.Row.SplitDate, bookBal.BookID, bookBal.AssetID);
					string previousPeriod = FABookPeriodUtils.PeriodPlusPeriodsCount(bookPeriod.FinPeriodID, -1, bookBal.BookID, bookBal.AssetID);
					string lastDeprPeriod = bookBal.LastDeprPeriod ?? bookBal.DeprFromPeriod;

					if (lastDeprPeriod?.CompareTo(previousPeriod) != 0)
					{
						previousPeriod = FinPeriodIDFormattingAttribute.FormatForError(previousPeriod);
						lastDeprPeriod = FinPeriodIDFormattingAttribute.FormatForError(lastDeprPeriod);
						FABook book = FABook.PK.Find(this, bookBal.BookID);
						e.Cache.RaiseExceptionHandling<SplitFilter.splitDate>(e.Row, e.Row.SplitDate,
							new PXSetPropertyException(Messages.FixedAssetNotDepreciatedUntilSplitDate, PXErrorLevel.Warning,
							lastDeprPeriod, book?.BookCode, previousPeriod));
						break;
					}
				}
			}
		}

		public void SplitFilter_AssetID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			sender.SetDefaultExt<SplitFilter.cost>(e.Row);
			sender.SetDefaultExt<SplitFilter.qty>(e.Row);
			sender.SetDefaultExt<SplitFilter.splitDate>(e.Row);
			sender.SetDefaultExt<SplitFilter.splitPeriodID>(e.Row);

			Splits.Cache.IsDirty = false;
			Splits.Cache.Clear();
		}

		public void SplitFilter_RowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			Splits.Cache.IsDirty = false;
			Splits.Cache.Clear();
		}

		public void SplitFilter_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			SplitFilter filter = (SplitFilter) e.Row;
			if (filter == null) return;

            Splits.SetProcessWorkflowAction(
                filter.Action,
                filter.SplitDate,
                filter.SplitPeriodID,
                null, null, null, null, null,
                filter.DeprBeforeSplit,
                null,
                filter.AssetID);

			Splits.SetProcessVisible(false);
			Splits.SetProcessAllEnabled(filter.AssetID != null && filter.SplitPeriodID != null && String.IsNullOrEmpty(PXUIFieldAttribute.GetErrorOnly<SplitFilter.splitDate>(sender, filter)));
			Splits.SetProcessAllCaption(Messages.Split);

			Splits.Cache.AllowInsert = filter.AssetID != null;
			Splits.Cache.AllowUpdate = filter.AssetID != null;
			Splits.Cache.AllowDelete = true;
			
			PXUIFieldAttribute.SetEnabled<SplitParams.cost>(Splits.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<SplitParams.splittedQty>(Splits.Cache, null, true);
			PXUIFieldAttribute.SetEnabled<SplitParams.ratio>(Splits.Cache, null, true);
			Numbering nbr = assetNumbering.Select();
			PXUIFieldAttribute.SetEnabled<SplitParams.splittedAssetCD>(Splits.Cache, null, nbr == null || nbr.UserNumbering == true);

			PXUIFieldAttribute.SetEnabled<SplitFilter.deprBeforeSplit>(sender, filter, fasetup.Current.AutoReleaseDepr == true);

			FixedAsset asset = PXSelect<FixedAsset, Where<FixedAsset.assetID, Equal<Required<SplitFilter.assetID>>>>.Select(this, filter.AssetID);
			PXUIFieldAttribute.SetVisible<SplitFilter.deprBeforeSplit>(sender, filter, asset == null || asset.Depreciable == true);
		}

		public void SplitFilter_AssetID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			SplitFilter filter = (SplitFilter) e.Row;
			FATran tran = PXSelect<FATran, Where<FATran.assetID, Equal<Required<SplitFilter.assetID>>, And<FATran.released, NotEqual<True>>>>.Select(this, e.NewValue);
			FixedAsset assetByNewValue = SelectFrom<FixedAsset>.Where<FixedAsset.assetID.IsEqual<@P.AsInt>>
					.View.ReadOnly.SelectSingleBound(this, null, e.NewValue);

			if (tran != null)
			{
				if (filter.AssetID != null)
				{
					FixedAsset asset = PXSelect<FixedAsset, Where<FixedAsset.assetID, Equal<Required<SplitFilter.assetID>>>>.Select(this, filter.AssetID);
					e.NewValue = asset.AssetCD;
				}
				else
				{
					e.NewValue = null;
				}

				throw new PXSetPropertyException(Messages.AssetHasUnreleasedTran, assetByNewValue.AssetCD);

			}
		}

		public void SplitFilter_CurrPeriodID_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (string.IsNullOrEmpty((string)e.NewValue))
			{
				throw new PXSetPropertyException(Messages.CurrentDeprPeriodIsNull);
			}
		}

		protected virtual void _(Events.RowSelected<SplitParams> e)
		{
			SplitFilter filter = (SplitFilter)e.Cache.Graph.Caches<SplitFilter>().Current;

			(decimal minValue, decimal maxValue) = AssetMaint.GetSignedRange(filter.Cost);

			e.Cache.Adjust<PXDBDecimalAttribute>(e.Row)
				.For<SplitParams.cost>(decimalAttr =>
				{
					decimalAttr.MinValue = (double)minValue;
					decimalAttr.MaxValue = (double)maxValue;
				});
		}

		protected void SplitParams_RowInserting(PXCache sender, PXRowInsertingEventArgs e)
		{
			FixedAsset sourceAsset = (FixedAsset) PXSelectorAttribute.Select<SplitFilter.assetID>(Filter.Cache, Filter.Current);
			if (sourceAsset != null)
			{
				SplitParams pars = (SplitParams) e.Row;
				Guid? noteID = pars.NoteID;
				PXCache<FixedAsset>.RestoreCopy(pars, sourceAsset);
				pars.NoteID = noteID;
				Filter.Cache.RaiseRowUpdated(Filter.Cache.Current, Filter.Cache.Current);
			}
		}

		public void SplitParams_Cost_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (Filter.Current != null && e.NewValue is decimal?)
			{
				if (!AssetMaint.IsValueInSignedRange((decimal?)e.NewValue, Filter.Current.Cost, out (decimal MinValue, decimal MaxValue) range))
				{
					throw new PXSetPropertyException(CS.Messages.EntryInRange, range.MinValue, range.MaxValue);
				}
			}
		}

		public void SplitParams_SplittedAssetCD_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			Numbering numbering = assetNumbering.Select();

			if (string.IsNullOrEmpty((string)e.NewValue) && numbering.UserNumbering == true)
			{
				throw new PXSetPropertyException(Messages.CannotCreateAsset);
			}
		}

		public void SplitParams_Cost_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			SplitParams parms = (SplitParams) e.Row;
			SplitFilter filter = Filter.Current;
			if (parms == null || filter == null || (filter.Cost ?? 0m) == 0m) return;

			object rounded;
			if (parms.SplittedQty == null || parms.SplittedQty == 0m)
			{
				rounded = parms.Cost*filter.Qty/filter.Cost;
				sender.RaiseFieldUpdating<SplitParams.splittedQty>(parms, ref rounded);
				parms.SplittedQty = (decimal?) rounded;
			}
			rounded = parms.Cost * 100 / filter.Cost;
			sender.RaiseFieldUpdating<SplitParams.ratio>(parms, ref rounded);
			parms.Ratio = (decimal?)rounded;
		}

		public void SplitParams_SplittedQty_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			SplitParams parms = (SplitParams)e.Row;
			SplitFilter filter = Filter.Current;
			if (parms == null || filter == null) return;

			object rounded = parms.SplittedQty * filter.Cost / filter.Qty;
			sender.RaiseFieldUpdating<SplitParams.cost>(parms, ref rounded);
			parms.Cost = (decimal?)rounded;
			rounded = parms.SplittedQty * 100 / filter.Qty;
			sender.RaiseFieldUpdating<SplitParams.ratio>(parms, ref rounded);
			parms.Ratio = (decimal?)rounded;
		}

		public void SplitParams_Ratio_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			SplitParams parms = (SplitParams)e.Row;
			SplitFilter filter = Filter.Current;
			if (parms == null || filter == null) return;

			object rounded;
			if (parms.SplittedQty == null || parms.SplittedQty == 0m)
			{
				rounded = parms.Ratio * filter.Qty / 100;
				sender.RaiseFieldUpdating<SplitParams.splittedQty>(parms, ref rounded);
				parms.SplittedQty = (decimal?)rounded;
			}
			rounded = parms.Ratio * filter.Cost / 100;
			sender.RaiseFieldUpdating<SplitParams.cost>(parms, ref rounded);
			parms.Cost = (decimal?)rounded;
		}

		public PXAction<SplitFilter> viewAsset;
		[PXUIField(DisplayName = Messages.ViewAsset, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable ViewAsset(PXAdapter adapter)
		{
			if (Splits.Current != null)
			{
				AssetMaint graph = CreateInstance<AssetMaint>();
				graph.CurrentAsset.Current = PXSelect<FixedAsset, Where<FixedAsset.assetCD, Equal<Current<SplitParams.splittedAssetCD>>>>.Select(this);
				if (graph.CurrentAsset.Current != null)
				{
					throw new PXRedirectRequiredException(graph, true, "ViewAsset") { Mode = PXBaseRedirectException.WindowMode.Same };
				}
			}
			return adapter.Get();
		}


		#region Inner DACs
		[Serializable]
		public partial class SplitFilter : PXBqlTable, IBqlTable
		{
			#region Action
			[PX.Data.Automation.PXWorkflowMassProcessing(DisplayName = "Action")]
			public virtual string Action { get; set; }
			public abstract class action : PX.Data.BQL.BqlString.Field<action> { }
			#endregion
			#region AssetID
			public abstract class assetID : PX.Data.BQL.BqlInt.Field<assetID> { }
			protected int? _AssetID;
			[PXDBInt]
			[PXSelector(typeof(Search2<FixedAsset.assetID, 
				InnerJoin<FADetails, On<FADetails.assetID, Equal<FixedAsset.assetID>>>, 
				Where<FixedAsset.recordType, Equal<FARecordType.assetType>, 
					And<Where<FADetails.status, Equal<FixedAssetStatus.active>,
						Or<FADetails.status, Equal<FixedAssetStatus.fullyDepreciated>>>>>>),
				SubstituteKey = typeof(FixedAsset.assetCD),
				DescriptionField = typeof(FixedAsset.description))]
			[PXUIField(DisplayName = "Fixed Asset")]
			public virtual int? AssetID
			{
				get
				{
					return _AssetID;
				}
				set
				{
					_AssetID = value;
				}
			}
			#endregion
			#region Cost
			public abstract class cost : PX.Data.BQL.BqlDecimal.Field<cost> { }
			protected decimal? _Cost;
			[PXDBBaseCury]
			[PXDefault(TypeCode.Decimal, "0.0", typeof(Search<
				FABookBalance.ytdDeprBase,
				Where<
					FABookBalance.assetID, Equal<Current<SplitFilter.assetID>>,
					And<FABookBalance.ytdDeprBase, NotEqual<Zero>>>,
				OrderBy<Desc<FABookBalance.updateGL, Asc<FABookBalance.bookCD>>>>
				), PersistingCheck = PXPersistingCheck.Nothing)]
			[PXUIField(DisplayName = "Cost", Enabled = false)]
			public virtual decimal? Cost
			{
				get
				{
					return _Cost;
				}
				set
				{
					_Cost = value;
				}
			}
			#endregion
			#region Qty
			public abstract class qty : PX.Data.BQL.BqlDecimal.Field<qty> { }
			protected Decimal? _Qty;
			[PXDBQuantity]
			[PXDefault(TypeCode.Decimal, "0.0", typeof(Search<FixedAsset.qty, Where<FixedAsset.assetID, Equal<Current<SplitFilter.assetID>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
			[PXUIField(DisplayName = "Quantity", Enabled = false)]
			public virtual Decimal? Qty
			{
				get
				{
					return _Qty;
				}
				set
				{
					_Qty = value;
				}
			}
			#endregion
			#region SplitDate
			public abstract class splitDate : PX.Data.BQL.BqlDateTime.Field<splitDate> { }
			protected DateTime? _SplitDate;
			[PXDBDate]
			[PXDefault(typeof(AccessInfo.businessDate))]
			[PXUIField(DisplayName = "Split Date")]
			public virtual DateTime? SplitDate
			{
				get
				{
					return _SplitDate;
				}
				set
				{
					_SplitDate = value;
				}
			}
			#endregion
			#region SplitPeriodID
			public abstract class splitPeriodID : PX.Data.BQL.BqlString.Field<splitPeriodID> { }
			protected string _SplitPeriodID;
			[PXUIField(DisplayName = "Split Period")]
			[FABookPeriodOpenInGLSelector(
				dateType: typeof(SplitFilter.splitDate),
				assetSourceType: typeof(SplitFilter.assetID),
				isBookRequired: false)]
			public virtual string SplitPeriodID
			{
				get
				{
					return _SplitPeriodID;
				}
				set
				{
					_SplitPeriodID = value;
				}
			}
			#endregion
			#region DeprBeforeSplit
			public abstract class deprBeforeSplit : PX.Data.BQL.BqlBool.Field<deprBeforeSplit> { }
			protected bool? _DeprBeforeSplit;
			[PXDBBool]
			[PXDefault(false)]
			[PXUIField(DisplayName = "Depreciate before split")]
			public virtual bool? DeprBeforeSplit
			{
				get
				{
					return _DeprBeforeSplit;
				}
				set
				{
					_DeprBeforeSplit = value;
				}
			}
			#endregion
		}
		#endregion
	}
}
