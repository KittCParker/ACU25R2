using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Compliance.CL.DAC;
using PX.Objects.CN.Compliance.CL.Descriptor.Attributes.LienWaiver;
using PX.Objects.CN.Compliance.CL.Services;
using PX.Objects.CN.Compliance.Descriptor;
using PX.Objects.CN.Subcontracts.SC.DAC;
using PX.Objects.PM;
using PX.Objects.PO;

namespace PX.Objects.CN.Compliance.CL.Descriptor.Attributes
{
	public class ComplianceDocumentLienWaiverTypeAttribute : PXEventSubscriberAttribute, IPXRowPersistingSubscriber
	{
		public void RowPersisting(PXCache cache, PXRowPersistingEventArgs args)
		{
			if (args.Row is not ComplianceDocument complianceDocument || args.Operation == PXDBOperation.Delete)
			{
				return;
			}

			var lienWaiverDocumentTypeId= GetLienWaiverDocumentTypeId(cache.Graph);

			if (lienWaiverDocumentTypeId != null
			    && complianceDocument.DocumentType != lienWaiverDocumentTypeId)
			{
				return;
			}

			if (complianceDocument.ProjectID == null)
			{
				cache.RaiseExceptionHandling<ComplianceDocument.projectID>(complianceDocument, complianceDocument.ProjectID,
					new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<ComplianceDocument.projectID>(cache)));
			}

			if (complianceDocument.VendorID == null)
			{
				cache.RaiseExceptionHandling<ComplianceDocument.vendorID>(complianceDocument, complianceDocument.VendorID,
					new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<ComplianceDocument.vendorID>(cache)));
			}

			if (complianceDocument.DocumentTypeValue == null)
			{
				cache.RaiseExceptionHandling<ComplianceDocument.documentTypeValue>(complianceDocument, complianceDocument.DocumentTypeValue,
					new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<ComplianceDocument.documentTypeValue>(cache)));
			}

			ComplianceDocument origDocument = cache.GetOriginal(args.Row) as ComplianceDocument;

			if (origDocument == null)
				return;

			if (origDocument.ProjectID != complianceDocument.ProjectID ||
				origDocument.CostTaskID != complianceDocument.CostTaskID ||
				origDocument.DocumentTypeValue != complianceDocument.DocumentTypeValue ||
				origDocument.Subcontract != complianceDocument.Subcontract ||
				origDocument.PurchaseOrder != complianceDocument.PurchaseOrder
				)
			{
				ValidateNoFinalLienWaiverExists(cache, complianceDocument);
			}
		}

		private static POOrder GetPurchaseOrder(PXCache cache, Guid? complianceDocumentRefId)
		{
			var reference =
				new SelectFrom<ComplianceDocumentReference>.Where<
					ComplianceDocumentReference.complianceDocumentReferenceId.IsEqual<P.AsGuid>>.View(cache.Graph).SelectSingle(complianceDocumentRefId);
			var select = new SelectFrom<POOrder>.Where<POOrder.orderType.IsEqual<P.AsString>.And<POOrder.orderNbr.IsEqual<P.AsString>>>.View(cache.Graph);
			return select.SelectSingle(reference.Type, reference.ReferenceNumber);
		}

		/// <summary>
		/// Validates that no final lien waiver exists under the current grouping condition.
		/// </summary>
		/// <param name="cache">A cache for execution of select queries.</param>
		/// <param name="complianceDocument">A lien waiver to validate.</param>
		/// <exception cref="PXSetPropertyException{documentTypeValue}">An exception that shows that a final lien waiver exists for the current grouping condition.</exception>
		public static void ValidateNoFinalLienWaiverExists(PXCache cache, ComplianceDocument complianceDocument)
		{
			var lienWaiverDocumentTypeId= GetLienWaiverDocumentTypeId(cache.Graph);
			var conditionalPartialType = GetLienWaiverConditionalPartialTypeId(cache.Graph);
			var conditionalFinalType = GetLienWaiverConditionalFinalTypeId(cache.Graph);
			var unconditionalPartialType = GetLienWaiverUnconditionalPartialTypeId(cache.Graph);
			var unconditionalFinalType = GetLienWaiverUnconditionalFinalTypeId(cache.Graph);

			var setup = new SelectFrom<LienWaiverSetup>.View.ReadOnly(cache.Graph).SelectSingle();

			string groupBy;
			int? finalTypeToSearch;

			if (complianceDocument.DocumentTypeValue == conditionalPartialType ||
			    complianceDocument.DocumentTypeValue == conditionalFinalType)
			{
				groupBy = setup.GroupByConditional;
				finalTypeToSearch = conditionalFinalType;
			} else if (complianceDocument.DocumentTypeValue == unconditionalPartialType ||
			           complianceDocument.DocumentTypeValue == unconditionalFinalType)
			{
				groupBy = setup.GroupByUnconditional;
				finalTypeToSearch = unconditionalFinalType;
			}
			else
			{
				return;
			}

			var existingFinalSelect =
				new SelectFrom<ComplianceDocument>
					.Where<ComplianceDocument.documentType.IsEqual<P.AsInt>
						.And<ComplianceDocument.documentTypeValue.IsEqual<P.AsInt>>
						.And<Brackets<P.AsGuid.IsNull.Or<ComplianceDocument.noteID.IsNotEqual<P.AsGuid>>>>
						.And<Brackets<ComplianceDocument.isVoided.IsEqual<False>.Or<ComplianceDocument.isVoided.IsNull>>>
						.And<ComplianceDocument.projectID.IsEqual<P.AsInt>>>.View(cache.Graph);

			ComplianceDocument existingFinal;
			switch (groupBy)
			{
				case LienWaiverGroupBySource.Project:
					existingFinal = existingFinalSelect.SelectSingle(lienWaiverDocumentTypeId, finalTypeToSearch, complianceDocument.NoteID, complianceDocument.NoteID,
						complianceDocument.ProjectID);
					if (existingFinal != null)
					{
						var project = PMProject.PK.Find(cache.Graph, complianceDocument.ProjectID);
						PXTrace.WriteError(ComplianceMessages.LienWaiver.FinalLienWaiverExistsForCombination, project.ContractCD, string.Empty, string.Empty);
						throw new PXSetPropertyException<ComplianceDocument.documentTypeValue>(ComplianceMessages.LienWaiver.FinalLienWaiverAlreadyExists, ComplianceLabels.LienWaiverSetup.Project);
					}
					break;

				case LienWaiverGroupBySource.ProjectTask:
					existingFinalSelect.WhereAnd<Where<ComplianceDocument.costTaskID.IsEqual<P.AsInt>>>();
					existingFinal = existingFinalSelect.SelectSingle(lienWaiverDocumentTypeId, finalTypeToSearch, complianceDocument.NoteID, complianceDocument.NoteID,
						complianceDocument.ProjectID, complianceDocument.CostTaskID);
					if (existingFinal != null) {
						var project = PMProject.PK.Find(cache.Graph, complianceDocument.ProjectID);
						var task = PMTask.PK.Find(cache.Graph, complianceDocument.ProjectID, complianceDocument.CostTaskID);
						PXTrace.WriteError(ComplianceMessages.LienWaiver.FinalLienWaiverExistsForCombination, project.ContractCD, task.TaskCD, string.Empty);
						throw new PXSetPropertyException<ComplianceDocument.documentTypeValue>(ComplianceMessages.LienWaiver.FinalLienWaiverAlreadyExists, ComplianceLabels.LienWaiverSetup.ProjectTask);
					}
					break;

				case LienWaiverGroupBySource.CommitmentProject:
					if (complianceDocument.PurchaseOrder != null)
					{
						var commitment = GetPurchaseOrder(cache, complianceDocument.PurchaseOrder);
						existingFinalSelect.WhereAnd<Where<Exists<SelectFrom<ComplianceDocumentReference>.Where<ComplianceDocumentReference.complianceDocumentReferenceId.IsEqual<ComplianceDocument.purchaseOrder>.And<ComplianceDocumentReference.type.IsEqual<P.AsString>>.And<ComplianceDocumentReference.referenceNumber.IsEqual<P.AsString>>>>>>();
						existingFinal = existingFinalSelect.SelectSingle(lienWaiverDocumentTypeId, finalTypeToSearch, complianceDocument.NoteID, complianceDocument.NoteID,
							complianceDocument.ProjectID, commitment.OrderType, commitment.OrderNbr);
						if (existingFinal != null) {
							var project = PMProject.PK.Find(cache.Graph, complianceDocument.ProjectID);
							PXTrace.WriteError(ComplianceMessages.LienWaiver.FinalLienWaiverExistsForCombination, commitment.OrderNbr, project.ContractCD, string.Empty);
							throw new PXSetPropertyException<ComplianceDocument.documentTypeValue>(ComplianceMessages.LienWaiver.FinalLienWaiverAlreadyExists, ComplianceLabels.LienWaiverSetup.CommitmentProject);
						}
					} else if (complianceDocument.Subcontract != null)
					{
						existingFinalSelect.WhereAnd<Where<ComplianceDocument.subcontract.IsEqual<P.AsString>>>();
						existingFinal = existingFinalSelect.SelectSingle(lienWaiverDocumentTypeId, finalTypeToSearch, complianceDocument.NoteID, complianceDocument.NoteID,
							complianceDocument.ProjectID, complianceDocument.Subcontract);
						if (existingFinal != null) {
							var commitment = POOrder.PK.Find(cache.Graph, POOrderType.RegularSubcontract, complianceDocument.Subcontract);
							var project = PMProject.PK.Find(cache.Graph, complianceDocument.ProjectID);
							PXTrace.WriteError(ComplianceMessages.LienWaiver.FinalLienWaiverExistsForCombination, commitment.OrderNbr, project.ContractCD, string.Empty);
							throw new PXSetPropertyException<ComplianceDocument.documentTypeValue>(ComplianceMessages.LienWaiver.FinalLienWaiverAlreadyExists, ComplianceLabels.LienWaiverSetup.CommitmentProject);
						}
					}
					break;

				case LienWaiverGroupBySource.CommitmentProjectTask:
					if (complianceDocument.PurchaseOrder != null)
					{
						var commitment = GetPurchaseOrder(cache, complianceDocument.PurchaseOrder);
						existingFinalSelect.WhereAnd<Where<ComplianceDocument.costTaskID.IsEqual<P.AsInt>>>();
						existingFinalSelect.WhereAnd<Where<Exists<SelectFrom<ComplianceDocumentReference>.Where<ComplianceDocumentReference.complianceDocumentReferenceId.IsEqual<ComplianceDocument.purchaseOrder>.And<ComplianceDocumentReference.type.IsEqual<P.AsString>>.And<ComplianceDocumentReference.referenceNumber.IsEqual<P.AsString>>>>>>();
						existingFinal = existingFinalSelect.SelectSingle(lienWaiverDocumentTypeId, finalTypeToSearch, complianceDocument.NoteID, complianceDocument.NoteID,
							complianceDocument.ProjectID, complianceDocument.CostTaskID, commitment.OrderType, commitment.OrderNbr);
						if (existingFinal != null)
						{
							var project = PMProject.PK.Find(cache.Graph, complianceDocument.ProjectID);
							var task = PMTask.PK.Find(cache.Graph, complianceDocument.ProjectID, complianceDocument.CostTaskID);
							PXTrace.WriteError(ComplianceMessages.LienWaiver.FinalLienWaiverExistsForCombination, commitment.OrderNbr, project.ContractCD, task.TaskCD);
							throw new PXSetPropertyException<ComplianceDocument.documentTypeValue>(ComplianceMessages.LienWaiver.FinalLienWaiverAlreadyExists, ComplianceLabels.LienWaiverSetup.CommitmentProjectTask);
						}
					} else if (complianceDocument.Subcontract != null)
					{
						existingFinalSelect.WhereAnd<Where<ComplianceDocument.costTaskID.IsEqual<P.AsInt>>>();
						existingFinalSelect.WhereAnd<Where<ComplianceDocument.subcontract.IsEqual<P.AsString>>>();
						existingFinal = existingFinalSelect.SelectSingle(lienWaiverDocumentTypeId, finalTypeToSearch, complianceDocument.NoteID, complianceDocument.NoteID,
							complianceDocument.ProjectID, complianceDocument.CostTaskID, complianceDocument.Subcontract);
						if (existingFinal != null)
						{
							var commitment = POOrder.PK.Find(cache.Graph, POOrderType.RegularSubcontract, complianceDocument.Subcontract);
							var project = PMProject.PK.Find(cache.Graph, complianceDocument.ProjectID);
							var task = PMTask.PK.Find(cache.Graph, complianceDocument.ProjectID, complianceDocument.CostTaskID);
							PXTrace.WriteError(ComplianceMessages.LienWaiver.FinalLienWaiverExistsForCombination, commitment.OrderNbr, project.ContractCD, task.TaskCD);
							throw new PXSetPropertyException<ComplianceDocument.documentTypeValue>(ComplianceMessages.LienWaiver.FinalLienWaiverAlreadyExists, ComplianceLabels.LienWaiverSetup.CommitmentProjectTask);
						}
					}

					break;
			}
		}

		private static int? GetComplianceDocumentTypeId(PXGraph graph, string type)
		{
			var select = new SelectFrom<ComplianceAttributeType>
				.Where<ComplianceAttributeType.type.IsEqual<@P.AsString>>.View(graph);

			var result = select.SelectSingle(type);

			return result?.ComplianceAttributeTypeID;
		}

		private static int? GetComplianceDocumentTypeValueId(PXGraph graph, string type, string typeValue)
		{
			var select = new SelectFrom<ComplianceAttribute>
				.InnerJoin<ComplianceAttributeType>.On<ComplianceAttributeType.complianceAttributeTypeID.IsEqual<ComplianceAttribute.type>>
				.Where<ComplianceAttributeType.type.IsEqual<@P.AsString>.And<ComplianceAttribute.value.IsEqual<@P.AsString>>>.View(graph);

			var result = select.SelectSingle(type, typeValue);

			return result?.AttributeId;
		}

		private static int? GetLienWaiverDocumentTypeId(PXGraph graph)
		{
			return GetComplianceDocumentTypeId(graph, ComplianceDocumentType.LienWaiver);
		}

		private static int? GetLienWaiverConditionalPartialTypeId(PXGraph graph)
		{
			return GetComplianceDocumentTypeValueId(graph, ComplianceDocumentType.LienWaiver, Descriptor.Constants.LienWaiverDocumentTypeValues.ConditionalPartial);
		}

		private static int? GetLienWaiverUnconditionalPartialTypeId(PXGraph graph)
		{
			return GetComplianceDocumentTypeValueId(graph, ComplianceDocumentType.LienWaiver, Constants.LienWaiverDocumentTypeValues.UnconditionalPartial);
		}

		private static int? GetLienWaiverConditionalFinalTypeId(PXGraph graph)
		{
			return GetComplianceDocumentTypeValueId(graph, ComplianceDocumentType.LienWaiver, Constants.LienWaiverDocumentTypeValues.ConditionalFinal);
		}

		private static int? GetLienWaiverUnconditionalFinalTypeId(PXGraph graph)
		{
			return GetComplianceDocumentTypeValueId(graph, ComplianceDocumentType.LienWaiver, Constants.LienWaiverDocumentTypeValues.UnconditionalFinal);
		}
	}
}
