#nullable enable

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public abstract class SingleProjectExtension<
		TGraph,
		TDocument,
		TDocumentProjectID,
		TDocumentHasMultipleProjects,
		TDocumentExtension,
		TDetail,
		TDetailProjectID>
		: PXGraphExtension<TGraph>
		where TGraph : PXGraph<TGraph, TDocument>
		where TDocument : class, IProjectHeader, IProjectTaxes, IBqlTable, new()
		where TDocumentProjectID : BqlInt.Field<TDocumentProjectID>
		where TDocumentHasMultipleProjects : BqlBool.Field<TDocumentHasMultipleProjects>
		where TDocumentExtension : PXCacheExtension, IExtends<TDocument>, ISingleProjectExtension
		where TDetail : class, IProjectLine, IBqlTable, new()
		where TDetailProjectID : BqlInt.Field<TDetailProjectID>
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		[PXHidden]
		public PXSetup<PMSetup> ProjectSettings = default!;

		protected abstract PXSelectBase<TDocument> Document { get; }
		protected abstract PXSelectBase<TDetail> Details { get; }

		protected virtual bool IsSingleProjectOnlyMode => false;

		protected virtual bool IsDetailLineIgnored(TDetail? detail) => false;

		protected virtual void _(Events.FieldSelecting<TDocument, TDocumentProjectID> e)
		{
			if (e.Row == null)
				return;

			if (e.Row.HasMultipleProjects == true)
				e.ReturnValue = null;
		}

		protected virtual void _(Events.RowInserted<TDocument> e)
		{
			var document = e.Row;
			if (document != null)
				InitializeEmptyDocument(document);
		}

		protected virtual void _(Events.RowInserting<TDetail> e)
		{
			var detail = e.Row;
			if (detail == null || IsDetailLineIgnored(detail))
				return;

			if (!IsFromUI(e.ExternalCall))
				return;

			var documentProjectID = Document.Current.ProjectID;
			if (documentProjectID != null && documentProjectID != ProjectDefaultAttribute.NonProject())
			{
				e.Cache.SetValue<TDetailProjectID>(detail, documentProjectID);
				e.Cache.SetDefaultExt(detail, nameof(IProjectLine.TaskID));
			}
		}

		protected virtual void _(Events.RowInserted<TDetail> e)
		{
			var detail = e.Row;
			if (detail == null || IsDetailLineIgnored(detail))
				return;

			var projectID = detail.ProjectID;
			if (RecalculateHasMultipleProjects(null, projectID, countChange: +1) && IsFromUI(e.ExternalCall))
			{
				CorrectTaxZone();
			}
		}

		protected virtual void CorrectTaxZone()
		{
			if (new ProjectSettingsManager().CalculateProjectSpecificTaxes)
			{
				Document.Cache.SetDefaultExt(Document.Current, nameof(IProjectTaxes.TaxZoneID));
			}
		}

		protected virtual void _(Events.RowDeleted<TDetail> e)
		{
			var detail = e.Row;
			if (detail == null || IsDetailLineIgnored(detail))
				return;

			var cache = Document.Cache;
			var document = Document.Current;
			TDetail firstDetail = Details.Select();
			if (firstDetail != null)
			{
				var projectID = detail.ProjectID;
				if (RecalculateHasMultipleProjects(projectID, null, countChange: -1) && IsFromUI(e.ExternalCall))
				{
					CorrectTaxZone();
				}
			}
			else
			{
				InitializeEmptyDocument(document);
				cache.SetValue<TDocumentHasMultipleProjects>(document, false);
			}
		}

		protected virtual void _(Events.FieldVerifying<TDocument, TDocumentProjectID> e)
		{
			if (e.NewValue != null)
				return;

			if (e.OldValue != null && !IsSingleProjectOnlyMode)
				e.NewValue = ProjectDefaultAttribute.NonProject();
		}

		protected virtual void _(Events.FieldUpdating<TDocument, TDocumentProjectID> e)
		{
			var document = e.Row;
			if (document == null)
				return;

			if (!IsFromUI(externalCall: true))
				return;

			// User changes project from <Multiple Projects> to X.
			// FieldUpdated isn't called because internally no change (X -> X).
			if (document.HasMultipleProjects == true
				&& e.OldValue as int? == ProjectDefaultAttribute.NonProject()
				&& e.NewValue as string == ProjectSettings.Current.NonProjectCode)
			{
				SetSingleProject(document, ProjectDefaultAttribute.NonProject());
			}
		}

		protected virtual void _(Events.FieldUpdated<TDocument, TDocumentProjectID> e)
		{
			var document = e.Row;
			if (document == null)
				return;

			if (IsFromUI(e.ExternalCall))
				SetSingleProject(document, e.NewValue as int?);
		}

		protected virtual void SetSingleProject(TDocument document, int? newProjectID)
		{
			if (newProjectID == null)
				return;

			var count = 0;
			foreach (TDetail detail in Details.Select())
			{
				count++;
				var oldProjectID = detail.ProjectID;
				if (oldProjectID == newProjectID)
					continue;

				Details.Cache.SetValue<TDetailProjectID>(detail, newProjectID);
				if (PXAccess.FeatureInstalled<FeaturesSet.costCodes>() && newProjectID == ProjectDefaultAttribute.NonProject())
				{
					Details.Cache.SetValue(detail, nameof(IProjectLine.CostCodeID), null);
				}

				try
				{
					Details.Update(detail);
				}
				catch (PXException error)
				{
					var state = (PXFieldState) Document.Cache.GetStateExt<TDocumentProjectID>(document);
					Details.Cache.RaiseExceptionHandling<TDetailProjectID>(detail, state.Value, error);
				}
			}

			var idForSum = GetSumID(newProjectID);
			SetProjectIDSums(document, count, count * idForSum, count * idForSum * idForSum);

			Document.Cache.SetValueExt<TDocumentHasMultipleProjects>(document, false);
		}

		protected virtual void _(Events.RowUpdated<TDetail> e)
		{
			var oldDetail = e.OldRow;
			var detail = e.Row;
			if (oldDetail == null || detail == null || oldDetail.ProjectID == detail.ProjectID
				|| IsDetailLineIgnored(detail))
				return;

			// It will be handled in RowInserted.
			if (Details.Cache.GetStatus(detail) == PXEntryStatus.Notchanged)
				return;
			if(RecalculateHasMultipleProjects(oldDetail.ProjectID, detail.ProjectID, countChange: 0)
				&& IsFromUI(e.ExternalCall))
			{
				CorrectTaxZone();
			}
		}

		protected virtual void SetProjectIDSums(TDocument document, int? count, long? sumID, long? squareSumID)
		{
			Document.Cache.SetValue(document, nameof(ISingleProjectExtension.DetailCount), count);
			Document.Cache.SetValue(document, nameof(ISingleProjectExtension.SumProjectID), sumID);
			Document.Cache.SetValue(document, nameof(ISingleProjectExtension.SquareSumProjectID), squareSumID);
		}

		protected virtual void InitializeEmptyDocument(TDocument document)
			=> SetProjectIDSums(document, count: 0, sumID: 0L, squareSumID: 0L);

		protected virtual bool RecalculateHasMultipleProjects(int? oldProjectID, int? newProjectID, int countChange)
		{
			var document = Document.Current;
			if (document == null)
				return false;

			var documentProjectID = document.ProjectID;
			var (count, sumID, squareSumID) = GetSingleProjectExtension(document);
			var newID = GetSumID(newProjectID);
			if (count == null || sumID == null || squareSumID == null)
			{
				(count, sumID, squareSumID) = CalculateProjectIDSums();
			}
			else
			{
				var oldID = GetSumID(oldProjectID);
				sumID += newID - oldID;
				squareSumID += newID * newID - oldID * oldID;
				count += countChange;
			}

			SetProjectIDSums(document, count, sumID, squareSumID);

			if (countChange < 0)
			{
				TDetail firstDetail = Details.Select();
				newProjectID = firstDetail != null ? firstDetail.ProjectID : null;
				newID = GetSumID(newProjectID);
			}
			var hasMultipleProjects = sumID != count * newID
				|| squareSumID != count * newID * newID;

			Document.Cache.SetValue<TDocumentHasMultipleProjects>(document, hasMultipleProjects);
			Document.Cache.MarkUpdated(document);

			if (!hasMultipleProjects && newProjectID != null && newProjectID != documentProjectID)
			{
				Document.Cache.SetValue<TDocumentProjectID>(document, newProjectID);
				Document.Cache.MarkUpdated(document);
				return true;
			}
			else if (hasMultipleProjects && documentProjectID != ProjectDefaultAttribute.NonProject())
			{
				Document.Cache.SetValue<TDocumentProjectID>(document, ProjectDefaultAttribute.NonProject());
				Document.Cache.MarkUpdated(document);
				return true;
			}

			return false;
		}

		protected (int Count, long SumID, long SquareSumID) CalculateProjectIDSums()
		{
			var count = 0;
			var sumID = 0L;
			var squareSumID = 0L;
			foreach (TDetail detail in Details.Select())
			{
				count++;
				var projectID = detail.ProjectID;
				var id = GetSumID(projectID);
				sumID += id;
				squareSumID += id * id;
			}
			return (count, sumID, squareSumID);
		}

		protected long GetSumID(int? id) => id switch
		{
			null => 0L,
			_ when id == ProjectDefaultAttribute.NonProject() => -1L,
			_ => (long)id
		};

		protected ISingleProjectExtension GetSingleProjectExtension(TDocument document)
			=> Document.Cache.GetExtension<TDocumentExtension>(document);

		protected bool IsFromUI(bool externalCall) =>
			externalCall && !Base.IsImport && !Base.IsImportFromExcel && !Base.IsCopyPasteContext;
	}
}
