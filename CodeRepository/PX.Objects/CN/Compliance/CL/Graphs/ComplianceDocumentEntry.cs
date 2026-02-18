using System;
using PX.Api.Export;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Helpers;
using PX.Objects.CN.Compliance.CL.DAC;
using PX.Objects.CN.Compliance.CL.Services;
using PX.Objects.CN.Compliance.Descriptor;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.PM;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data.WorkflowAPI;
using PX.Objects.CN.Compliance.CL.Graphs.Extensions;

namespace PX.Objects.CN.Compliance.CL.Graphs
{
	[DashboardType((int)DashboardTypeAttribute.Type.Default)]
	public class ComplianceDocumentEntry : PXGraph<ComplianceDocumentEntry>
	{
		[PXFilterable]
		public SelectFrom<ComplianceDocument>
			.Where<ComplianceDocument.projectID.IsNull
			.Or<Exists<SelectFrom<PMProject>
				.Where<ComplianceDocument.projectID.IsEqual<PMProject.contractID>
				.And<MatchUserFor<PMProject>>>>>>
			.OrderBy<ComplianceDocument.createdDateTime.Asc>
			.View Documents;

		public PXSelect<CSAttributeGroup,
				Where<CSAttributeGroup.entityType, Equal<ComplianceDocument.typeName>,
					And<CSAttributeGroup.entityClassID, Equal<ComplianceDocument.complianceClassId>>>>
			ComplianceAttributeGroups;

		public PXSelect<ComplianceAnswer> ComplianceAnswers;
		public PXSelect<ComplianceDocumentReference> DocumentReference;

		[PXCopyPasteHiddenView] public PXSelect<ComplianceDocumentBill> LinkToBills;

		public PXSave<ComplianceDocument> Save;
		public PXCancel<ComplianceDocument> Cancel;

		private ComplianceDocumentService service;

		public ComplianceDocumentEntry()
		{
			FeaturesSetHelper.CheckConstructionFeature();
			service = new ComplianceDocumentService(this, ComplianceAttributeGroups, Documents, nameof(Documents));
			service.GenerateColumns(Documents.Cache, nameof(ComplianceAnswers));
		}

		public override void Persist()
		{
			base.Persist();
		}

        protected virtual void ComplianceDocument_DocumentType_FieldVerifying(PXCache cache,
            PXFieldVerifyingEventArgs arguments)
        {
            if (arguments.NewValue == null)
            {
                throw new PXSetPropertyException<ComplianceDocument.documentType>(ComplianceMessages.RequiredFieldMessage);
            }
        }

		[PXOptimizationBehavior(IgnoreBqlDelegate = true)]
		public IEnumerable documents()
		{
			var select = new PXView(this, false, Documents.View.BqlSelect);
			var documents = select.SelectWithViewContext().RowCast<ComplianceDocument>();

			service.ValidateComplianceDocuments(null, documents, Documents.Cache);

			var delegResult = new PXDelegateResult
			{
				IsResultFiltered = true,
				IsResultTruncated = true,
				IsResultSorted = true
			};
			delegResult.AddRange(documents);

			return delegResult;
		}

		protected virtual void _(Events.RowSelected<ComplianceDocument> e)
		{
			if (e?.Row == null)
			{
				return;
			}

			var typeExtension = GetExtension<ComplianceDocumentEntryComplianceDocumentTypeExt>();
			var lienWaiverType = typeExtension.GetLienWaiverDocumentType()?.ComplianceAttributeTypeID;

			var setAsFinalShouldBeEnabled = Documents.Cache.Cached.OfType<ComplianceDocument>().Any(d =>
				d.Selected == true &&
				d.DocumentType == lienWaiverType);
			setAsFinal.SetEnabled(setAsFinalShouldBeEnabled);
		}

		public PXAction<ComplianceDocument> setAsFinal;

		[PXUIField(DisplayName = "Set as Final")]
		[PXProcessButton(DisplayOnMainToolbar = true, IsLockedOnToolbar = true,
			Connotation = ActionConnotation.Success)]
		public virtual IEnumerable SetAsFinal(PXAdapter adapter)
		{
			UpdateSelectedLienWaiversAsFinal();
			return adapter.Get();
		}

		protected virtual void UpdateSelectedLienWaiversAsFinal()
		{
			var typeExtension = GetExtension<ComplianceDocumentEntryComplianceDocumentTypeExt>();
			var lienWaiverType = typeExtension.GetLienWaiverDocumentType().ComplianceAttributeTypeID;
			var selectedDocuments = Documents.Cache.Cached.OfType<ComplianceDocument>()
				.Where(d => d.Selected == true && d.DocumentType == lienWaiverType).ToList();

			var conditionalPartial = typeExtension.GetLienWaiverConditionalPartialType();
			var unconditionalPartial = typeExtension.GetLienWaiverUnconditionalPartialType();

			var conditionalFinal = typeExtension.GetLienWaiverConditionalFinalType();
			var unconditionalFinal = typeExtension.GetLienWaiverUnconditionalFinalType();

			foreach (var document in selectedDocuments)
			{
				var previousType = document.DocumentTypeValue;
				var newType = document.DocumentTypeValue;
				var previousTypeLabel = string.Empty;
				if (document.DocumentTypeValue == conditionalPartial.AttributeId)
				{
					newType = conditionalFinal.AttributeId;
					previousTypeLabel = conditionalPartial.Value;
				}
				else if (document.DocumentTypeValue == unconditionalPartial.AttributeId)
				{
					newType = unconditionalFinal.AttributeId;
					previousTypeLabel = unconditionalPartial.Value;
				}
				else if (document.DocumentTypeValue == conditionalFinal.AttributeId)
				{
					previousTypeLabel = conditionalFinal.Value;
				}
				else if (document.DocumentTypeValue == unconditionalFinal.AttributeId)
				{
					previousTypeLabel = unconditionalFinal.Value;
				}

				try
				{
					APPaymentEntryLienWaiver.RecalculateLWAmount(this, document);
					Documents.SetValueExt<ComplianceDocument.documentTypeValue>(document, newType);
					Documents.Cache.PersistUpdated(document);
				}
				catch (Exception ex)
				{
					Documents.SetValueExt<ComplianceDocument.documentTypeValue>(document, previousType);
					Documents.Cache.RaiseExceptionHandling<ComplianceDocument.documentTypeValue>(document, previousTypeLabel, ex);
				}
			}

			Save.Press();
		}

	}

	public class ComplianceDocumentEntryExt : ComplianceViewEntityExtension<ComplianceDocumentEntry, ComplianceDocument> {
		public static bool IsActive()
		{
			return true;
		}
	}

	public class ComplianceDocumentEntryComplianceDocumentTypeExt: ComplianceDocumentTypeExtension<ComplianceDocumentEntry> {
		public static bool IsActive()
		{
			return true;
		}
	}

}
