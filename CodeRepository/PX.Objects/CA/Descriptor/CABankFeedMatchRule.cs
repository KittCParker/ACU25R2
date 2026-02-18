using PX.Data;
using System;

namespace PX.Objects.CA
{
	public class CABankFeedMatchRule
	{
		public const string Empty = "N";
		public const string StartsWith = "S";
		public const string Contains = "C";
		public const string EndsWith = "E";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute(bool allowEmptyValue)
			{
				const string emptyLabel = " ";
				string[] values = new string[] { StartsWith, Contains, EndsWith };
				string[] labels = new string[] { Messages.StartsWith, Messages.Contains, Messages.EndsWith };
				string[] newValues = null;
				string[] newLabels = null;

				if (allowEmptyValue)
				{
					newValues = new string[4];
					newValues[0] = Empty;
					newLabels = new string[4];
					newLabels[0] = emptyLabel;
					Array.Copy(values, 0, newValues, 1, 3);
					Array.Copy(labels, 0, newLabels, 1, 3);
				}

				if (newValues != null)
				{
					_AllowedValues = newValues;
					_AllowedLabels = newLabels;
				}
				else
				{
					_AllowedValues = values;
					_AllowedLabels = labels;
				}

				_NeutralAllowedLabels = _AllowedLabels;
			}
		}
	}
}
