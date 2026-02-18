using PX.Data;


namespace PX.Objects.TX
{
	public class MappingTypesAttribute : PXStringListAttribute
	{
		public const string OneOrMoreCountires = "C";
		public const string OneOrMoreStates = "S";
		public const string OneOrMorePostalCodes = "P";

		public MappingTypesAttribute()
			: base(
			new string[] { OneOrMoreCountires, OneOrMoreStates, OneOrMorePostalCodes },
			new string[] { Messages.OneOrMoreCountires, Messages.OneOrMoreStates, Messages.OneOrMorePostalCodes })
		{ }

		public class oneOrMoreCountires : PX.Data.BQL.BqlString.Constant<oneOrMoreCountires>
		{
			public oneOrMoreCountires() : base(OneOrMoreCountires) { }
		}

		public class oneOrMoreStates : PX.Data.BQL.BqlString.Constant<oneOrMoreStates>
		{
			public oneOrMoreStates() : base(OneOrMoreStates) { }
		}

		public class oneOrMorePostalCodes : PX.Data.BQL.BqlString.Constant<oneOrMorePostalCodes>
		{
			public oneOrMorePostalCodes() : base(OneOrMorePostalCodes) { }
		}
	}
}
