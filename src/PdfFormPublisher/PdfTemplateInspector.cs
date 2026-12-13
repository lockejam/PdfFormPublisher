using System.Collections.ObjectModel;
using iText.Forms.Fields;
using iText.Kernel.Pdf;

namespace PdfFormPublisher;

/// <summary>
/// Reads the fields of an existing PDF template without filling or saving it.
/// </summary>
public static class PdfTemplateInspector
{
    /// <summary>
    /// Inspects a PDF template on disk.
    /// </summary>
    /// <param name="filePath">The path to the PDF template.</param>
    /// <returns>A read-only snapshot keyed by fully qualified, case-sensitive field name.</returns>
    /// <exception cref="ArgumentException">Thrown when the path is blank.</exception>
    /// <exception cref="FileNotFoundException">Thrown when the template file does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the PDF does not contain an AcroForm.</exception>
    public static IReadOnlyDictionary<string, PdfTemplateField> Inspect(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return Inspect(PdfTemplateSource.FromFilePath(filePath, nameof(filePath)));
    }

    /// <summary>
    /// Inspects a PDF template from the stream's current position and leaves the stream open.
    /// </summary>
    /// <param name="templateStream">The readable stream containing the PDF template.</param>
    /// <returns>A read-only snapshot keyed by fully qualified, case-sensitive field name.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the stream is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the stream is not readable.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the PDF does not contain an AcroForm.</exception>
    public static IReadOnlyDictionary<string, PdfTemplateField> Inspect(Stream templateStream)
    {
        return Inspect(PdfTemplateSource.FromStream(templateStream, nameof(templateStream), "template stream"));
    }

    private static ReadOnlyDictionary<string, PdfTemplateField> Inspect(PdfTemplateSource templateSource)
    {
        using (var reader = templateSource.CreateReader())
        using (var document = new PdfDocument(reader))
        {
            var acroForm = templateSource.GetRequiredAcroForm(document);
            var fields = new Dictionary<string, PdfTemplateField>(StringComparer.Ordinal);

            foreach (var (name, field) in acroForm.GetAllFormFields())
            {
                // Parent fields group related names. Only the leaves are mapping targets.
                if (field.GetChildFormFields().Count > 0)
                {
                    continue;
                }

                var fieldType = GetFieldType(field);
                fields.Add(name, new PdfTemplateField(name, fieldType, GetExportValues(field, fieldType)));
            }

            return fields.AsReadOnly();
        }
    }

    private static PdfTemplateFieldType GetFieldType(PdfFormField field)
    {
        return field switch
        {
            PdfTextFormField => PdfTemplateFieldType.Text,
            PdfButtonFormField button when button.IsPushButton() => PdfTemplateFieldType.PushButton,
            PdfButtonFormField button when button.IsRadio() => PdfTemplateFieldType.RadioButton,
            PdfButtonFormField => PdfTemplateFieldType.Checkbox,
            PdfChoiceFormField choice when choice.IsCombo() => PdfTemplateFieldType.ComboBox,
            PdfChoiceFormField => PdfTemplateFieldType.ListBox,
            PdfSignatureFormField => PdfTemplateFieldType.Signature,
            _ => PdfTemplateFieldType.Unknown
        };
    }

    private static ReadOnlyCollection<string> GetExportValues(PdfFormField field, PdfTemplateFieldType fieldType)
    {
        var isButton = fieldType is PdfTemplateFieldType.Checkbox or PdfTemplateFieldType.RadioButton;
        if (!isButton && field is not PdfChoiceFormField)
        {
            return [];
        }

        var values = new List<string>();
        if (field.GetOptions() is PdfArray options)
        {
            foreach (var option in options)
            {
                // Paired options store the export value first and the display label second.
                var export = option switch
                {
                    PdfString value => value,
                    PdfArray pair when !pair.IsEmpty() => pair.GetAsString(0),
                    _ => null
                };

                if (export is not null)
                {
                    values.Add(export.ToUnicodeString());
                }
            }
        }

        if (isButton && values.Count == 0)
        {
            values.AddRange(field.GetAppearanceStates()
                                 .Where(state => state != "Off")
                                 .Distinct(StringComparer.Ordinal));
        }

        return values.AsReadOnly();
    }
}
