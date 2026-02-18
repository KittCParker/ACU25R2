#nullable enable

using System;

using PX.Data;

namespace PX.Objects.PM
{
	public class ReportNotePrimaryGraphAttribute : PXPrimaryGraphBaseAttribute
	{
		public ReportNotePrimaryGraphAttribute(string noteFieldName)
		{
			NoteFieldName = noteFieldName;
		}

		protected readonly string NoteFieldName;

		public override Type GetGraphType(PXCache cache, ref object row, bool checkRights, Type preferedType)
		{
			var defaultType = cache.Graph.GetType();
			if (row == null)
				return defaultType;

			var noteID = cache.GetValue(row, NoteFieldName) as Guid?;
			if (noteID == null)
				return defaultType;

			// algorithm is similar to EntityHelper.NavigateToRow
			var entityHelper = new EntityHelper(cache.Graph);
			// without suspendTypeCalculation GetEntityRow returns APRegister instead of APInvoice
			var entityRow = entityHelper.GetEntityRow(noteID, suspendTypeCalculation: true);
			if (entityRow == null)
				return defaultType;

			var primaryGraph = entityHelper.GetPrimaryGraph(entityRow, checkRights)?.GetType();
			if (primaryGraph != null)
			{
				row = entityRow;
			}
			return primaryGraph ?? defaultType;
		}
	}
}
