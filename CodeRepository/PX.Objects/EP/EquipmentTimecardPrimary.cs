using PX.Data;

namespace PX.Objects.EP
{
	public class EquipmentTimecardPrimary : PXGraph<EquipmentTimecardPrimary>
	{
		[PXFilterable()]
		public PXSelectJoin<EPEquipmentTimeCard,
			LeftJoin<EPEquipmentTimeCardSpentTotals, On<EPEquipmentTimeCardSpentTotals.timeCardCD, Equal<EPEquipmentTimeCard.timeCardCD>>,
			LeftJoin<EPEquipmentTimeCardBillableTotals, On<EPEquipmentTimeCardBillableTotals.timeCardCD, Equal<EPEquipmentTimeCard.timeCardCD>>,
			LeftJoin<EPEquipmentTimeCardEx, On<EPEquipmentTimeCard.timeCardCD, Equal<EPEquipmentTimeCardEx.origTimeCardCD>>>>>,
			Where<EPEquipmentTimeCardEx.timeCardCD, IsNull>,
			OrderBy<Desc<EPEquipmentTimeCard.timeCardCD>>> Items;

		public EquipmentTimecardPrimary()
		{
			Items.AllowDelete = false;
			Items.AllowInsert = false;
			Items.AllowUpdate = false;
		}

		#region CRUD Actions

		public PXAction<EPEquipmentTimeCard> createDetail;
		[PXUIField(DisplayName = "Create")]
		[PXButton(Tooltip = Messages.AddNewTimecardToolTip, ImageKey = PX.Web.UI.Sprite.Main.AddNew)]
		[PXEntryScreenRights(typeof(EPTimeCard), nameof(EquipmentTimeCardMaint.Insert))]
		protected virtual void CreateDetail()
		{
			using (new PXPreserveScope())
			{
				EquipmentTimeCardMaint graph = (EquipmentTimeCardMaint)PXGraph.CreateInstance(typeof(EquipmentTimeCardMaint));
				graph.Clear(PXClearOption.ClearAll);
				graph.Document.Insert();
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			}
		}

		public PXAction<EPEquipmentTimeCard> updateDetail;
		[PXUIField(DisplayName = "Update")]
		[PXButton(Tooltip = Messages.EditTimecardToolTip, ImageKey = PX.Web.UI.Sprite.Main.RecordEdit)]
		protected virtual void UpdateDetail()
		{
			if (Items.Current == null) return;

			PXRedirectHelper.TryRedirect(this, Items.Current, PXRedirectHelper.WindowMode.InlineWindow);
		}

		public PXAction<EPEquipmentTimeCard> deleteDetail;
		[PXUIField(DisplayName = "Delete")]
		[PXDeleteButton(Tooltip = Messages.DeleteTimecardToolTip)]
		[PXEntryScreenRights(typeof(EPEquipmentTimeCard))]
		protected void DeleteDetail()
		{
			if (Items.Current == null) return;

			using (new PXPreserveScope())
			{
				EquipmentTimeCardMaint graph = (EquipmentTimeCardMaint)PXGraph.CreateInstance(typeof(EquipmentTimeCardMaint));
				graph.Clear(PXClearOption.ClearAll);
				graph.Document.Current = graph.Document.Search<EPEquipmentTimeCard.timeCardCD>(Items.Current.TimeCardCD);
				graph.Delete.Press();
			}
		}

		#endregion


		public partial class EPEquipmentTimeCardEx : EPEquipmentTimeCard
		{
			public new abstract class timeCardCD : PX.Data.BQL.BqlString.Field<timeCardCD> { }
			public new abstract class origTimeCardCD : PX.Data.BQL.BqlString.Field<origTimeCardCD> { }
		}
	}
}

