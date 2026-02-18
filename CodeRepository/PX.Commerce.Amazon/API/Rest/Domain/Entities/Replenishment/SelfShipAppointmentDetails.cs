#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Appointment details for carrier pickup or fulfillment center appointments.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class SelfShipAppointmentDetails : BCAPIEntity
{
	/// <summary>
	/// Identifier for appointment.
	/// </summary>
	[JsonProperty("appointmentId")]
	public string? AappointmentId { get; set; }

	/// <summary>
	/// An appointment slot time with start and end.
	/// </summary>
	[JsonProperty("appointmentSlotTime")]
	public AppointmentSlotTime? AppointmentSlotTime { get; set; }

	/// <summary>
	/// Status of the appointment.
	/// </summary>
	[JsonProperty("appointmentStatus")]
	public string? AppointmentStatus { get; set; }
}
