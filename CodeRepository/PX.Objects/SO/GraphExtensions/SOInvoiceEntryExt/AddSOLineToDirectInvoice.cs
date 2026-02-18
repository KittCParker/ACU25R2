using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.SO.DAC.Projections;

namespace PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt
{
	public class AddSOLineToDirectInvoice : PXGraphExtension<SOInvoiceEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.advancedSOInvoices>();
		}

		[PXCopyPasteHiddenView]
		public PXSelect<SOLineForDirectInvoice,
			  Where<SOLineForDirectInvoice.customerID, Equal<Current<ARInvoice.customerID>>>>
			  soLineList;

		public PXAction<ARInvoice> selectSOLine;
		[PXUIField(DisplayName = "Add SO Line", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable SelectSOLine(PXAdapter adapter)
		{
			if (Base.Document.Cache.AllowInsert)
			{
				WebDialogResult result = soLineList.AskExt();
				if (result == WebDialogResult.OK)
					AddSOLine(adapter);
			}
			return adapter.Get();
		}

		public PXAction<ARInvoice> addSOLine;
		[PXUIField(DisplayName = "Add", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable AddSOLine(PXAdapter adapter)
		{
			HashSet<(string orderType, string orderNbr)> ordersToProcessFilesAndNotes = new HashSet<(string orderType, string orderNbr)>();

			foreach (SOLineForDirectInvoice sol in soLineList.Cache.Updated)
			{
				if (sol.Selected != true) continue;

				var tran = (ARTran)Base.Transactions.Cache.CreateInstance();
				tran.SOOrderType = sol.OrderType;
				tran.SOOrderNbr = sol.OrderNbr;
				tran.SOOrderLineNbr = sol.LineNbr;

				Base.InsertInvoiceDirectLine(tran);

				sol.Selected = false;

				ordersToProcessFilesAndNotes.Add((tran.SOOrderType, tran.SOOrderNbr));
			}

			SOOrderType soOrderType = new SOOrderType();
			foreach (var order in ordersToProcessFilesAndNotes)
			{
				if (soOrderType.OrderType != order.orderType)
					soOrderType = SOOrderType.PK.Find(Base, order.orderType);

				if (soOrderType != null && (soOrderType.CopyHeaderNotesToInvoice == true || soOrderType.CopyHeaderFilesToInvoice == true))
				{
					SOOrder soOrder = SOOrder.PK.Find(Base, order.orderType, order.orderNbr);
					if (soOrderType != null && soOrderType.OrderType != null && soOrder != null && Base.Document.Current != null)
						Base.CopyOrderHeaderNoteAndFiles(soOrder, Base.Document.Current, soOrderType);
				}
			}

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<ARInvoice> e)
		{
			selectSOLine.SetEnabled(Base.Transactions.AllowInsert && e.Row?.CustomerID != null);
		}

		/// Overrides <seealso cref="SOInvoiceEntry.Persist"/>
		[PXOverride]
		public void Persist( // TODO: override PostPersist instead
			Action base_Persist)
		{
			base_Persist();
			soLineList.Cache.Clear();
			soLineList.Cache.ClearQueryCache();
		}
	}
}
