using System;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;

namespace PX.Objects.EP.Graphs.EPEventMaint.Extensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EPEventMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Child_Actions<EPEventMaint_ActivityDetailsExt, EP.EPEventMaint, CRActivity, CRActivity.noteID>
	{
		protected override void _(Events.RowSelected<CRActivity> e)
		{
			base._(e);
			CRActivity row = e.Row as CRActivity;
			if (row == null)
				return;

			string status = ((string)e.Cache.GetValueOriginal<CRActivity.uistatus>(row) ?? ActivityStatusListAttribute.Open);
			bool editable = status == ActivityStatusListAttribute.Open || status == ActivityStatusListAttribute.Draft || status == ActivityStatusListAttribute.InProcess;
			RemoveActivity.SetVisible(true);
			RemoveActivity.SetEnabled(editable);

			NewEvent.SetVisible(false);
			NewTask.SetVisible(false);
		}
	}

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class EPEventMaint_ActivityDetailsExt : ActivityDetailsExt_Child<EP.EPEventMaint, CRActivity, CRActivity.noteID>
	{
		public override Type GetBAccountIDCommand() => typeof(CRActivity.bAccountID);
		public override Type GetContactIDCommand() => typeof(CRActivity.contactID);

		protected virtual void _(Events.RowSelected<CRActivity> e)
		{
			CRActivity row = e.Row as CRActivity;
			if (row == null)
				return;

			string origStatus = (string)e.Cache.GetValueOriginal<CRActivity.uistatus>(row) ?? ActivityStatusListAttribute.Open;

			bool isCanEdit = Base.IsCurrentUserCanEditEvent(row);
			bool editable = isCanEdit && origStatus == ActivityStatusListAttribute.Open;

			this.Activities.View.Cache.AllowUpdate = false;
			this.Activities.View.Cache.AllowInsert = editable;
		}

		protected virtual void _(Events.RowSelected<PMTimeActivity> e)
		{
			var row = e.Row as PMTimeActivity;
			if (row == null) return;

			(
				row.TimeSpent,
				row.OvertimeSpent,
				row.TimeBillable,
				row.OvertimeBillable
			) = this.GetChildrenTimeTotals(row.RefNoteID);

			var cache = e.Cache;

			PXUIFieldAttribute.SetEnabled<PMTimeActivity.timeSpent>(cache, row, false);
			PXUIFieldAttribute.SetEnabled<PMTimeActivity.overtimeSpent>(cache, row, false);
			PXUIFieldAttribute.SetEnabled<PMTimeActivity.timeBillable>(cache, row, false);
			PXUIFieldAttribute.SetEnabled<PMTimeActivity.overtimeBillable>(cache, row, false);
		}

		protected virtual void _(Events.RowSelecting<PMTimeActivity> e)
		{
			using (new PXConnectionScope())
			{
				var row = e.Row as PMTimeActivity;
				if (row == null) return;

				(
					row.TimeSpent,
					row.OvertimeSpent,
					row.TimeBillable,
					row.OvertimeBillable
				) = this.GetChildrenTimeTotals(row.RefNoteID);
			}
		}
	}
}
