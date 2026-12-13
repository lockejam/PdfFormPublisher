using PdfFormPublisher.Attributes;
using PdfFormPublisher.Interfaces;
using iText.Forms;
using iText.Forms.Fields;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;

namespace PdfFormPublisher.Tests;

internal static class TestPdfTemplates
{
    public static string CreateSimpleTemplate()
    {
        return CreateTemplate("simple", ["Title", "RENAMED", "Date"], choiceFields: ["Choice"]);
    }

    public static string CreateCultureTemplate()
    {
        return CreateTemplate("culture", ["Amount", "DefaultFormatAmount", "Date"], choiceFields: []);
    }

    public static string CreateCustomFormattableTemplate()
    {
        return CreateTemplate("custom-formattable", ["CustomValue"], choiceFields: []);
    }

    public static string CreateNullableTemplate()
    {
        return CreateTemplate(
            "nullable",
            ["OptionalText", "OptionalAmount"],
            choiceFields: [],
            checkboxFields: [],
            initialFieldValues: new Dictionary<string, string>
            {
                ["OptionalText"] = "Existing text",
                ["OptionalAmount"] = "42.5"
            });
    }

    public static string CreateCheckboxTemplate()
    {
        return CreateTemplate(
            "checkbox",
            textFields: [],
            choiceFields: [],
            checkboxFields:
            [
                new CheckboxField("DefaultChecked"),
                new CheckboxField("CustomChecked", "On"),
                new CheckboxField("DefaultUnchecked")
            ]);
    }

    public static byte[] CreateInspectionTemplate()
    {
        using (var stream = new MemoryStream())
        {
            using (var document = new PdfDocument(new PdfWriter(stream)))
            {
                var page = document.AddNewPage();
                var acroForm = PdfAcroForm.GetAcroForm(document, true);

                var request = new NonTerminalFormFieldBuilder(document, "Request").CreateNonTerminalFormField();
                request.AddKid(CreateTextField(document, page, "Id", 0));
                acroForm.AddField(request, page);

                var department = new ChoiceFormFieldBuilder(document, "Department")
                    .SetWidgetRectangle(CreateFieldRectangle(1))
                    .SetOptions([["ENG", "Engineering"], ["OPS", "Operations"]])
                    .CreateList();
                acroForm.AddField(department, page);

                var radioBuilder = new RadioFormFieldBuilder(document, "Delivery");
                var delivery = radioBuilder.CreateRadioGroup();
                delivery.AddKid(radioBuilder.CreateRadioButton("Pickup", CreateFieldRectangle(2)));
                delivery.AddKid(radioBuilder.CreateRadioButton("Ship", CreateFieldRectangle(3)));
                acroForm.AddField(delivery, page);

                var submit = new PushButtonFormFieldBuilder(document, "Submit")
                    .SetWidgetRectangle(CreateFieldRectangle(4))
                    .SetCaption("Submit")
                    .CreatePushButton();
                acroForm.AddField(submit, page);

                var approval = new SignatureFormFieldBuilder(document, "Approval")
                    .SetWidgetRectangle(CreateFieldRectangle(5))
                    .CreateSignature();
                acroForm.AddField(approval, page);
            }

            return stream.ToArray();
        }
    }

    public static byte[] CreateFlatPdf()
    {
        using (var stream = new MemoryStream())
        {
            using (var document = new PdfDocument(new PdfWriter(stream)))
            {
                document.AddNewPage();
            }

            return stream.ToArray();
        }
    }

    public static string CreateTabularTemplate(string name, int rowCount, bool includeInitialFields)
    {
        var fields = new List<string>
        {
            "SheetTotal",
            "PageNumber",
            "NumberOfPages"
        };

        if (includeInitialFields)
        {
            fields.Add("Title");
        }

        for (var index = 0; index < rowCount; index++)
        {
            fields.Add($"LineNumber.{index}");
            fields.Add($"Description.{index}");
            fields.Add($"Cost.{index}");
        }

        return CreateTemplate(name, fields, choiceFields: []);
    }

    public static IReadOnlyDictionary<string, string> ReadFieldValues(byte[] pdfBytes)
    {
        using (var stream = new MemoryStream(pdfBytes))
        {
            using (var reader = new PdfReader(stream))
            {
                using (var document = new PdfDocument(reader))
                {
                    var acroForm = PdfAcroForm.GetAcroForm(document, false)
                        ?? throw new InvalidOperationException("The generated PDF does not contain an AcroForm.");

                    return acroForm.GetAllFormFields()
                                   .ToDictionary(field => field.Key, field => field.Value.GetValueAsString());
                }
            }
        }
    }

    private static string CreateTemplate(string name, IEnumerable<string> textFields, IEnumerable<string> choiceFields)
    {
        return CreateTemplate(name, textFields, choiceFields, checkboxFields: []);
    }

    private static string CreateTemplate(
        string name,
        IEnumerable<string> textFields,
        IEnumerable<string> choiceFields,
        IEnumerable<CheckboxField> checkboxFields,
        Dictionary<string, string>? initialFieldValues = null)
    {
        var filePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{name}-{Guid.NewGuid():N}.pdf");

        using (var writer = new PdfWriter(filePath))
        {
            using (var document = new PdfDocument(writer))
            {
                var page = document.AddNewPage();
                var acroForm = PdfAcroForm.GetAcroForm(document, true);
                var fieldIndex = 0;

                foreach (var fieldName in textFields)
                {
                    var field = CreateTextField(document, page, fieldName, fieldIndex);
                    if (initialFieldValues is not null && initialFieldValues.TryGetValue(fieldName, out var initialValue))
                    {
                        field.SetValue(initialValue);
                    }

                    acroForm.AddField(field, page);
                    fieldIndex++;
                }

                foreach (var fieldName in choiceFields)
                {
                    acroForm.AddField(CreateChoiceField(document, page, fieldName, fieldIndex), page);
                    fieldIndex++;
                }

                foreach (var field in checkboxFields)
                {
                    acroForm.AddField(CreateCheckboxField(document, page, field.Name, fieldIndex, field.CheckedValue), page);
                    fieldIndex++;
                }
            }
        }

        return filePath;
    }

    private static PdfTextFormField CreateTextField(PdfDocument document, PdfPage page, string fieldName, int index)
    {
        return new TextFormFieldBuilder(document, fieldName)
            .SetWidgetRectangle(CreateFieldRectangle(index))
            .SetPage(page)
            .CreateText();
    }

    private static PdfChoiceFormField CreateChoiceField(PdfDocument document, PdfPage page, string fieldName, int index)
    {
        return new ChoiceFormFieldBuilder(document, fieldName)
            .SetWidgetRectangle(CreateFieldRectangle(index))
            .SetPage(page)
            .SetOptions(["Red", "Blue", "Green"])
            .CreateComboBox();
    }

    private static PdfButtonFormField CreateCheckboxField(PdfDocument document, PdfPage page, string fieldName, int index, string? checkedValue)
    {
        var field = new CheckBoxFormFieldBuilder(document, fieldName)
            .SetWidgetRectangle(CreateFieldRectangle(index))
            .SetPage(page)
            .CreateCheckBox();

        if (!string.IsNullOrWhiteSpace(checkedValue))
        {
            field.GetFirstFormAnnotation().SetCheckBoxAppearanceOnStateName(checkedValue);
        }

        return field;
    }

    private static Rectangle CreateFieldRectangle(int index)
    {
        return new Rectangle(36, 760 - (index * 24), 200, 18);
    }

    private sealed record CheckboxField(string Name, string? CheckedValue = null);
}

internal sealed class SimplePdfFormModel : PdfForm
{
    public SimplePdfFormModel()
    {
    }

    public SimplePdfFormModel(string filePath)
        : base(filePath)
    {
    }

    public string Title { get; init; } = string.Empty;

    [FormField(FieldName = "RENAMED")]
    public string Alias { get; init; } = string.Empty;

    [FormField(DataFormat = "yyyy-MM-dd")]
    public DateTime Date { get; init; }

    public string[] Choice { get; init; } = [];
}

internal sealed class CheckboxPdfFormModel : PdfForm
{
    public CheckboxPdfFormModel(string filePath)
        : base(filePath)
    {
    }

    public bool DefaultChecked { get; init; }

    public bool CustomChecked { get; init; }

    public bool DefaultUnchecked { get; init; }
}

internal sealed class CulturePdfFormModel : PdfForm
{
    public CulturePdfFormModel(string filePath)
        : base(filePath)
    {
    }

    [FormField(DataFormat = "0.00", CultureName = "vi-VN")]
    public decimal Amount { get; init; }

    [FormField(CultureName = "vi-VN")]
    public decimal DefaultFormatAmount { get; init; }

    [FormField(DataFormat = "d", CultureName = "en-GB")]
    public DateTime Date { get; init; }
}

internal sealed class CustomFormattablePdfFormModel : PdfForm
{
    public CustomFormattablePdfFormModel(string filePath)
        : base(filePath)
    {
    }

    public ProviderReportingValue CustomValue { get; init; } = new();
}

internal sealed class ProviderReportingValue : IFormattable
{
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return formatProvider is null ? "null-provider" : "culture-provider";
    }
}

internal sealed class NullablePdfFormModel : PdfForm
{
    public NullablePdfFormModel(string filePath)
        : base(filePath)
    {
    }

    public string? OptionalText { get; init; }

    public decimal? OptionalAmount { get; init; }
}

internal sealed class TestInventoryPdfForm : TabularPdfForm
{
    public TestInventoryPdfForm(TabularPdfFormSettings settings)
        : base(settings)
    {
    }

    [DataLine(IsInitial = true)]
    public string Title { get; init; } = string.Empty;

    [DataLine(SumOf = nameof(TestInventoryLine.Cost))]
    [FormField(DataFormat = "0.00")]
    public decimal SheetTotal { get; init; }

    [DataLine(IsPageNumber = true)]
    public int PageNumber { get; init; }

    [DataLine(IsNumberOfPages = true)]
    public int NumberOfPages { get; init; }
}

internal sealed class TestInventoryLine : IDataLine
{
    [DataLine(IsLineNumber = true)]
    public int? LineNumber { get; init; }

    public string Description { get; init; } = string.Empty;

    [FormField(DataFormat = "0.00")]
    public decimal Cost { get; init; }

    [FormField(false)]
    public bool SkipLineNumber { get; set; }
}
