using System;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using static PX.Objects.CR.CRActivity;

namespace PX.Objects.EP
{
	public class CRBaseActivityMaint<TGraph, TMaster> : PXGraph<TGraph>, IActivityMaint 
		where TGraph : PXGraph
		where TMaster : CRActivity, new()
	{
		#region Selects
		[PXHidden]
		public PXSelect<BAccount> BaseBAccount;

		[PXHidden]
		public PXSelect<AP.VendorR> BaseVendor;

		[PXHidden]
		public PXSelect<AR.Customer> BaseCustomer;

		[PXHidden]
		public PXSelect<EPEmployee> BaseEmployee;
		
		[PXHidden]
		public PXSelect<EPView> EPViews;

		[PXHidden]
		public PXSelect<CRActivityStatistics> Stats;
		#endregion

		#region Ctor
		public CRBaseActivityMaint()
		{
			Views.Caches.Remove(typeof(CRActivityStatistics));
			Views.Caches.Add(typeof(CRActivityStatistics));
		}
		#endregion
		
		#region Actions
		public PXSave<TMaster> Save;
		public PXCancel<TMaster> Cancel;
		public PXInsert<TMaster> Insert;
		#endregion

		#region Events

		protected virtual void _(Events.RowSelected<TMaster> e)
		{
			if (e.Row == null)
				return;

			AdjustProvidesCaseSolutionState(e.Cache, e.Row);
		}

		public virtual void AdjustProvidesCaseSolutionState(PXCache cache, TMaster row)
		{
			bool isVisible = false;
			bool isEnabled = true;

			if (
				row.RefNoteIDType == typeof(CRCase).FullName
				&& row.RefNoteID is Guid refNoteId
				&& row.NoteID is Guid activityNoteId)
			{
				CRCase @case =
					SelectFrom<CRCase>.Where<CRCase.noteID.IsEqual<@P.AsGuid>>
					.View
					.Select(this, refNoteId);

				if (@case != null)
				{
					var caseClass = CRCaseClass.PK.Find(this, @case.CaseClassID);
					if (caseClass?.TrackSolutionsInActivities is true)
					{
						isVisible = true;
					}

					if (@case.SolutionActivityNoteID == activityNoteId)
					{
						isEnabled = false;
					}
				}
			}

			cache.AdjustUI(row)
				.For(nameof(providesCaseSolution), ui => { ui.Visible = isVisible; ui.Enabled = isEnabled; });
		}

		#endregion

		#region IActivityMaint implementation
		public virtual void CancelRow(CRActivity row) {}

		public virtual void CompleteRow(CRActivity row) {}
		#endregion

		#region Methods

		protected virtual void MarkAs(PXCache cache, CRActivity row, int? contactID, int status)
		{
			if (IsImport || row.NoteID == null || contactID == null) return;

			var epviewSelect = new SelectFrom<EPView>
				.Where<
					EPView.noteID.IsEqual<@P.AsGuid>
					.And<EPView.contactID.IsEqual<@P.AsInt>>>
				.View(this);

			EPView epview = epviewSelect
				.Select(row.NoteID, contactID)
				.FirstOrDefault();

			bool dirty = EPViews.Cache.IsDirty;
			if (epview == null)
			{
				var epView = EPViews.Cache.Insert(
					new EPView
					{
						NoteID = row.NoteID,
						ContactID = contactID,
						Status = status,
					}
				);

				EPViews.Cache.PersistInserted(epView);
				epviewSelect.View.Clear();
				EPViews.Cache.SetStatus(epView, PXEntryStatus.Notchanged);
				EPViews.Cache.Current = null;
			}
			else if(status != epview.Status)
			{
				epview.Status = status;
				EPViews.Cache.PersistUpdated(epview);
			}
			EPViews.Cache.IsDirty = dirty;
		}

		#endregion
	}
}
