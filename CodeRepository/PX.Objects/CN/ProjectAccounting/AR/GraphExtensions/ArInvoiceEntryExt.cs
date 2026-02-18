using PX.Data;
using PX.Objects.AR;
using PX.Objects.CN.Common.Services;
using PX.Objects.CN.ProjectAccounting.Descriptor;
using PX.Objects.CS;
using PX.Objects.PM;

using System;
using System.Collections;

namespace PX.Objects.CN.ProjectAccounting.AR.GraphExtensions
{
	public class ArInvoiceEntryExt : PXGraphExtension<ARInvoiceEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>() && !SiteMapExtension.IsInvoicesScreenId();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<PMTask.type, NotEqual<ProjectTaskType.cost>>),
			ProjectAccountingMessages.TaskTypeIsNotAvailable, typeof(PMTask.type))]
		protected virtual void _(Events.CacheAttached<ARTran.taskID> e)
		{
		}

		protected virtual void _(Events.RowUpdated<ARTran> args)
		{
			if (args.Row is ARTran line)
			{
				object taskId = line.TaskID;
				try
				{
					args.Cache.RaiseFieldVerifying<ARTran.taskID>(line, ref taskId);
				}
				catch (PXSetPropertyException)
				{
					line.TaskID = null;
				}
			}
		}

		protected virtual PMProforma GetPMProformaOfCurrentARInvoice()
			=> PXSelect<PMProforma, Where<PMProforma.aRInvoiceDocType, Equal<Current<ARInvoice.docType>>,
									And<PMProforma.aRInvoiceRefNbr, Equal<Current<ARInvoice.refNbr>>>>>.Select(Base);

		/// Overrides <seealso cref="ARInvoiceEntry.PayInvoice(PXAdapter)"/>
		[PXOverride]
		public IEnumerable PayInvoice(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_PayInvoice)
		{
			if (Base.Document.Current != null && Base.Document.Current.Released == true)
			{
				if (Base.Document.Current.ProformaExists == true)
				{
					PMProforma proforma = GetPMProformaOfCurrentARInvoice();

					if (proforma != null && proforma.Corrected == true)
					{
						throw new PXSetPropertyException(PX.Objects.PM.Messages.CannotPreparePayment, Base.Document.Current.RefNbr, proforma.RefNbr);
					}
				}
			}

			return base_PayInvoice(adapter);
		}

		/// Overrides <seealso cref="ARInvoiceEntry.ReverseInvoice(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ReverseInvoice(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_ReverseInvoice)
		{
			if (Base.Document.Current != null)
			{
				if (Base.Document.Current.ProformaExists == true)
				{
					PMProforma proforma = GetPMProformaOfCurrentARInvoice();

					if (proforma != null)
					{
						if (proforma.Corrected == true)
						{
							if (proforma.Status == ProformaStatus.Closed)
							{
								if (SkipUserApprovalDialogOnReverseInvoice(Base.Document.Current))
									return base_ReverseInvoice(adapter);

								if (Base.AskUserApprovalIfReversingDocumentAlreadyExists(Base.Document.Current))
								{
									return base_ReverseInvoice(adapter);
								}
								else
								{
									return adapter.Get();
								}
							}

							throw new PXSetPropertyException(PX.Objects.PM.Messages.CannotReverseInvoice, Base.Document.Current.RefNbr, proforma.RefNbr);
						}
						else
						{
							if (!AskUserApprovalIfProformaExistAndClosed(proforma, Base.Document.Current))
							{
								return adapter.Get();
							}
						}
					}
				}
			}

			return base_ReverseInvoice(adapter);
		}

		/// Overrides <seealso cref="ARInvoiceEntry.ReverseInvoiceAndApplyToMemo(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ReverseInvoiceAndApplyToMemo(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_ReverseInvoiceAndApplyToMemo)
		{
			if (Base.Document.Current != null)
			{
				if (Base.Document.Current.ProformaExists == true)
				{
					PMProforma proforma = GetPMProformaOfCurrentARInvoice();

					if (proforma != null)
					{
						if (proforma.Corrected == true)
						{
							throw new PXSetPropertyException(PX.Objects.PM.Messages.CannotReverseInvoice, Base.Document.Current.RefNbr, proforma.RefNbr);
						}
						else
						{
							if (!AskUserApprovalIfProformaExistAndClosed(proforma, Base.Document.Current))
							{
								return adapter.Get();
							}
						}
					}
				}
			}

			return base_ReverseInvoiceAndApplyToMemo(adapter);
		}

		protected virtual bool AskUserApprovalIfProformaExistAndClosed(PMProforma proforma, ARInvoice invoice)
		{
			if (proforma?.Status != ProformaStatus.Closed || invoice.Released != true)
			{
				return true;
			}

			string localizedHeader = PX.Objects.PM.Messages.InvoiceWithProformaReverseDialogHeader;

			string localizedMessage = PXMessages.LocalizeFormatNoPrefix(
				PX.Objects.PM.Messages.InvoiceWithProformaReverseWarning, proforma.RefNbr);

			return Base.Document.View.Ask(null, localizedHeader, localizedMessage, MessageButtons.YesNo, MessageIcon.Warning) == WebDialogResult.Yes;
		}

		protected virtual bool SkipUserApprovalDialogOnReverseInvoice(ARInvoice invoice)
		{
			if (!invoice.IsOriginalRetainageDocument())
				return false;

			if (invoice.CuryRetainageTotal != invoice.CuryRetainageUnreleasedAmt)
				return true;

			return Customer.PK.Find(Base, invoice.CustomerID)?.PaymentsByLinesAllowed == true;
		}
	}
}
