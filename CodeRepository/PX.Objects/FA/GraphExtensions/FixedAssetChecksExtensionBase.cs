using PX.Data;
using PX.Objects.GL;
using System;
using PX.Objects.GL.Exceptions;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using System.Collections.Generic;
using PX.Objects.GL.FinPeriods;

namespace PX.Objects.FA
{
	public abstract class FixedAssetChecksExtensionBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{

		#region Selects Declaration

		public SelectFrom<FATran>
				.InnerJoin<FABook>
					.On<FABook.bookID.IsEqual<FATran.bookID>.And<FABook.updateGL.IsEqual<True>>>
				.Where<FATran.assetID.IsEqual<@P.AsInt>
					.And<FATran.released.IsEqual<True>>>
			.OrderBy<Desc<FATran.tranPeriodID>>
			.View recentTransactions;

		#endregion

		#region Declaration

		[InjectDependency]
		public IFinPeriodRepository FinPeriodRepository { get; set; }

		[InjectDependency]
		public IFABookPeriodRepository FABookPeriodRepository { get; set; }

		#endregion

		public abstract class HashView<TView, T> : PXView
			where TView : PXView
		{
			public static TView GetView(PXGraph graph)
			{
				PXView view;
				string viewname = "_" + typeof(TView).Name + "_";
				if (!graph.Views.TryGetValue(viewname, out view))
				{
					graph.Views[viewname] = view = (PXView)Activator.CreateInstance(typeof(TView), graph);
				}
				return (TView)view;
			}

			protected HashSet<T> _set;

			protected HashView(PXGraph graph, BqlCommand select)
				: base(graph, true, select)
			{
				object[] list = graph.TypedViews.GetView(this.BqlSelect, true).SelectMulti().ToArray();
				Initialize(list);
			}

			protected abstract void Initialize(object[] list);

			public virtual bool Contains(T item)
			{
				return _set.Contains(item);
			}

			public override void Clear()
			{
			}
		}

		public class UnreleasedView : HashView<UnreleasedView, int?>
		{
			public UnreleasedView(PXGraph graph)
				: base(graph, new Select4<FATran, Where<FATran.released, Equal<False>>, Aggregate<GroupBy<FATran.assetID, GroupBy<FATran.bookID>>>>())
			{
			}

			protected override void Initialize(object[] list)
			{
				_set = new HashSet<int?>(Array.ConvertAll(list, a => ((FATran)a).AssetID));
			}
		}

		public class BookNotAcquiredView : HashView<BookNotAcquiredView, HashCodedFABookBalance>
		{
			public BookNotAcquiredView(PXGraph graph)
				: base(graph, new Select<FABookBalance, Where<FABookBalance.isAcquired, NotEqual<True>>>())
			{
			}

			protected override void Initialize(object[] list)
			{
				_set = new HashSet<HashCodedFABookBalance>(Array.ConvertAll(list, a => new HashCodedFABookBalance(((FABookBalance)a).AssetID, ((FABookBalance)a).BookID)));
			}
		}

		public struct HashCodedFABookBalance : IEquatable<HashCodedFABookBalance>
		{
			public int? AssetId { get; }
			public int? BookId { get; }

			public HashCodedFABookBalance(int? assetId, int? bookId) => (AssetId, BookId) = (assetId, bookId);

			public override bool Equals(object obj) => obj is HashCodedFABookBalance o && Equals(o);

			public bool Equals(HashCodedFABookBalance other) => AssetId == other.AssetId && BookId == other.BookId;

			public override int GetHashCode()
			{
				unchecked
				{
					int hash = 17;
					hash = hash * 31 + AssetId.GetHashCode();
					hash = hash * 31 + BookId.GetHashCode();
					return hash;
				}
			}
		}

		public virtual bool UnreleasedTransactionsExistsForAsset(int? assetID)
		{
			//it is to expensive to search for AssetID,BookID combo
			UnreleasedView unreleased = UnreleasedView.GetView(Base);

			return unreleased.Contains(assetID);
		}

		public virtual bool AssetBookNotAcquired(int? assetID, int? bookId)
		{
			BookNotAcquiredView notAcquired = BookNotAcquiredView.GetView(Base);

			return notAcquired.Contains(new HashCodedFABookBalance(assetID, bookId));
		}

		public virtual void CheckIfAssetIsNotAcquired(int? assetID, int? bookId)
		{
			if (AssetBookNotAcquired(assetID, bookId))
			{
				FixedAsset asset = FixedAsset.PK.Find(Base, assetID);
				if (asset != null)
				{
					throw new PXException(Messages.AssetHasNoPPlusTransaction, asset.AssetCD);
				}
			}
		}

		public virtual void CheckUnreleasedTransactions(int? assetID)
		{
			if (UnreleasedTransactionsExistsForAsset(assetID))
			{
				FixedAsset asset = FixedAsset.PK.Find(Base, assetID);
				if (asset != null)
				{
					throw new PXException(Messages.AssetHasUnreleasedTran, asset.AssetCD);
				}
			}
		}

		public virtual void CheckIfAssetIsUnderConstruction(int? assetID)
		{
			FixedAsset asset = FixedAsset.PK.Find(Base, assetID);

			if (asset != null && asset.UnderConstruction == true)
			{
				throw new AssetIsUnderConstructionException();
			}
		}

		public virtual void CheckUnreleasedTransactions(FixedAsset asset)
		{
			UnreleasedView unreleased = UnreleasedView.GetView(Base);
			if (unreleased.Contains(asset.AssetID))
			{
				throw new PXException(Messages.AssetHasUnreleasedTran, asset.AssetCD);
			}
		}

		public virtual string GetPeriodIDFromDate(FixedAsset asset, DateTime? depreciateFromDate)
		{
			int? organizationID = PXAccess.GetParentOrganizationID(asset.BranchID);
			return FinPeriodRepository.GetPeriodIDFromDate(depreciateFromDate, organizationID);
		}

		public virtual string GetLastTransactionPeriodID(FixedAsset asset)
		{
			FATran recentTransaction = recentTransactions.SelectSingle(asset.AssetID);
			return recentTransaction?.TranPeriodID;
		}

		public virtual (bool checkPassed, bool cannotFindPeriodByDate, string comparedPeriodID, string lastTransactionPeriodID)
			CheckGivenPeriodOrDateNotEarlierThanTheLastTransactionPeriod(FixedAsset asset, DateTime? date) =>
				CheckGivenPeriodOrDateNotEarlierThanTheLastTransactionPeriod(asset, date, null);

		public virtual (bool checkPassed, bool cannotFindPeriodByDate, string comparedPeriodID, string lastTransactionPeriodID)
			CheckGivenPeriodOrDateNotEarlierThanTheLastTransactionPeriod(FixedAsset asset, DateTime? date, string periodID)
		{
			if (periodID == null)
			{
				try
				{
					periodID ??= GetPeriodIDFromDate(asset, date);
				}
				catch (FinancialPeriodNotDefinedForDateException)
				{
					return (checkPassed: false,
						cannotFindPeriodByDate: true,
						null, null);
				}
			}

			string lastTransactionPeriodID = GetLastTransactionPeriodID(asset);

			return (checkPassed: String.CompareOrdinal(periodID, lastTransactionPeriodID) >= 0,
				cannotFindPeriodByDate: false,
				comparedPeriodID: periodID,
				lastTransactionPeriodID: lastTransactionPeriodID);
		}

		public virtual void CheckDepreciationPeriodNotEarlierThanTheLastTransactionPeriod(FixedAsset asset, DateTime? depreciateFromDate)
		{
			if (depreciateFromDate == null) return;

			(bool checkPassed, bool cannotFindPeriodByDate, string comparedPeriodID, string lastTransactionPeriodID)
				= CheckGivenPeriodOrDateNotEarlierThanTheLastTransactionPeriod(asset, depreciateFromDate);

			if (cannotFindPeriodByDate)
				throw new FinancialPeriodNotDefinedForDateException(depreciateFromDate);

			if (!checkPassed)
				throw new PXException(Messages.DepreciateFromDatePeriodCannotBeEarlierThanLatestTransactionPeriod,
					FinPeriodIDFormattingAttribute.FormatForError(comparedPeriodID),
					FinPeriodIDFormattingAttribute.FormatForError(lastTransactionPeriodID));
		}

		public virtual void CheckIfAssetCanBeDisposed(FixedAsset asset, FADetails det, FASetup fasetup, DateTime disposalDate, string disposalPeriodID, bool deprBeforeDisposal)
		{
			if (det.ReceiptDate != null && DateTime.Compare((DateTime)det.ReceiptDate, disposalDate) > 0)
			{
				throw new PXException(Messages.AcquisitionAfterDisposal);
			}

			if (det.IsReconciled == false && fasetup.ReconcileBeforeDisposal == true)
			{
				throw new PXException(Messages.CanNotDisposeUnreconciledAsset);
			}

			(bool checkPassed, bool cannotFindPeriodByDate, string comparedPeriodID, string lastTransactionPeriodID)
				= CheckGivenPeriodOrDateNotEarlierThanTheLastTransactionPeriod(asset, disposalDate, disposalPeriodID);

			if (cannotFindPeriodByDate)
			{
				throw new PXException(Messages.NoPeriodsDefined);
			}

			disposalPeriodID = comparedPeriodID;

			if (!checkPassed)
			{
				throw new PXException(Messages.DisposalPeriodCannotBeEarlierThanPeriodOfMostRecentTransaction,
					FinPeriodIDFormattingAttribute.FormatForError(comparedPeriodID),
					FinPeriodIDFormattingAttribute.FormatForError(lastTransactionPeriodID));
			}

			foreach (FABookBalance bookbal in PXSelectReadonly<FABookBalance, Where<FABookBalance.assetID, Equal<Required<FABookBalance.assetID>>>>.Select(Base, asset.AssetID))
			{
				string disposalPeriod = bookbal.UpdateGL == true ? disposalPeriodID : FABookPeriodRepository.GetFABookPeriodIDOfDate(disposalDate, bookbal.BookID, bookbal.AssetID);

				CheckUnreleasedTransactions(bookbal.AssetID);

				if (bookbal.LastDeprPeriod != bookbal.DeprToPeriod && bookbal.Depreciate == true && // live depreciable asset
					string.CompareOrdinal(disposalPeriod, bookbal.CurrDeprPeriod) > 0 && deprBeforeDisposal &&
					fasetup.AutoReleaseDepr != true)
				{
					throw new PXException(Messages.AssetShouldBeDeprToPeriod, FinPeriodIDAttribute.FormatForError(string.Format("{0}", Math.Min(int.Parse(disposalPeriod), int.Parse(bookbal.DeprToPeriod)))));
				}
				if (string.CompareOrdinal(bookbal.LastDeprPeriod, disposalPeriod) > 0)
				{
					throw new PXException(Messages.AssetDisposedInPastPeriod);
				}
			}
		}

		public virtual void CheckIfAssetCanBeTransferred(TransferProcess.TransferFilter filter, FixedAsset asset, FADetailsTransfer det)
		{
			PXAccess.MasterCollection.Branch assetBranch = PXAccess.GetBranch(asset.BranchID);
			PXAccess.MasterCollection.Branch branchTo = PXAccess.GetBranch(filter.BranchTo);
			if (assetBranch != null && branchTo != null && assetBranch.BaseCuryID != branchTo.BaseCuryID)
			{
				throw new PXSetPropertyException(Messages.AssetBaseCurrencyDiffersFromDestinationBranch,
					PXErrorLevel.RowWarning,
					assetBranch.BaseCuryID,
					asset.AssetCD,
					branchTo.BaseCuryID,
					branchTo.BranchCD);
			}

			CheckUnreleasedTransactions(asset);
			CheckAssetTransferInformation(asset, det, filter.PeriodID);

			if (string.IsNullOrEmpty(det.TransferPeriodID))
			{
				FABookBalance bookbal = PXSelectReadonly<FABookBalance, Where<FABookBalance.assetID, Equal<Required<FABookBalance.assetID>>>, OrderBy<Desc<FABookBalance.updateGL>>>.SelectWindowed(Base, 0, 1, asset.AssetID);
				if (bookbal != null && string.IsNullOrEmpty(bookbal.LastDeprPeriod) == false && bookbal.UpdateGL == true)
				{
					throw new PXException(GL.Messages.NoOpenPeriod);
				}
			}

		}

		public virtual void CheckAssetTransferInformation(FixedAsset asset, FADetails det, string transferPeriodId = null)
		{
			if (det == null || asset == null) return;

			if (det.Status == FixedAssetStatus.Hold || det.Status == FixedAssetStatus.Suspended)
			{
				throw new PXException(Messages.InvalidAssetStatusInTransferProcess);
			}

			if (asset.UnderConstruction == true || asset.Depreciable != true || transferPeriodId == null) return;

			FABookBalance postingBookBalance = SelectFrom<FABookBalance>
									   .Where<FABookBalance.updateGL.IsEqual<True>
										   .And<FABookBalance.assetID.IsEqual<@P.AsInt>>>
									   .View.ReadOnly
									   .Select(Base, asset.AssetID);

			if (postingBookBalance != null && postingBookBalance.DeprToPeriod != null
				&& postingBookBalance.Status != FixedAssetStatus.FullyDepreciated
				&& postingBookBalance.Status == FixedAssetStatus.Active
				&& string.Compare(postingBookBalance.DeprToPeriod, transferPeriodId) < 0)
			{
				throw new PXException(Messages.TransferPeriodCannotBeGreaterThanDeprToPeriodInTransferProcess);
			}
		}

	}
}
