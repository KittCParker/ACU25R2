#nullable enable

using PX.Data;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public class FetchCommand
	{
		public PXView View { get; }
		public object[] Parameters { get; }

		public FetchCommand(PXView view, IEnumerable<object> parameters) =>
			(View, Parameters) = (view, parameters.ToArray());
	}
}
