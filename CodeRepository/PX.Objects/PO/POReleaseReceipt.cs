using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.AP.MigrationMode;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;

namespace PX.Objects.PO
{
	[TableAndChartDashboardType]
	public class POReleaseReceipt : PXGraph<POReleaseReceipt>
	{
		public PXCancel<POReceipt> Cancel;
		public PXAction<POReceipt> ViewDocument;
		[PXFilterable]
		public PXProcessing<POReceipt> Orders;

		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXEditDetailButton()]
		public virtual IEnumerable viewDocument(PXAdapter adapter)
		{
			if (this.Orders.Current != null)
			{
				if (this.Orders.Current.Released == false)
				{
					POReceiptEntry graph = PXGraph.CreateInstance<POReceiptEntry>();
					POReceipt poDoc = graph.Document.Search<POReceipt.receiptNbr>(this.Orders.Current.ReceiptNbr, this.Orders.Current.ReceiptType);
					if (poDoc != null)
					{
						graph.Document.Current = poDoc;
						throw new PXRedirectRequiredException(graph, true, "Document") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
					}
				}
			}
			return adapter.Get();
		}


		public POReleaseReceipt()
		{
			APSetupNoMigrationMode.EnsureMigrationModeDisabled(this);

			Orders.SetSelected<POReceipt.selected>();
			Orders.SetProcessCaption(Messages.Process);
			Orders.SetProcessAllCaption(Messages.ProcessAll);
			Orders.SetProcessDelegate(delegate (List<POReceipt> list)
			{
				ReleaseDoc(list, true);
			});
		}

		public virtual IEnumerable orders()
		{
			foreach (PXResult<POReceipt> res in PXSelectJoinGroupBy<POReceipt,
			LeftJoinSingleTable<Vendor,
				On<POReceipt.FK.Vendor>,
			InnerJoin<POReceiptLine,
				On<POReceiptLine.FK.Receipt>,
			LeftJoin<APTran,
				On<APTran.FK.POReceiptLine>>>>,
			Where2<Where<Vendor.bAccountID, IsNull, Or<Match<Vendor, Current<AccessInfo.userName>>>>,
			And<POReceipt.hold, Equal<boolFalse>,
			And<POReceipt.released, Equal<boolFalse>,
			And<APTran.refNbr, IsNull>>>>,
			Aggregate<GroupBy<POReceipt.receiptNbr,
			GroupBy<POReceipt.receiptType,
			GroupBy<POReceipt.released,
			GroupBy<POReceipt.hold,
			GroupBy<POReceipt.autoCreateInvoice>>>>>>>
			.Select(this))
			{
				POReceipt sel = res;
				POReceipt order;
				if ((order = (POReceipt)Orders.Cache.Locate(sel)) != null)
				{
					sel.Selected = order.Selected;
				}

				yield return sel;
			}
			Orders.Cache.IsDirty = false;
		}

		public static void ReleaseDoc(List<POReceipt> list, bool aIsMassProcess)
		{
			string defaultPrintLabelsReportID = null;
			if (PXAccess.FeatureInstalled<CS.FeaturesSet.deviceHub>())
			{
				POReceiptEntry docgraph = PXGraph.CreateInstance<POReceiptEntry>();
				var poRpaSetup = POReceivePutAwaySetup.PK.Find(docgraph, docgraph.Accessinfo.BranchID);
				if (poRpaSetup?.PrintInventoryLabelsAutomatically == true && !string.IsNullOrEmpty(poRpaSetup.InventoryLabelsReportID))
				{
					defaultPrintLabelsReportID = poRpaSetup.InventoryLabelsReportID;
				}
			}
			ReleaseDoc(list, defaultPrintLabelsReportID, aIsMassProcess);
		}

		public static void ReleaseDoc(List<POReceipt> list, string printLabelsReportID, bool aIsMassProcess)
		{
			POReceiptEntry docgraph = PXGraph.CreateInstance<POReceiptEntry>();
			DocumentList<INRegister> created = new DocumentList<INRegister>(docgraph);
			DocumentList<APInvoice> invoicesCreated = new DocumentList<APInvoice>(docgraph);

			int iRow = 0;
			bool failed = false;
			foreach (POReceipt order in list)
			{
				try
				{
					switch (order.ReceiptType)
					{
						case POReceiptType.POReceipt:
							docgraph.ReleaseReceipt(order, created, invoicesCreated, aIsMassProcess);
							if (!string.IsNullOrEmpty(printLabelsReportID) && PXAccess.FeatureInstalled<CS.FeaturesSet.deviceHub>())
							{
								string inventoryRefNbr = POReceipt.PK.Find(docgraph, order)?.InvtRefNbr;
								if (inventoryRefNbr != null)
								{
									var reportParameters = new Dictionary<string, string>()
									{
										[nameof(INRegister.RefNbr)] = inventoryRefNbr
									};

									DeviceHubTools.PrintReportViaDeviceHub<CR.BAccount>(docgraph, printLabelsReportID, reportParameters, INNotificationSource.None, null, default).GetAwaiter().GetResult();
								}
							}
							break;
						case POReceiptType.TransferReceipt:
							docgraph.ReleaseReceipt(order, created, invoicesCreated, aIsMassProcess);
							break;
						case POReceiptType.POReturn:
							docgraph.ReleaseReturn(order, created, invoicesCreated, aIsMassProcess);
							break;
					}

					if (aIsMassProcess)
						PXProcessing<POReceipt>.SetInfo(iRow, ActionsMessages.RecordProcessed);
				}
				catch (Exception e)
				{
					if (aIsMassProcess)
					{
						if (e is PXIntercompanyReceivedNotIssuedException)
						{
							PXProcessing<POReceipt>.SetWarning(iRow, e);
						}
						else
						{
							PXProcessing<POReceipt>.SetError(iRow, e);
							failed = true;
						}
					}
					else
						throw;
				}
				iRow++;
			}
			if (failed)
			{
				throw new PXException(Messages.ReleaseOfOneOrMoreReceiptsHasFailed);
			}
		}
	}
}
