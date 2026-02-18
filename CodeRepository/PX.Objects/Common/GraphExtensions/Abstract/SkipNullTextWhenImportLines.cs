using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;

namespace PX.Objects.Common.GraphExtensions
{
	public abstract class SkipNullTextWhenImportLines<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, PXImportAttribute.IPXPrepareItems
	{
		protected virtual string NullText { get => PXMessages.LocalizeNoPrefix(IN.Messages.EmptyLS); }

		protected abstract PXSelectBase LinesView { get; }

		protected abstract IEnumerable<Type> FieldsWithNullText();

		// Acuminator disable once PX1096 PXOverrideSignatureMismatch [The method is guaranteed by the TGraph restrictions]
		/// Overrides <seealso cref="PXImportAttribute.IPXPrepareItems.PrepareImportRow(string, IDictionary, IDictionary)" />
		[PXOverride]
		public bool PrepareImportRow(string viewName, IDictionary keys, IDictionary values,
			Func<string, IDictionary, IDictionary, bool> base_PrepareImportRow)
		{
			if (viewName.Equals(LinesView.Name, StringComparison.InvariantCultureIgnoreCase))
			{
				foreach (var field in FieldsWithNullText())
					ClearNullText(values, field);
			}

			return base_PrepareImportRow(viewName, keys, values);
		}

		protected virtual bool ClearNullText(IDictionary values, Type field)
		{
			var fieldName = LinesView.Cache.GetField(field);
			if (values.Contains(fieldName))
			{
				var fieldValue = values[fieldName] as string;
				fieldValue = fieldValue?.Trim();

				if (!string.IsNullOrEmpty(fieldValue) && fieldValue.Equals(NullText, StringComparison.InvariantCultureIgnoreCase))
				{
					values[fieldName] = null;
					return true;
				}
			}
			return false;
		}
	}
}
