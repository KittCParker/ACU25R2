using PX.Data;

namespace PX.Objects.AM.Attributes
{
    /// <summary>
    /// String attribute for formula based fields.
    /// Helps to identify all formula fields.
    /// </summary>
    public class FormulaStringAttribute : PXDBStringAttribute
    {
        public FormulaStringAttribute()
        {
            IsUnicode = true;
        }

        public FormulaStringAttribute(int length) : base(length)
        {
            IsUnicode = true;
        }
    }

    /// <summary>
    /// FormulaEditor attribute for formula based fields.
    /// Helps to identify all formula Editor fields.
    /// </summary>
 	[PXFormulaEditor.AddOperators]
	[PXFormulaEditor.AddFunctions]
	public class ConfigFormulaEditorAttribute : PXFormulaEditorAttribute
	{
		public ConfigFormulaEditorAttribute()
		{
			base.IsDBField = true;
		}
	}

}
