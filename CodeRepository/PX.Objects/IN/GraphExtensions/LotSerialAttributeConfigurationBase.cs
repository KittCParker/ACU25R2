using PX.CS;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.IN.DAC.Projections;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class LotSerialAttributeConfigurationBase<TGraph> : LotSerialGraphExtBase<TGraph>
		where TGraph : PXGraph
	{
		/// Overrides <seealso cref="PXGraph.PostPersist()"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void PostPersist()
		{
			PXSelectorAttribute.ClearGlobalCache<InventoryItemLotSerialAttributes>();
		}

		/// Overrides <seealso cref="PXGraph.PerformPersist(PXGraph.IPersistPerformer)"/>
		[PXOverride]
		public void PerformPersist(PXGraph.IPersistPerformer persister,
			Action<PXGraph.IPersistPerformer> base_PerformPersist)
		{
			// we need to check Inserted collection because LotSerialAttributes are in ReadOnly scope
			bool updateScreenAttributes = IsAttributeCacheDirty();

			ExecutePerformPersist(persister, base_PerformPersist);

			if (updateScreenAttributes)
				UpdateScreenAttributes();
		}

		protected virtual void ExecutePerformPersist(PXGraph.IPersistPerformer persister,
			Action<PXGraph.IPersistPerformer> base_PerformPersist)
		{
			base_PerformPersist(persister);
		}

		protected abstract bool IsAttributeCacheDirty();

		private void UpdateScreenAttributes()
		{
			var attributeIDs =
				SelectFrom<INItemLotSerialAttribute>
				.AggregateTo<GroupBy<INItemLotSerialAttribute.attributeID>>
				.View.Select(Base)
				.RowCast<INItemLotSerialAttribute>()
				.Select(s => s.AttributeID)
				.ToHashSet(StringComparer.OrdinalIgnoreCase);

			var screenAttributeIDs =
				KeyValueHelper.GetAttributeFields(LotSerialAttributesMaintenanceScreenID)
				.Select(s => ConvertFieldNameToAttributeID(s.Item1.Name))
				.ToHashSet(StringComparer.OrdinalIgnoreCase);

			var screenAttributeGraph = new Lazy<CSAttributeMaint2>(() => PXGraph.CreateInstance<CSAttributeMaint2>());

			foreach (var attributeID in screenAttributeIDs.Where(id => !attributeIDs.Contains(id)))
			{
				DeleteScreenAttribute(screenAttributeGraph.Value, attributeID);
			}

			foreach (var attributeID in attributeIDs.Where(id => !screenAttributeIDs.Contains(id)))
			{
				AddScreenAttribute(screenAttributeGraph.Value, attributeID);
			}

			if (screenAttributeGraph.IsValueCreated)
				screenAttributeGraph.Value.Save.Press();

			_attributes = null;
		}

		private void DeleteScreenAttribute(CSAttributeMaint2 graph, string attributeID)
		{
			graph.ScreenSettings.Current.ScreenID = LotSerialAttributesMaintenanceScreenID;

			var adapter = new PXAdapter(new PXView.Dummy(graph, graph.ScreenSettings.View.BqlSelect,
				new List<object>() { graph.ScreenSettings.Current }));

			adapter.CommandArguments = ConvertAttributeIDToFieldName(attributeID);

			graph.del(adapter);
		}

		private void AddScreenAttribute(CSAttributeMaint2 graph, string attributeID)
		{
			graph.ScreenSettings.Current.ScreenID = LotSerialAttributesMaintenanceScreenID;
			graph.NewAttrib.View.Answer = WebDialogResult.OK;
			graph.NewAttrib.Current.Column = 1;
			graph.NewAttrib.Current.Row = GetScreenAttributeMaxRow() + 1;
			graph.NewAttrib.Current.AttributeID = attributeID;
			graph.AddAttrib.Press();
		}

		private int GetScreenAttributeMaxRow()
		{
			var attributes = KeyValueHelper.GetAttributeFields(LotSerialAttributesMaintenanceScreenID);
			int maxRow = 0;
			foreach (var attr in attributes)
			{
				if (maxRow < attr.Item3)
					maxRow = attr.Item3;
			}
			return maxRow;
		}

	}
}
