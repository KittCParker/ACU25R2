using PX.Data;
using PX.Data.BQL;

namespace PX.Objects.AM
{
	public static class AMP
	{
		public sealed class AsUnicodeString : BqlParameter<Required<Parameter.ofString>, IBqlString> { }
	}
}
