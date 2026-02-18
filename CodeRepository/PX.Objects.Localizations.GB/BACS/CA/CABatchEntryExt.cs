using System;
using System.Collections;
using System.Linq;
using PX.Api;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.CA;
using PX.ACHPlugInBase;
using static PX.Data.Events;
using System.Collections.Generic;

namespace PX.Objects.Localizations.GB.BACS.CA
{
	/// <summary>
	/// The CABatchEntry extension is used to export batch payments for the BACS Lloyds payment export scenario.
	/// </summary>
	public class CABatchEntryExt : PXGraphExtension<CABatchEntry>
	{
		protected bool batchHasMultiplePaymentDates = false;

		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.uKLocalization>();
		}
		#endregion

		/// Overrides <seealso cref="CABatchEntry.Export(PXAdapter)"/>
		[PXOverride]
		public IEnumerable Export(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_Export)
		{
			#region MultiplePaymentDates

			PaymentMethod pm = GetPaymentMethodDetails(Base.Document.Current);

			if (pm.DirectDepositFileFormat == LloydsDirectDepositType.Code)
			{
				var pmnt = Base.BatchPayments.Select().FirstOrDefault().GetItem<APPayment>();

				foreach (var batchDetail in Base.BatchPayments.Select())
				{
					APPayment paymentInBatch = batchDetail.GetItem<APPayment>();

					if (paymentInBatch?.DocDate != pmnt.DocDate)
					{
						throw new PXException(Messages.BACSLloyds.DifferentBatchPaymentDates,
							PXUIFieldAttribute.GetDisplayName<APPayment.docDate>(this.Base.APPaymentList.Cache));
					}
				}
			}

			#endregion

			// Acuminator disable once PX1008 LongOperationDelegateSynchronousExecution - Will be fixed in future releases
			if (RunExport(Base.Document.Current))
				return adapter.Get();

			return base_Export(adapter);
		}

		protected bool RunExport(CABatch doc)
		{
			bool needUpdate = false;

			Base.Save.Press();

			if (CanRunExport(doc))
			{
				if (doc?.SkipExport == false)
				{
					if (doc != null && doc.Released != true && doc.Hold != true && doc.Exported != true)
					{
						doc.Exported = true;
						doc.DateSeqNbr = CABatchEntry.GetNextDateSeqNbr(Base, doc);
						needUpdate = true;
					}
				}

				PaymentMethod paymentMethod = GetPaymentMethodDetails(Base.Document.Current);

				if (paymentMethod.APBatchExportMethod == ACHExportMethod.PlugIn)
				{
					if (paymentMethod.APCreateBatchPayment == true && !string.IsNullOrEmpty(paymentMethod.APBatchExportPlugInTypeName))
					{
						IACHPlugIn plugin = paymentMethod.GetPlugIn();

						if (plugin != null)
						{
							plugin.RunWithVerifications(() => ExportBatchByPlugIn(doc, plugin), Base, doc);
						}
						else
						{
							throw new PXException(PX.Objects.CA.Messages.CABatchExportProviderIsNotConfigured);
						}
					}
					else
					{
						throw new PXException(PX.Objects.CA.Messages.CABatchExportProviderIsNotConfigured);
					}
				}

				if (paymentMethod.APBatchExportMethod == ACHExportMethod.ExportScenario)
				{

					PXSYParameter[] paramList = setExportParameters(doc);
					PXResult<PaymentMethod, SYMapping, SYProvider> res = GetPaymentMethodDetails(doc);
					SYMapping map = res;

					// Acuminator disable once PX1008 LongOperationDelegateSynchronousExecution - Will be fixed in future releases
					PXLongOperation.StartOperation(Base, delegate ()
					{
						PX.Api.SYExportProcess.RunScenario(map.Name, SYMapping.RepeatingOption.All,
							true,
							true,
							paramList);

						if (needUpdate)
						{
							Base.Document.Update(doc);
							Base.Save.Press();
						}
					});

				}

				return true;
			}
			else
				return false;
		}

		protected virtual void ExportBatchByPlugIn(CABatch document, IACHPlugIn plugin)
		{
			var graph = PXGraph.CreateInstance<CABatchEntry>();

			graph.Document.Current = document;
			plugin.Export(graph, document.BatchNbr);
			graph.Save.Press();
		}

		protected PXSYParameter[] setExportParameters(CABatch doc)
		{
			string fileName = BuildFileName(Base, doc);

			return new PXSYParameter[] {
							new PX.Api.PXSYParameter(BACSLloydsProvider.Params.FileName, fileName),
							new PX.Api.PXSYParameter(BACSLloydsProvider.Params.BatchNbr, doc.BatchNbr)
						};
		}

		private string BuildFileName(CABatchEntry graph, CABatch doc)
		{
			string fileName = "Lloyds.csv"; // Should never appear, a released batch is always linked to a cash account

			CashAccount cashAccount = graph.cashAccount.Select(doc.CashAccountID);

			if (cashAccount != null)
			{
				int batchSeqNbr;

				if (int.TryParse(doc.BatchSeqNbr, out batchSeqNbr))
				{
					fileName = string.Format("{0}-{1}-{2:yyyyMMdd}-{3:0000}.csv", doc.PaymentMethodID, cashAccount.CashAccountCD.Trim(), doc.TranDate.Value, batchSeqNbr);
				}
			}

			return fileName;
		}

		protected bool CanRunExport(CABatch doc)
		{
			bool result = false;

			if (PXLongOperation.GetStatus(Base.UID) == PXLongRunStatus.InProcess)
			{
				throw new ApplicationException(PX.Objects.GL.Messages.PrevOperationNotCompleteYet);
			}

			if (doc != null && doc.Hold == false)
			{
				PXResult<PaymentMethod, SYMapping> res = GetPaymentMethodDetails(doc);

				PaymentMethod pm = res;
				SYMapping map = res;

				if (pm != null &&
					pm.APCreateBatchPayment == true &&
					pm.APBatchExportSYMappingID != null &&
					map != null)
				{
					if (IsProviderBACSLloyds(pm.DirectDepositFileFormat))
					{
						result = true;
					}
				}
			}

			return result;
		}

		private bool IsProviderBACSLloyds(string directDepositFileFormat)
		{
			if (directDepositFileFormat == LloydsDirectDepositType.Code)
				return true;
			else
				return false;
		}

		private PXResult<PaymentMethod, SYMapping, SYProvider> GetPaymentMethodDetails(CABatch doc)
		{
			PXResult<PaymentMethod, SYMapping, SYProvider> res =
				(PXResult<PaymentMethod, SYMapping, SYProvider>)
				PXSelectJoin<PaymentMethod,
						LeftJoin<SYMapping,
							On<PaymentMethod.aPBatchExportSYMappingID,
								Equal<SYMapping.mappingID>>,
							LeftJoin<SYProvider,
								On<SYMapping.providerID,
									Equal<SYProvider.providerID>>>>,
						Where<PaymentMethod.paymentMethodID,
							Equal<Optional<CABatch.paymentMethodID>>>>
					.Select(Base, doc.PaymentMethodID);

			return res;
		}

		/// <summary>
		/// Print the payment and add it to the batch delegate.
		/// </summary>
		public delegate void PrintPaymentAndAddToBatchDel(CABatchEntry graph, APPrintChecks printChecks,
			APPaymentEntry pe,
			CABatch batch, APPayment pmt, ref string NextCheckNbr);

		/// Overrides <seealso cref="CABatchEntry.PrintPaymentAndAddToBatch(CABatchEntry, APPrintChecks, APPaymentEntry, CABatch, APPayment, ref string)"/>
		[PXOverride]
		public void PrintPaymentAndAddToBatch(CABatchEntry graph, APPrintChecks printChecks, APPaymentEntry pe,
			CABatch batch, APPayment pmt, ref string NextCheckNbr,
			PrintPaymentAndAddToBatchDel base_PrintPaymentAndAddToBatch)
		{
			PaymentMethod paymentMethod = GetPaymentMethodDetails(graph.Document.Current);
			if (IsProviderBACSLloyds(paymentMethod.DirectDepositFileFormat))
			{
				foreach (var batchDetail in graph.BatchPayments.Select())
				{
					APPayment paymentInBatch = batchDetail.GetItem<APPayment>();
					if (paymentInBatch?.DocDate != pmt.DocDate)
					{
						string fieldName =
							PXUIFieldAttribute.GetDisplayName<APPayment.docDate>(graph.APPaymentList.Cache);
						throw new PXException(Messages.BACSLloyds.DifferentBatchPaymentDates, fieldName);
					}
				}
			}

			base_PrintPaymentAndAddToBatch(graph, printChecks, pe, batch, pmt, ref NextCheckNbr);
		}
	}
}
