namespace PdfFormPublisher.Attributes;

/// <summary>
/// Customizes how a model property maps to a PDF form field.
/// </summary>
/// <remarks>
/// Properties are included by default. Use this attribute to ignore a property, point it
/// at a differently named PDF field, or format its value before publishing.
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public class FormFieldAttribute : Attribute
{
    /// <summary>
    /// Creates a field mapping attribute.
    /// </summary>
    /// <param name="include">
    /// <see langword="true"/> to include the property in PDF output; <see langword="false"/> to ignore it.
    /// </param>
    public FormFieldAttribute(bool include = true)
    {
        IncludeField = include;
    }

    /// <summary>
    /// The PDF field name to use when it differs from the property name.
    /// </summary>
    public string? FieldName { get; set; }

    /// <summary>
    /// The format string used for dates, numbers, and other formattable values.
    /// </summary>
    /// <remarks>
    /// For example, use <c>yyyy-MM-dd</c> to write a date in year-month-day format.
    /// </remarks>
    public string? DataFormat { get; set; }

    /// <summary>
    /// The culture name used to format this property's value. When omitted, the default
    /// format-provider behavior is preserved.
    /// </summary>
    /// <remarks>
    /// Built-in number and date types use the current culture when this property is omitted.
    /// Custom <see cref="IFormattable"/> types receive a <see langword="null"/> format provider.
    /// For example, use <c>vi-VN</c> to format numbers with Vietnamese conventions.
    /// </remarks>
    public string? CultureName { get; set; }

    /// <summary>
    /// Whether the property should be written to the PDF form.
    /// </summary>
    public bool IncludeField { get; protected set; }
}
