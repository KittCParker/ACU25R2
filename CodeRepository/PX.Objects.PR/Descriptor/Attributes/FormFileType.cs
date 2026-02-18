using PX.Data;

namespace PX.Objects.PR
{
	public class FormFileType
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { PDF, XML },
				new string[] { PDF, XML })
			{ }
		}

		public class pdf : PX.Data.BQL.BqlString.Constant<pdf>
		{
			public pdf() : base(PDF) { }
		}

		public class xml : PX.Data.BQL.BqlString.Constant<xml>
		{
			public xml() : base(XML) { }
		}

		public const string PDF = "PDF";
		public const string XML = "XML";
	}
}
