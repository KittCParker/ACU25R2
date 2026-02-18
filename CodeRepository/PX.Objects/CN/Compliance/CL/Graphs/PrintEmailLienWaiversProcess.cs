using System.Collections;
using System.Linq;
using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.CN.Compliance.CL.DAC;
using PX.Objects.CN.Compliance.CL.Descriptor.Attributes;
using PX.Objects.CN.Compliance.CL.Graphs.Extensions;
using PX.Objects.CN.Compliance.CL.Services;
using PX.Objects.CN.Compliance.Descriptor;
using PX.Objects.CN.Subcontracts.SC.DAC;
using PX.Objects.CS;
using static PX.Objects.CN.Compliance.CL.Descriptor.Constants;
using PX.Objects.PM;
using PX.Objects.PO;

namespace PX.Objects.CN.Compliance.CL.Graphs
{
    public class PrintEmailLienWaiversProcess : PXGraph<PrintEmailLienWaiversProcess>
    {
        public PXCancel<ProcessLienWaiversFilter> Cancel;

        public PXFilter<ProcessLienWaiversFilter> Filter;

        [PXFilterable]
        public PXFilteredProcessingJoin<ComplianceDocument, ProcessLienWaiversFilter,
           LeftJoin<ComplianceAttribute,
               On<ComplianceDocument.documentTypeValue.IsEqual<ComplianceAttribute.attributeId>>,
           InnerJoin<ComplianceAttributeType,
              On<ComplianceDocument.documentType.IsEqual<ComplianceAttributeType.complianceAttributeTypeID>>,
           LeftJoin<ComplianceDocumentAPDocumentReference,
            On<ComplianceDocument.billID.IsEqual<ComplianceDocumentAPDocumentReference.complianceDocumentReferenceId>>,
           LeftJoin<ComplianceDocumentAPPaymentReference,
				On<ComplianceDocument.apCheckId.IsEqual<ComplianceDocumentAPPaymentReference.complianceDocumentReferenceId>>,
			LeftJoin<PMProject,
				On<ComplianceDocument.projectID, Equal<PMProject.contractID>>,
	        LeftJoin<Subcontract, On<Subcontract.orderType.IsEqual<POOrderType.regularSubcontract>.And<Subcontract.orderNbr.IsEqual<ComplianceDocument.subcontract>>>,
			LeftJoin<ComplianceDocumentReference, On<ComplianceDocumentReference.complianceDocumentReferenceId.IsEqual<ComplianceDocument.purchaseOrder>>,
			LeftJoin<POOrder, On<POOrder.orderType.IsEqual<ComplianceDocumentReference.type>.And<POOrder.orderNbr.IsEqual<ComplianceDocumentReference.referenceNumber>>>>>>>>>>>,
           Where<ComplianceAttributeType.type.IsEqual<ComplianceDocumentType.lienWaiver>
               .And<ComplianceDocument.projectID.IsEqual<ProcessLienWaiversFilter.projectId.FromCurrent>
                   .Or<ProcessLienWaiversFilter.projectId.FromCurrent.IsNull>>
               .And<ComplianceDocument.vendorID.IsEqual<ProcessLienWaiversFilter.vendorId.FromCurrent>
                   .Or<ProcessLienWaiversFilter.vendorId.FromCurrent.IsNull>>
               .And<ComplianceAttribute.value.IsEqual<ProcessLienWaiversFilter.lienWaiverType.FromCurrent>
                   .Or<ProcessLienWaiversFilter.lienWaiverType.FromCurrent.IsNull>
				   .Or<ProcessLienWaiversFilter.lienWaiverType.FromCurrent.IsEqual<LienWaiverDocumentTypeValues.all>>>
               .And<ComplianceDocument.creationDate.IsGreaterEqual<ProcessLienWaiversFilter.startDate.FromCurrent>
                   .Or<ProcessLienWaiversFilter.startDate.FromCurrent.IsNull>>
               .And<ComplianceDocument.creationDate.IsLessEqual<ProcessLienWaiversFilter.endDate.FromCurrent>
                   .Or<ProcessLienWaiversFilter.endDate.FromCurrent.IsNull>>
               .And<ComplianceDocument.isProcessed.IsEqual<False>
                   .Or<ComplianceDocument.isProcessed.IsNull>
					.Or<ProcessLienWaiversFilter.shouldShowProcessed.FromCurrent.IsEqual<True>>>
				.And<PMProject.contractID.IsNull.Or<MatchUserFor<PMProject>>>>> LienWaivers;

        public PrintEmailLienWaiversProcess()
        {
        }

        [InjectDependency]
        internal IPrintLienWaiversService PrintLienWaiversService
        {
            get;
            set;
        }

        [InjectDependency]
        internal IEmailLienWaiverService EmailLienWaiverService
        {
            get;
            set;
        }

        protected virtual void _(Events.RowInserted<ProcessLienWaiversFilter> args)
        {
            var filter = args.Row;
            if (filter != null)
            {
                filter.StartDate = Accessinfo.BusinessDate;
                filter.EndDate = Accessinfo.BusinessDate;
            }
        }

        protected virtual void _(Events.RowSelected<ProcessLienWaiversFilter> args)
        {
            var filter = args.Row;
            if (filter?.Action != null)
            {
                InitializeProcessDelegate(filter.Action);
                SetPrintSettingFieldsVisibility(args.Cache, filter);
            }
        }

		protected virtual void _(Events.RowSelected<ComplianceDocument> args)
        {
            var complianceDocument = args.Row;
            if (complianceDocument == null)
            {
	            return;
            }

            if (!PrintLienWaiversService.IsLienWaiverValid(complianceDocument))
            {
                args.Cache.RaiseException<ComplianceDocument.documentTypeValue>(complianceDocument,
                    ComplianceMessages.LienWaiver.DocumentTypeOptionVendorAndProjectMustBeSpecified, errorLevel:
                    PXErrorLevel.RowWarning);
            }
        }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Subcontract Total")]
        protected virtual void _(Events.CacheAttached<Subcontract.orderTotal> e)
        {
        }

        [PXMergeAttributes(Method = MergeMethod.Merge)]
        [PXUIField(DisplayName = "PO Total")]
        protected virtual void _(Events.CacheAttached<POOrder.orderTotal> e)
        {
        }

        private void InitializeProcessDelegate(string action)
        {
	        switch (action)
	        {
		        case ProcessLienWaiverActionsAttribute.PrintLienWaiver:
			        LienWaivers.SetAsyncProcessDelegate((l, ct) => PrintLienWaiversService.Process(l, ct));
			        break;
		        case ProcessLienWaiverActionsAttribute.EmailLienWaiver:
			        LienWaivers.SetAsyncProcessDelegate((l, ct)=>EmailLienWaiverService.Process(l, ct));
			        break;
		        case ProcessLienWaiverActionsAttribute.SetAsFinal:
			        var typeExtension = GetExtension<PrintEmailLienWaiversProcessComplianceDocumentTypeExt>();
			        var conditionalPartial = typeExtension.GetLienWaiverConditionalPartialType()?.AttributeId;
			        var unconditionalPartial = typeExtension.GetLienWaiverUnconditionalPartialType()?.AttributeId;

			        var conditionalFinal = typeExtension.GetLienWaiverConditionalFinalType()?.AttributeId;
			        var unconditionalFinal = typeExtension.GetLienWaiverUnconditionalFinalType()?.AttributeId;
			        LienWaivers.SetProcessDelegate<PrintEmailLienWaiversProcess>((graph, d) => graph.SetLienWaiverAsFinal(d, conditionalPartial, unconditionalPartial, conditionalFinal, unconditionalFinal));
			        break;
	        }
        }

        private static void SetPrintSettingFieldsVisibility(PXCache cache, ProcessLienWaiversFilter filter)
        {
            var shouldShowPrintSettings = PXAccess.FeatureInstalled<FeaturesSet.deviceHub>() &&
                filter.Action == ProcessLienWaiverActionsAttribute.PrintLienWaiver;
            PXUIFieldAttribute.SetVisible<ProcessLienWaiversFilter
                .printWithDeviceHub>(cache, filter, shouldShowPrintSettings);
            PXUIFieldAttribute.SetVisible<ProcessLienWaiversFilter
                .definePrinterManually>(cache, filter, shouldShowPrintSettings);
            PXUIFieldAttribute.SetVisible<ProcessLienWaiversFilter.printerID>(cache, filter, shouldShowPrintSettings);
            PXUIFieldAttribute.SetVisible<ProcessLienWaiversFilter.numberOfCopies>(cache, filter,
                shouldShowPrintSettings);
        }

		protected virtual void SetLienWaiverAsFinal(ComplianceDocument lienWaiver, int? conditionalPartialType, int? unconditionalPartialType, int? conditionalFinalType, int? unconditionalFinalType)
		{
			if (lienWaiver.DocumentTypeValue == conditionalPartialType)
			{
				lienWaiver.DocumentTypeValue = conditionalFinalType;
			}
			else if (lienWaiver.DocumentTypeValue == unconditionalPartialType)
			{
				lienWaiver.DocumentTypeValue = unconditionalFinalType;
			}

			APPaymentEntryLienWaiver.RecalculateLWAmount(this, lienWaiver);
			LienWaivers.Update(lienWaiver);
			Persist();
		}

        #region Local Types

        [PXCacheName("Compliance AP Document Reference")]
        public class ComplianceDocumentAPDocumentReference : ComplianceDocumentReference
        {
            #region ComplianceDocumentReferenceId
            public new abstract class complianceDocumentReferenceId : PX.Data.BQL.BqlGuid.Field<complianceDocumentReferenceId>
            {
            }
            #endregion

            #region Type
            public new abstract class type : PX.Data.BQL.BqlString.Field<type>
            {
            }

            [PXDBString]
            [Objects.AP.APDocType.List]
            [PXUIField(DisplayName = "AP Document Type")]
            public override string Type
            {
                get;
                set;
            }
            #endregion

            #region ReferenceNumber

            public new abstract class referenceNumber : PX.Data.BQL.BqlString.Field<referenceNumber>
            {
            }

            [PXDBString]
            [PXUIField(DisplayName = "AP Document Ref. Nbr.")]
            public override string ReferenceNumber
            {
                get;
                set;
            }
            #endregion
        }

        [PXCacheName("Compliance Document AP Payment Reference")]
        public class ComplianceDocumentAPPaymentReference : ComplianceDocumentReference
        {
            #region ComplianceDocumentReferenceId
            public new abstract class complianceDocumentReferenceId : PX.Data.BQL.BqlGuid.Field<complianceDocumentReferenceId>
            {
            }
            #endregion

            #region Type
            public new abstract class type : PX.Data.BQL.BqlString.Field<type>
            {
            }

            [PXDBString]
            [Objects.AP.APDocType.List]
            [PXUIField(DisplayName = "AP Payment Type")]
            public override string Type
            {
                get;
                set;
            }
            #endregion

            #region ReferenceNumber

            public new abstract class referenceNumber : PX.Data.BQL.BqlString.Field<referenceNumber>
            {
            }

            [PXDBString]
            [PXUIField(DisplayName = "AP Payment Ref. Nbr.")]
            public override string ReferenceNumber
            {
                get;
                set;
            }
            #endregion
        }

        #endregion
    }

    public class PrintEmailLienWaiversProcessComplianceDocumentTypeExt: ComplianceDocumentTypeExtension<PrintEmailLienWaiversProcess> {
		public static bool IsActive()
		{
			return true;
		}
	}
}
