#nullable enable
using PX.Commerce.Amazon.Sync.Interfaces;

namespace PX.Commerce.Amazon.Sync.Utility;

/// <summary>
/// Provides functionality for parsing open statement periods.
/// </summary>
public class OpenStatementPeriodParser : StatementPeriodParser, IOpenStatementPeriodParser
{
	/// <inheritdoc/>
	protected override bool IsOpenPeriodValid => true;
}
