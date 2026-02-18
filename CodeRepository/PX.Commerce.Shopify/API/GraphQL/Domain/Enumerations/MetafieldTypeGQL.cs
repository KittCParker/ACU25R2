#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the possible values for the media content type.
/// </summary>
public static class MetafieldTypeGQL
{
	/// <summary>
	/// Holds a constant boolean type.
	/// </summary>
	/// <remarks>A true or false value.</remarks>
	public const string Boolean = "boolean";

	/// <summary>
	/// Holds a constant color type.
	/// </summary>
	/// <remarks>The hexadecimal code for a color. String value types can store up to five million characters.</remarks>
	public const string Color = "color";

	/// <summary>
	/// Holds a constant date type.
	/// </summary>
	/// <remarks>A date in ISO 8601 format without a presumed timezone.
	/// String value types can store up to five million characters.</remarks>
	public const string Date = "date";

	/// <summary>
	/// Holds a constant datetime type.
	/// </summary>
	/// <remarks>A date and time in ISO 8601 format without a presumed timezone. Defaults to Greenwich Mean Time (GMT).
	/// String value types can store up to five million characters.</remarks>
	public const string DateTime = "date_time";

	/// <summary>
	/// Holds a constant dimension type.
	/// </summary>
	/// <remarks>A value and a unit of length. Valid unit values: in, ft, yd, mm, cm, m.</remarks>
	public const string Dimension = "dimension";

	/// <summary>
	/// Holds a constant json type.
	/// </summary>
	/// <remarks>A JSON-serializable value. This can be an object, an array, a string, a number, a boolean, or a null value.
	/// JSON data value types can store up to two million characters.</remarks>
	public const string Json = "json";

	/// <summary>
	/// Holds a constant link type.
	/// </summary>
	/// <remarks>A text and URL pairing that can be used to store link content.</remarks>
	public const string Link = "link";

	/// <summary>
	/// Holds a constant money type.
	/// </summary>
	/// <remarks>A numeric amount, with a currency code that matches the store's currency.</remarks>
	public const string Money = "money";

	/// <summary>
	/// Holds a constant multi line text field type.
	/// </summary>
	/// <remarks>A multi-line text field. String value types can store up to five million characters.</remarks>
	public const string MultiLineTextField = "multi_line_text_field";

	/// <summary>
	/// Holds a constant decimal number type.
	/// </summary>
	/// <remarks>A number with decimal places in the range of +/-9999999999999.999999999.
	/// String value types can store up to five million characters.</remarks>
	public const string NumberDecimal = "number_decimal";

	/// <summary>
	/// Holds a constant integer number type.
	/// </summary>
	/// <remarks>A whole number in the range of +/-9,007,199,254,740,991.</remarks>
	public const string NumberInteger = "number_integer";

	/// <summary>
	/// Holds a constant rating type.
	/// </summary>
	/// <remarks>A rating measured on a specified scale. Validations are required for ratings.</remarks>
	public const string Rating = "rating";

	/// <summary>
	/// Holds a constant rich text field type.
	/// </summary>
	/// <remarks>A rich text field supporting headings, lists, links, bold, and italics.</remarks>
	public const string RichTextField = "rich_text_field";

	/// <summary>
	/// Holds a constant single line text field type.
	/// </summary>
	/// <remarks>A single-line text field. String value types can store up to five million characters.</remarks>
	public const string SingleLineTextField = "single_line_text_field";

	/// <summary>
	/// Holds a constant url type.
	/// </summary>
	/// <remarks>A URL with one of the allowed schemes: https, http, mailto, sms, tel.
	/// String value types can store up to five million characters.</remarks>
	public const string Url = "url";

	/// <summary>
	/// Holds a constant volume type.
	/// </summary>
	/// <remarks>A value and a unit of volume. Valid unit values: ml, cl, l, m3 (cubic meters), us_fl_oz, us_pt, us_qt, us_gal, imp_fl_oz, imp_pt, imp_qt, imp_gal.</remarks>
	public const string Volume = "volume";

	/// <summary>
	/// Holds a constant weight type.
	/// </summary>
	/// <remarks>A value and a unit of weight. Valid unit values: oz, lb, g, kg</remarks>
	public const string Weight = "weight";
}
