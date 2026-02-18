#nullable enable
using System.Collections.Generic;

using PX.CCProcessingBase.Interfaces.V2;

namespace PX.Objects.AR.CCPaymentProcessing.Wrappers.Interfaces
{
	public interface ITerminalProcessingWrapper
	{
		POSTerminalData GetTerminal(string terminalID);
		IEnumerable<POSTerminalData> GetTerminals();
	}
}
