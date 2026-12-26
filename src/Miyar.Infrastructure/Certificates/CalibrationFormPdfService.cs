using Miyar.Application.Certificates;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;
using Miyar.Infrastructure.Formatting;

namespace Miyar.Infrastructure.Certificates;

/// <summary>
/// One renderer for every calibration form the lab uses. The template row decides which blocks
/// exist: the internal sheet is one page with a single signature and no tolerance line; the
/// unaccredited sheet adds a results page and a second signature; the accredited sheet adds the
/// record sheet, the drift block and the uncertainty budget. Three hand-written layouts would drift
/// apart the first time a header changed, so there is one.
/// </summary>
public sealed class CalibrationFormPdfService
{
    private const string Ink = "#1d2a30";
    private const string Muted = "#6b7b84";
    private const string Line = "#c9d4d8";
    private const string Deep = "#0d3b34";
    private const string Accent = "#0b6b5b";
    private const string Danger = "#9a2723";
    // The certificate's fields are labelled in English, so a value that is not there is filled in
    // English too: an Arabic placeholder inside an English row reads as a fault to an inspector.
    // A cell the register cannot fill is left blank, the way his paper leaves it. An app's note
    // printed on a certificate ("to be completed") is not part of his form and reads as our
    // comment on his document.
    private const string Empty = "";

    private static readonly object FontLock = new();
    private static bool _fontsLoaded;

    // The letterhead every form carries. It is the lab's identity, identical on all three sheets,
    // and it is not a job value: no name, date or number from a sample appears here.
    private static readonly string[] LetterheadAr =
    {
        "الهيئة العربية للتصنيع",
        "مصنع الطائرات",
        "قطاع الجودة",
        "الإدارة العامة للمعامل"
    };

    private static readonly string[] LetterheadEn = { "A.O. I", "A.C. F", "Quality Sector", "Gen Department Lab" };

    public byte[] Render(CalibrationFormData data)
    {
        EnsureFonts();
        return BuildDocument(data).GeneratePdf();
    }

    // The same document, one PNG per page. The public verification page shows these so that what a
    // reader sees there is the sheet that was printed, not a second rendering of the same data that
    // can drift from it.
    public IReadOnlyList<byte[]> RenderPageImages(CalibrationFormData data, int rasterDpi = 130)
    {
        EnsureFonts();
        return BuildDocument(data)
            .GenerateImages(new QuestPDF.Infrastructure.ImageGenerationSettings
            {
                ImageFormat = QuestPDF.Infrastructure.ImageFormat.Png,
                RasterDpi = rasterDpi
            })
            .ToList();
    }

    private static Document BuildDocument(CalibrationFormData data) =>
        Document.Create(document =>
        {
            document.Page(page => CertificatePage(page, data));

            if (data.TemplateCode == "F/AD.P/11/03")
            {
                document.Page(page => AccreditedResultsPage(page, data));
            }
            else if (data.TemplateCode == "F/AD.P/11/01")
            {
                document.Page(page => ResultsPage(page, data));
            }
        });

    private static void EnsureFonts()
    {
        lock (FontLock)
        {
            if (_fontsLoaded)
            {
                return;
            }

            var directory = Path.Combine(AppContext.BaseDirectory, "Certificates", "Fonts");
            foreach (var file in new[] { "Amiri-Regular.ttf", "Amiri-Bold.ttf" })
            {
                var path = Path.Combine(directory, file);
                if (File.Exists(path))
                {
                    using var stream = File.OpenRead(path);
                    FontManager.RegisterFont(stream);
                }
            }

            _fontsLoaded = true;
        }
    }

    private static decimal? Div(decimal? value, decimal divisor) =>
        value is null || divisor == 0 ? null : Math.Round(value.Value / divisor, 6);

    private static string N(decimal? value) => value is null ? "—" : value.Value.ToString("0.####");

    /// <summary>
    /// A reading printed at the precision of the figure it is compared with. A row that reads
    /// "4 / 4 / 0.006" is a contradiction on the paper: the columns the error is computed from must
    /// carry the same decimals, or the reader cannot tell what the instrument actually showed.
    /// </summary>
    private static string NWith(decimal? value, decimal? reference)
    {
        if (value is null)
        {
            return "—";
        }

        var decimals = reference is null ? 0 : Math.Min(6, (decimal.GetBits(reference.Value)[3] >> 16) & 0xFF);
        return decimals <= 0 ? value.Value.ToString("0.####") : value.Value.ToString("0." + new string('0', decimals));
    }

    // The certificate is an English sheet: its dates are English dates, spelled so no reader has
    // to guess which number is the day. The Arabic sentence that quotes a date asks for DArabic.
    // A date nobody entered leaves its cell blank: a form printed to be filled by hand must not
    // carry a date the app made up when it was printed.
    private static string D(DateTime? value) =>
        value is null || value.Value == default ? Empty : PrintedDate.DayEnglish(value.Value);
    private static string DArabic(DateTime? value) =>
        value is null || value.Value == default ? Empty : PrintedDate.Day(value.Value);

    private static string OrEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? Empty : value!;

    /// <summary>His limits print tight: "23±5 °C", not "23 ± 5 °C". The cell is his, the spacing is his.</summary>
    private static string Tight(string value) => value.Replace(" ± ", "±").Replace(" ±", "±").Replace("± ", "±");

    /// <summary>
    /// The device's kind in the sheet's own language. The register names a type in Arabic; the
    /// certificate's cells are English, so the type's English name prints where the lab has given
    /// one. Where it has not, the cell says the field is to be completed - an Arabic word set in
    /// this font at this size comes out damaged, and a word the reader cannot shape is worse than
    /// an honest gap.
    /// </summary>
    private static string DeviceDescription(CalibrationFormData data) =>
        HasLatin(data.Device.DescriptionEnglish) ? data.Device.DescriptionEnglish!.Trim() : Empty;

    /// <summary>True when the text carries a Latin word, which is what an English field can print.</summary>
    private static bool HasLatin(string? value) =>
        value is not null && value.Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    /// <summary>
    /// A stored standard name carries the instrument and its range in one line, often in Arabic.
    /// Inside a Latin row that line puts the Arabic in an English field and reverses its own range
    /// ("0-100 bar" prints "100-0 bar"), so the range is taken out here and printed on its own,
    /// where digits and a Latin unit read in one direction whatever surrounds them.
    /// </summary>
    private static (string Description, string Range) SplitStandardRange(string? stored)
    {
        var text = (stored ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return (string.Empty, string.Empty);
        }

        var match = System.Text.RegularExpressions.Regex.Match(
            text,
            @"\d+(?:[.,]\d+)?\s*(?:-|–|:|to)\s*\d+(?:[.,]\d+)?\s*[A-Za-z%°/]*[A-Za-z%°]?",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return (text, string.Empty);
        }

        var range = System.Text.RegularExpressions.Regex.Replace(match.Value.Trim(), @"\s*(?:–|:|to)\s*", "-", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        range = System.Text.RegularExpressions.Regex.Replace(range, @"\s*-\s*", "-");
        var rest = text.Remove(match.Index, match.Length).Trim();
        return (rest, range);
    }

    /// <summary>
    /// A number and its unit inside an Arabic line scatter without this: the ± lands after the
    /// figure and "23 ± 5 °C" prints as "5 ± 23 °C". An LTR isolate keeps the run in reading order.
    /// </summary>
    private static string Isolate(string value) => "\u2066" + value + "\u2069";

    /// <summary>
    /// A name that carries its own Latin form is printed in it. Amiri draws the Arabic run of the
    /// standard's calibrator with a stroke across it at this size, and an accredited certificate
    /// cannot carry a damaged name; the Arabic stays in the record, and the chain line stays
    /// readable for the reader who only has the paper.
    /// </summary>
    private static string LatinOrArabic(string value)
    {
        var parts = value.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part.Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z'))
            {
                return part;
            }
        }

        return value;
    }

    // ---------- page 1: the certificate ----------

    private static void CertificatePage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8.5f).FontColor(Ink));

        // His internal sheet carries no organisation header at all - no four English lines, no four
        // Arabic lines, no mark - so the internal form prints none. His unaccredited page 1 carries no
        // footer and no page line either; its footer is on page 2.
        var internalForm = data.TemplateCode == "N/523/4-A";
        var pageOneFooter = data.TemplateCode != "F/AD.P/11/01";

        if (!internalForm)
        {
            page.Header().Element(header => Letterhead(header, data));
        }

        page.Content().PaddingTop(4).Element(content => CertificateBody(content, data));

        if (pageOneFooter)
        {
            page.Footer().Element(footer => Footer(footer, data, showPageNumber: !internalForm));
        }
    }

    private static byte[]? _logo;
    private static bool _logoLoaded;

    /// <summary>
    /// The organisation's mark, read once from the Certificates folder beside the fonts. It is the
    /// same identity the screen carries, so a printed sheet and the app that filled it look like one
    /// system rather than two.
    /// </summary>
    private static byte[]? LogoBytes()
    {
        if (_logoLoaded)
        {
            return _logo;
        }

        _logoLoaded = true;
        var path = Path.Combine(AppContext.BaseDirectory, "Certificates", "aoi-logo.png");
        if (File.Exists(path))
        {
            _logo = File.ReadAllBytes(path);
        }

        return _logo;
    }

    private static void Letterhead(IContainer container, CalibrationFormData data, bool captioned = false)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    for (var i = 0; i < LetterheadEn.Length; i++)
                    {
                        left.Item().Text(LetterheadEn[i]).FontSize(8).Bold();
                    }
                });

                row.RelativeItem().AlignCenter().Column(center =>
                {
                    // His pages caption the accreditation line with the word "Calibration" wherever
                    // the number prints, on page 1 and page 2 alike.
                    if (captioned || !string.IsNullOrWhiteSpace(data.AccreditationNumber))
                    {
                        center.Item().AlignCenter().Text("Calibration").FontSize(8).Bold();
                    }

                    if (!string.IsNullOrWhiteSpace(data.AccreditationNumber))
                    {
                        center.Item().AlignCenter().Text($"CAB # {data.AccreditationNumber}").FontSize(8).Bold();
                    }
                });

                row.RelativeItem().AlignRight().Column(right =>
                {
                    for (var i = 0; i < LetterheadAr.Length; i++)
                    {
                        right.Item().AlignRight().Text(LetterheadAr[i]).FontSize(8).Bold();
                    }
                });

                // The organisation's own mark, at the corner his paper carries it. Missing file is
                // not an error: the letterhead is text, and the mark is an addition to it.
                if (LogoBytes() is { } logo)
                {
                    row.AutoItem().PaddingLeft(6).Height(30).Image(logo).FitArea();
                }
            });

            column.Item().PaddingTop(3).Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Certificate No : ").FontSize(9);
                    text.Span(OrEmpty(data.CertificateNumber)).FontSize(10).Bold();
                });

                // His internal sheet carries no issue date; the other two forms do.
                row.RelativeItem().AlignLeft().Text(text =>
                {
                    if (data.TemplateCode == "N/523/4-A")
                    {
                        return;
                    }

                    text.Span("Issue Date : ").FontSize(9);
                    text.Span(D(data.IssueDateUtc)).FontSize(9);
                });
            });

            column.Item().PaddingTop(3).LineHorizontal(1).LineColor(Deep);
        });
    }

    private static void CertificateBody(IContainer container, CalibrationFormData data)
    {
        var internalForm = data.TemplateCode == "N/523/4-A";

        container.Column(column =>
        {
            column.Spacing(3);

            if (internalForm)
            {
                column.Item().AlignCenter().Text("Calibration Results of Pressure Gauge").FontSize(12).Bold();
                // The paragraph is declared right-to-left and each figure keeps its own direction
                // inside it. Left to the renderer, the figures come out reversed or split ("5 0").
                column.Item().AlignCenter().Text(text =>
                {
                    // His internal sheet prints the band inside the brackets, humidity first, then the
                    // Arabic caption. Each value is isolated on its own, and the separator no longer
                    // shares a span with a value: "50" printed "5 0" when it did.
                    text.Span("( ").FontSize(8);
                    text.Span(Isolate(Tight(OrEmpty(data.HumidityLimits)))).FontSize(8);
                    text.Span("  ").FontSize(8);
                    text.Span(Isolate(Tight(OrEmpty(data.TemperatureLimits)))).FontSize(8);
                    text.Span(" ) ").FontSize(8);
                    text.Span("الظروف البيئية للمعايرة").FontSize(8).DirectionFromRightToLeft();
                });
            }

            if (!internalForm)
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Element(c => PartyBlock(c, "LABORATROY DATA", data.Lab));
                    row.ConstantItem(8);
                    row.RelativeItem().Element(c => PartyBlock(c, "CUSTOMER DATA", data.Customer));
                });

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, data.TemplateCode == "F/AD.P/11/01" ? "CALIBRATION INFORMATION" : "Calibration information"));
                column.Item().Element(c => Pairs(c,
                    ("Calibration Procedure :", OrEmpty(data.Procedure)),
                    ("Receiving date :", D(data.ReceivingDateUtc))));
                // His sheet puts the permitted conditions in this one field, both limits, and the
                // measured values nowhere on this page - they live on the internal form and in the
                // record. Printing what was measured where the sheet states what was allowed is a
                // different statement, so this page prints the limits and only the limits.
                column.Item().Element(c => Pairs(c,
                    // The accredited form states the permitted limits here, the internal form states
                    // what was measured, and his unaccredited form states neither: it has no
                    // environmental line at all.
                    // The band is the template's permitted range, not a measurement taken during the
                    // job, so the label says so: the reader was taking a constant for a reading.
                    ("Environmental Conditions :", internalForm
                        ? $"Temperature: {(data.TemperatureC is null ? Empty : $"{N(data.TemperatureC)} °C")} · "
                          + $"R. Humidity: {(data.HumidityPercent is null ? Empty : $"{N(data.HumidityPercent)} % RH")}"
                        : $"Temperature:{Tight(OrEmpty(data.TemperatureLimits))} / R. Humidity :{Tight(OrEmpty(data.HumidityLimits))}"),
                    ("Calibration date :", D(data.CalibrationDateUtc))));
                column.Item().Element(c => Pairs(c,
                    internalForm ? ("R. Humidity :", OrEmpty(data.HumidityLimits)) : ("", ""),
                    ("Calibration due date :", data.TemplateCode == "F/AD.P/11/01"
                        ? $"{D(data.DueDateUtc)}   As requested by the customer"
                        : D(data.DueDateUtc))));
                column.Item().Element(c => Pairs(c,
                    ("Place of Calibration :", OrEmpty(data.Place)),
                    ("", "")));
            }

            if (internalForm)
            {
                column.Item().Element(c => Pairs(c, ("Parameter :", "Pressure"), ("", "")));
            }
            else
            {
                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "UNIT UNDER TEST ( UUT ) DATA"));
            }

            var accuracyCell = data.AccuracyClassPercent is null
                ? Empty
                : $"± {N(data.AccuracyClassPercent)} % FS";

            // The UUT block in the order each of his three sheets carries it. The fields are the same
            // three ways; only the reading order and the labels change, and his paper decides both.
            if (internalForm)
            {
                // His internal cells: Description, Model Number, ID, Serial, Temperature, Range,
                // Humidity, resolution, Calibration date, Accuracy, Calibration due date.
                column.Item().Element(c => Pairs(c,
                    ("Description :", DeviceDescription(data)),
                    ("Model Number :", OrEmpty(data.Device.ModelType))));
                column.Item().Element(c => Pairs(c,
                    ("ID.Number / Cod :", OrEmpty(data.Device.Code)),
                    ("Serial Number :", OrEmpty(data.Device.SerialNumber))));
                column.Item().Element(c => Pairs(c,
                    ("Temperature :", data.TemperatureC is null ? Empty : $"{N(data.TemperatureC)} °C"),
                    ("Range :", OrEmpty(data.Device.Range))));
                column.Item().Element(c => Pairs(c,
                    ("Humidity :", data.HumidityPercent is null ? Empty : $"{N(data.HumidityPercent)} % RH"),
                    ("resolution :", OrEmpty(data.Device.Resolution))));
                column.Item().Element(c => Pairs(c,
                    ("Calibration date :", D(data.CalibrationDateUtc)),
                    ("Accuracy :", accuracyCell)));
                column.Item().Element(c => Pairs(c,
                    ("", ""),
                    ("Calibration due date :", D(data.DueDateUtc))));
            }
            else if (data.TemplateCode == "F/AD.P/11/01")
            {
                // His unaccredited cells: ID, Description, Manufacture, Type, Serial, Range, Accuracy.
                column.Item().Element(c => Pairs(c,
                    ("ID.Number / Cod :", OrEmpty(data.Device.Code)),
                    ("Description :", DeviceDescription(data))));
                column.Item().Element(c => Pairs(c,
                    ("Manufacture :", OrEmpty(data.Device.Manufacture)),
                    ("Type :", OrEmpty(data.Device.ModelType))));
                column.Item().Element(c => Pairs(c,
                    ("Serial Number :", OrEmpty(data.Device.SerialNumber)),
                    ("Range :", OrEmpty(data.Device.Range))));
                column.Item().Element(c => Pairs(c,
                    ("Accuracy :", accuracyCell),
                    ("", "")));
            }
            else
            {
                // His accredited cells: Description | ID, Serial | Manufacture,
                // Model Number / Type | Range, Accuracy.
                column.Item().Element(c => Pairs(c,
                    ("Description :", DeviceDescription(data)),
                    ("ID.Number / Cod :", OrEmpty(data.Device.Code))));
                column.Item().Element(c => Pairs(c,
                    ("Serial Number :", OrEmpty(data.Device.SerialNumber)),
                    ("Manufacture :", OrEmpty(data.Device.Manufacture))));
                column.Item().Element(c => Pairs(c,
                    ("Model Number / Type :", OrEmpty(data.Device.ModelType)),
                    ("Range :", OrEmpty(data.Device.Range))));
                column.Item().Element(c => Pairs(c,
                    ("Accuracy :", accuracyCell),
                    ("", "")));
            }

            column.Item().PaddingTop(2).Element(c => SectionTitle(c, internalForm ? "Stander Used Calibration" : "USED STANDARDS DATA"));
            // The standard's name is stored as one line, instrument and range together, and it is
            // often Arabic. On an English sheet that line reverses its own range ("0-100" prints
            // "100-0") and puts an Arabic run inside a Latin row, so the range is lifted out and the
            // description prints English or not at all. The Arabic stays in the record and on the
            // Arabic sheet.
            var (standardText, standardRange) = SplitStandardRange(data.Standard.Description);
            // Every one of his three forms labels its cells in English, so an Arabic standard name
            // stays off the paper whatever the form: the range below still prints, and the name
            // remains in the record.
            var standardDescription = HasLatin(standardText) ? OrEmpty(standardText) : Empty;
            column.Item().Element(c => Pairs(c,
                (internalForm ? "Noun :" : "Description :", standardDescription),
                (internalForm ? "Model Number :" : "Type :", OrEmpty(data.Standard.Type))));
            column.Item().Element(c => Pairs(c,
                ("Serial Number :", OrEmpty(data.Standard.SerialNumber)),
                (internalForm
                        ? "Due Date :"
                        : data.TemplateCode == "F/AD.P/11/01" ? "Accuracy :" : "Uncertainty :",
                    internalForm
                        ? D(data.Standard.DueDateUtc)
                        : data.TemplateCode == "F/AD.P/11/01"
                            ? (data.Standard.Accuracy is null
                                ? Empty
                                : $"± {N(data.Standard.Accuracy)} {data.Standard.AccuracyUnit}".Trim())
                            : data.Standard.Uncertainty is null ? Empty : $"± {N(data.Standard.Uncertainty)} {data.Standard.UncertaintyUnit}".Trim())));

            if (!internalForm)
            {
                column.Item().Element(c => Pairs(c,
                    ("Due Date :", D(data.Standard.DueDateUtc)),
                    // A range with no instrument named beside it is a number looking for a standard:
                    // it prints only when the description does.
                    // A registered standard carries its range as a field; the typed name is only where
                    // the old department text kept it.
                    ("", "")));

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "TRACEABILITY STATEMENT"));

                // His sentence, word for word, with no name inside it - so nothing in it can be
                // broken by a font. The chain that names the standard's calibrator goes on its own
                // line underneath, where a run that renders badly damages only itself.
                column.Item().Text("Standards used to perform this Calibration are traceable to national or international standards and SI units.")
                    .FontSize(7.5f).FontColor(Muted);

                if (!string.IsNullOrWhiteSpace(data.StandardCalibratedBy) || data.StandardCertificateIssuedAtUtc is not null)
                {
                    var calibratedBy = LatinOrArabic(OrEmpty(data.StandardCalibratedBy));
                    var certificate = OrEmpty(data.StandardCertificateNumber);
                    var issued = DArabic(data.StandardCertificateIssuedAtUtc);
                    var issuedEnglish = D(data.StandardCertificateIssuedAtUtc);
                    column.Item().PaddingTop(1).Text(text =>
                    {
                        // One direction for the whole sentence. An Arabic name inside an English
                        // sentence reorders, and at this size Amiri draws it with a stroke through
                        // it - so an Arabic calibrator gets an Arabic sentence and a Latin one an
                        // English sentence, chosen by the data rather than patched in the font.
                        if (LatinOrArabic(calibratedBy) == calibratedBy && calibratedBy.Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z'))
                        {
                            text.Span("Chain: ").FontSize(8.5f).FontColor(Muted);
                            text.Span(calibratedBy).FontSize(8.5f);
                            text.Span($", certificate {certificate}, issued {issuedEnglish}. Its own certificate carries the chain upward to the national standard.")
                                .FontSize(8.5f).FontColor(Muted);
                        }
                        else
                        {
                            text.Span("سلسلة التتبع: ").FontSize(8.5f).FontColor(Muted).DirectionFromRightToLeft();
                            text.Span(Isolate(calibratedBy)).FontSize(8.5f);
                            text.Span($"، شهادة {certificate}، صادرة في {issued}. وشهادتها تحمل السلسلة صعودًا إلى المعيار الوطني.")
                                .FontSize(8.5f).FontColor(Muted).DirectionFromRightToLeft();
                        }
                    });
                }

                column.Item().PaddingTop(2).Element(c => SectionTitle(c, "CALIBRATION Method"));
                // His three lines, broken where he breaks them.
                column.Item().Text($"The calibration takes place according to {OrEmpty(data.Procedure)}. By the direct comparison").FontSize(7.5f);
                column.Item().Text("of the measured values object with those of reference or working standard").FontSize(7.5f);
                column.Item().Text(data.TemplateCode == "F/AD.P/11/01"
                    ? "Calibration method based on DKD-R6.1 (2014)"
                    : "Calibration method based on DKD-R6.1 (2012)").FontSize(7.5f);
                // No second method line: his sheet carries the procedure once, in the cell above,
                // and a hard-coded year here contradicted the year that cell holds. The year is his
                // decision, so the sheet says what the register says and nothing more.
            }

            // His accredited and unaccredited faces carry no readings table and no tolerance line:
            // they end at the method and the signatures. The internal form is one page in his
            // workbook, so the measurements stay on it.
            if (data.TemplateCode == "N/523/4-A")
            {
                column.Item().PaddingTop(2).Element(c => PointsTable(c, data));
            }

            // No warning box here. None of his three forms carries one, and a red band on a
            // certificate is our note, not his form: an incomplete traceability or a missing
            // acceptance limit is reported in the app, not printed over his layout.

            column.Item().PaddingTop(6).ShowEntire().Element(c => Signatures(c, data));
        });
    }

    private static void PartyBlock(IContainer container, string title, FormParty party)
    {
        container.Border(1).BorderColor(Line).Padding(5).Column(column =>
        {
            column.Item().Text(title).FontSize(7.5f).Bold().FontColor(Accent);
            column.Item().Text(text => { text.Span("Name : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Name)).FontSize(8); });
            column.Item().Text(text => { text.Span("Address : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Address)).FontSize(8); });
            column.Item().Text(text => { text.Span("Tel : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Telephones)).FontSize(8); });
            column.Item().Text(text => { text.Span("Fax : ").FontSize(7.5f).FontColor(Muted); text.Span(OrEmpty(party.Faxes)).FontSize(8); });
        });
    }

    private static void SectionTitle(IContainer container, string title)
    {
        container.Background("#eef4f1").PaddingVertical(2).PaddingHorizontal(4)
            .Text(title).FontSize(8).Bold().FontColor(Accent);
    }

    private static void Pairs(IContainer container, (string Label, string Value) left, (string Label, string Value) right)
    {
        container.Row(row =>
        {
            row.RelativeItem().Text(text =>
            {
                text.Span(left.Label + " ").FontSize(7.5f).FontColor(Muted);
                text.Span(left.Value).FontSize(8);
            });

            row.RelativeItem().Text(text =>
            {
                text.Span(right.Label + " ").FontSize(7.5f).FontColor(Muted);
                text.Span(right.Value).FontSize(8);
            });
        });
    }

    private static void PointsTable(IContainer container, CalibrationFormData data)
    {
        var internalForm = data.TemplateCode == "N/523/4-A";
        var accredited = data.TemplateCode == "F/AD.P/11/03";

        // Ten points is the lab's real sheet, not an exception. The rows tighten so the table keeps
        // its place instead of pushing the signature block onto a page of its own.
        var dense = data.Points.Count > 6;
        var rowPad = dense ? 1.0f : 2f;
        var rowFont = dense ? 6.8f : 7.5f;

        container.Column(outer =>
        {
        outer.Item().Table(table =>
        {
            var columnCount = internalForm ? 4 : accredited ? 6 : 4;
            table.ColumnsDefinition(definition =>
            {
                for (var i = 0; i < columnCount; i++)
                {
                    definition.RelativeColumn();
                }
            });

            string[] headers = internalForm
                ? new[] { "M", "Nominal Reading ( UUT )", "Stander Reading", "Error" }
                : accredited
                    ? new[] { "M", "Nominal", "M1", "M2", "Mean", "Error" }
                    : new[] { "M", "Nominal Reading ( UUT )", "Stander Reading", "Error" };

            foreach (var header in headers)
            {
                table.Cell().Background("#eef4f1").PaddingVertical(rowPad).PaddingHorizontal(3)
                    .Text(header).FontSize(dense ? 6.4f : 7).Bold().FontColor(Accent);
            }

            // His internal sheet is ruled for ten measurements and stays ruled when the lab prints
            // it to fill by hand, so the rows are drawn to ten and filled where the record has one.
            var rows = data.Points.ToList();
            if (internalForm && rows.Count < 10)
            {
                rows = Enumerable.Range(1, 10)
                    .Select(i => i <= data.Points.Count ? data.Points[i - 1] : null)
                    .ToList();
            }

            for (var r = 0; r < rows.Count; r++)
            {
                var point = rows[r];

                if (point is null)
                {
                    for (var i = 0; i < columnCount; i++)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3)
                            .Text(i == 0 ? (r + 1).ToString() : string.Empty).FontSize(rowFont);
                    }

                    continue;
                }

                table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(point.Position.ToString()).FontSize(rowFont);

                // His unaccredited column is the UUT's own reading, which is what his deviation is
                // measured from; the accredited sheet's first column is the nominal point.
                table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3)
                    .Text(N(accredited ? point.Nominal : point.Mean)).FontSize(rowFont);

                if (accredited)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run1)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Run2)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Mean)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Error)).FontSize(rowFont);
                }
                else
                {
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(NWith(point.StandardReading, point.Error)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(point.Error)).FontSize(rowFont);
                }
            }
        });

        if (internalForm)
        {
            outer.Item().PaddingTop(2).Text($"Unit ( {OrEmpty(data.Unit)} )").FontSize(7).FontColor(Muted);
        }
        });
    }

    /// <summary>
    /// His sign-off block, cell for cell: the caption, then Name, Sign and Position under it, with the
    /// position title he prints and the Name line left blank for handwriting. No account name, no stored
    /// inspector name and no staff name prints here on any of the three forms - his own sheet prints a
    /// person's name on a blank form, and a certificate signed by a fixed name is signed by nobody who
    /// did the work. Who created the record stays in the database as the audit trail.
    /// </summary>
    private static void Signatures(IContainer container, CalibrationFormData data)
    {
        // His unaccredited sheet stars the approval caption: "*Approved by".
        var starred = data.TemplateCode == "F/AD.P/11/01";

        container.Row(row =>
        {
            foreach (var signature in data.Signatures.OrderBy(s => s.Slot))
            {
                var role = starred && signature.Role.Contains("Approved", StringComparison.OrdinalIgnoreCase)
                    ? "*" + signature.Role
                    : signature.Role;

                // His internal cell reads "Calibrated by :" with the colon.
                if (data.TemplateCode == "N/523/4-A")
                {
                    role += " :";
                }

                row.RelativeItem().PaddingRight(8).Column(column =>
                {
                    column.Item().Text(role).FontSize(7.5f).FontColor(Muted);

                    // His internal sheet prints the caption and nothing under it: no Name, no Sign,
                    // no Position. The block is a line to sign on, not a form to fill in.
                    if (data.TemplateCode == "N/523/4-A")
                    {
                        column.Item().PaddingTop(2).LineHorizontal(0.8f).LineColor(Line);
                        return;
                    }

                    column.Item().PaddingTop(1).Text(text =>
                    {
                        text.Span("Name : ").FontSize(7).FontColor(Muted);
                        text.Span(Empty).FontSize(8);
                    });
                    column.Item().PaddingTop(2).Text(text => text.Span("Sign : ").FontSize(7).FontColor(Muted));
                    column.Item().PaddingTop(1).LineHorizontal(0.8f).LineColor(Line);
                    column.Item().PaddingTop(2).Text(text =>
                    {
                        text.Span("Position : ").FontSize(7).FontColor(Muted);
                        text.Span(OrEmpty(signature.Position)).FontSize(7.5f);
                    });
                });
            }
        });
    }

    private static void Footer(IContainer container, CalibrationFormData data, bool includeText = true, bool showPageNumber = true)
    {
        container.Column(column =>
        {
            if (includeText && !string.IsNullOrWhiteSpace(data.FooterText))
            {
                column.Item().PaddingBottom(3).Text(data.FooterText).FontSize(6.5f).FontColor(Muted);
            }

            column.Item().BorderTop(1).BorderColor(Line).PaddingTop(3).Row(row =>
            {
                row.RelativeItem().Text(data.TemplateCode).FontSize(7).FontColor(Muted);
                if (showPageNumber)
                {
                    row.RelativeItem().AlignCenter().Text(text =>
                    {
                        text.Span("Page No : ").FontSize(7).FontColor(Muted);
                        text.CurrentPageNumber().FontSize(7).FontColor(Muted);
                        text.Span(" /").FontSize(7).FontColor(Muted);
                        text.TotalPages().FontSize(7).FontColor(Muted);
                    });
                }
                else
                {
                    row.RelativeItem();
                }
                // One language, the sheet's own. The Arabic stamp that sat in this corner printed
                // its numbers the wrong way round on an English page ("2 / 1 صفحة"); the Arabic
                // sheet carries its own footer.
            });
        });
    }
    // ---------- page 2: the accredited results page ----------

    /// <summary>
    /// His "Calibration results" sheet, which is the second printed page of the accredited
    /// certificate: the four identifiers, one table of ten points carrying both reference readings,
    /// the mean, the deviation and the expanded uncertainty, the confirmation line, the tolerance,
    /// one signature, and the two paragraphs. His Record Sheet, drift and budget sheets carry no
    /// page stamp and no form code - they are working sheets the printed page draws its numbers
    /// from, so they stay in the system and stay off the paper.
    /// </summary>
    private static void AccreditedResultsPage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8).FontColor(Ink));

        page.Header().Element(header => Letterhead(header, data, captioned: true));
        page.Content().PaddingTop(6).Column(column =>
        {
            var dense = data.Points.Count > 6;
            var rowPad = dense ? 1.4f : 3f;
            var rowFont = dense ? 6.8f : 8f;
            var headFont = dense ? 6.4f : 7f;

            column.Spacing(dense ? 3 : 6);

            // The four identifiers, in his order.
            column.Item().Row(row =>
            {
                foreach (var (label, value) in new[]
                {
                    ("ID.Number / Cod", OrEmpty(data.Device.Code)),
                    ("Certificate No", OrEmpty(data.CertificateNumber)),
                    ("Calibration date", D(data.CalibrationDateUtc)),
                    ("Calibration due date", D(data.DueDateUtc))
                })
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span(label + " : ").FontSize(headFont).FontColor(Muted);
                        text.Span(value).FontSize(rowFont + 0.4f);
                    });
                }
            });

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(dense ? 20 : 26);
                    for (var i = 0; i < 6; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                // His header, in his two rows: the group on top, the cell's own word underneath.
                // The group cells span the columns they cover, so nothing has to wrap to fit.
                table.Cell().RowSpan(2).Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2)
                    .AlignMiddle().Text("M").FontSize(headFont).Bold().FontColor(Accent);
                // Only M spans both rows. UUT sits on the group row and its cell's own word sits
                // under it, exactly as his B10/C10-C12 cells are laid out.
                table.Cell().Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2)
                    .Text("UUT").FontSize(headFont).Bold().FontColor(Accent);
                table.Cell().ColumnSpan(2).Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2)
                    .Text("Reference Readings").FontSize(headFont - 0.6f).Bold().FontColor(Accent);
                table.Cell().Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2)
                    .Text("Mean Value").FontSize(headFont - 0.6f).Bold().FontColor(Accent);
                table.Cell().Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2)
                    .Text("Measurement").FontSize(headFont - 0.6f).Bold().FontColor(Accent);
                table.Cell().Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2)
                    .Text("Expanded").FontSize(headFont - 0.6f).Bold().FontColor(Accent);

                // His second row, and the third line his cells carry under the last three.
                foreach (var (header, formula) in new[]
                {
                    ("Nominal Reading", ""), ("M1", ""), ("M2", ""),
                    ("Miw", "∑M/2"), ("Deviation", "ΔP Miw − pe"), ("Uncertainint", "U")
                })
                {
                    table.Cell().Background("#eef4f1").PaddingVertical(1).PaddingHorizontal(2).Column(cell =>
                    {
                        cell.Item().Text(header).FontSize(headFont - 1.1f).Bold().FontColor(Accent);

                        if (formula.Length > 0)
                        {
                            cell.Item().Text(formula).FontSize(headFont - 1.9f).FontColor(Muted);
                        }
                    });
                }

                // The unit row his sheet carries under the headings: one unit per column.
                table.Cell().Text(string.Empty);
                for (var i = 0; i < 6; i++)
                {
                    table.Cell().PaddingHorizontal(3).PaddingBottom(2).Text(OrEmpty(data.Unit)).FontSize(headFont - 0.4f).FontColor(Muted);
                }

                foreach (var point in data.Points)
                {
                    // His results sheet reads, left to right: what the UUT showed at that point, then
                    // the reference standard's own readings M1 and M2, their mean, and the deviation
                    // of that mean from the UUT. The technician's "device reading" is the UUT column
                    // and the "reference standard reading" is M1 - printing them the other way round
                    // put the device's number under the standard's heading.
                    var uut = point.Run1;
                    // A job recorded before the standard's reading had a field of its own carries it in
                    // the nominal slot, so that is where M1 looks second. Printing nothing there would
                    // hide the reference reading on a certificate that has one.
                    var referenceM1 = point.StandardReading ?? point.Nominal;
                    // One reference reading is what the form asks for; the second is a second reading
                    // of the same standard, and when the lab has not taken one the column says so
                    // rather than borrowing the UUT's second run.
                    var referenceM2 = point.StandardReading2;
                    // Miw is the mean of the reference readings: both when the lab took two, the one
                    // it took when it took one.
                    var referenceMean = referenceM1 is null || referenceM2 is null
                        ? referenceM1
                        : Math.Round((referenceM1.Value + referenceM2.Value) / 2m, 6);
                    var deviation = referenceMean is null || uut is null ? (decimal?)null : referenceMean - uut;

                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(point.Position.ToString()).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(uut)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(referenceM1)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(referenceM2)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(referenceMean)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3).Text(N(deviation)).FontSize(rowFont);
                    table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(rowPad).PaddingHorizontal(3)
                        .Text(data.BudgetIncomplete ? "—" : N(point.UncertaintyExpanded)).FontSize(rowFont);
                }
            });

            // A budget the lab has not finished is a working note for whoever fills the form, not a
            // paragraph on a client's certificate: the U column shows the hole, and the screens say
            // which components are missing.

            // A certificate cannot say the gauge is confirmed and, three lines later, that the
            // tolerance it was confirmed against is not set. With no criterion the sentence goes.
            if (data.Tolerance is not null)
            {
                column.Item().Text("So The Pressure Gauge is confirmed with its Accuracy Class.").FontSize(rowFont + 0.6f);
            }

            column.Item().Text(text =>
            {
                text.Span("*Tolerance = Accuracy Class % * FS").FontSize(rowFont).FontColor(Muted);
            });
            column.Item().Text(text =>
            {
                text.Span("Tolerance = ").FontSize(rowFont + 0.8f).Bold();
                text.Span(data.Tolerance is null
                    ? Empty
                    : Isolate($"{N(data.Tolerance)} {OrEmpty(data.Unit)}")).FontSize(rowFont + 0.8f).Bold()
                    .FontColor(data.Tolerance is null ? Danger : Accent);
            });

            // One signature on this sheet, as on his: the caption, Name, Sign and Position, name blank.
            var first = data.Signatures.OrderBy(s => s.Slot).FirstOrDefault();
            column.Item().PaddingTop(4).Column(signature =>
            {
                signature.Item().Text("Calibrated by :").FontSize(headFont).FontColor(Muted);
                signature.Item().PaddingTop(1).Text(text =>
                {
                    text.Span("Name : ").FontSize(headFont).FontColor(Muted);
                    text.Span(Empty).FontSize(rowFont + 0.6f);
                });
                signature.Item().PaddingTop(2).Text(text => text.Span("Sign : ").FontSize(headFont).FontColor(Muted));
                signature.Item().PaddingTop(1).LineHorizontal(0.8f).LineColor(Line);
                signature.Item().PaddingTop(2).Text(text =>
                {
                    text.Span("Position : ").FontSize(headFont).FontColor(Muted);
                    text.Span(OrEmpty(first?.Position)).FontSize(rowFont);
                });
            });

            // His second page carries the uncertainty paragraph and no footer: the accreditation
            // sentence is printed once, on page 1, as his sheet has it.
            column.Item().PaddingTop(6).Text(
                    "The reported expanded uncertainty is based on a standard uncertainty multiplied by a coverage factor K = 2, providing a level of confidence of approximately 95%.")
                .FontSize(dense ? 6.6f : 7.2f).FontColor(Muted);
        });

        page.Footer().Element(footer => Footer(footer, data, includeText: false));
    }

    /// <summary>One titled block of label/value rows, as his page 2 carries the UUT and the standard.</summary>
    private static void DeviceBlock(IContainer container, string title, (string Label, string Value)[] rows, bool dense, float font)
    {
        container.Border(1).BorderColor(Line).Column(column =>
        {
            column.Item().Background("#eef4f1").PaddingVertical(1.5f).PaddingHorizontal(4).Text(title).FontSize(font + 0.4f).Bold().FontColor(Accent);

            // Two label/value pairs per line, the way his sheet lays these blocks out.
            for (var i = 0; i < rows.Length; i += 2)
            {
                var left = rows[i];
                var right = i + 1 < rows.Length ? rows[i + 1] : (Label: string.Empty, Value: string.Empty);
                column.Item().PaddingHorizontal(4).PaddingVertical(dense ? 0.4f : 1.2f).Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span(left.Label + "  ").FontSize(font).FontColor(Muted);
                        text.Span(left.Value).FontSize(font + 0.6f);
                    });
                    row.RelativeItem().Text(text =>
                    {
                        if (right.Label.Length == 0) return;
                        text.Span(right.Label + "  ").FontSize(font).FontColor(Muted);
                        text.Span(right.Value).FontSize(font + 0.6f);
                    });
                });
            }
        });
    }

    // ---------- page 2: the unaccredited results page ----------

    private static void ResultsPage(PageDescriptor page, CalibrationFormData data)
    {
        page.Size(PageSizes.A4);
        page.Margin(16);
        page.DefaultTextStyle(style => style.FontFamily("Amiri").FontSize(8).FontColor(Ink));

        page.Header().Element(header => Letterhead(header, data));
        page.Content().PaddingTop(6).Column(column =>
        {
            column.Spacing(4);

            column.Item().Element(c => Pairs(c,
                ("Description :", OrEmpty(data.Device.Description)),
                ("ID.Number / Cod :", OrEmpty(data.Device.Code))));
            column.Item().Element(c => Pairs(c,
                ("Certificate No :", OrEmpty(data.CertificateNumber)),
                ("Range :", OrEmpty(data.Device.Range))));
            column.Item().Element(c => Pairs(c,
                ("Accuracy :", data.AccuracyClassPercent is null ? Empty : $"± {N(data.AccuracyClassPercent)} % FS"),
                ("Calibration date :", D(data.CalibrationDateUtc))));
            column.Item().Element(c => Pairs(c,
                ("Calibration due date :", data.TemplateCode == "F/AD.P/11/01"
                    ? $"{D(data.DueDateUtc)}   As requested by the customer"
                    : D(data.DueDateUtc)),
                ("", "")));

            column.Item().PaddingTop(2).Element(c => PointsTable(c, data));

            // The three lines his sheet carries under the table, then one signature.
            if (data.Tolerance is not null)
            {
                column.Item().Text("So The Pressure Gauge is confirmed with its Accuracy Class.").FontSize(8);
            }
            column.Item().Text("*Tolerance = Accuracy Class % * FS").FontSize(7.5f).FontColor(Muted);
            column.Item().Text(text =>
            {
                text.Span("Tolerance = ").FontSize(8).Bold();
                text.Span(data.AccuracyClassPercent is null ? Empty : $"{N(data.AccuracyClassPercent)} % FS")
                    .FontSize(8).Bold().FontColor(data.AccuracyClassPercent is null ? Danger : Accent);
            });

            var first = data.Signatures.OrderBy(s => s.Slot).FirstOrDefault();
            column.Item().PaddingTop(4).Column(signature =>
            {
                signature.Item().Text("Calibrated by :").FontSize(7).FontColor(Muted);
                signature.Item().PaddingTop(1).Text(text =>
                {
                    text.Span("Name : ").FontSize(7).FontColor(Muted);
                    text.Span(Empty).FontSize(8.5f);
                });
                signature.Item().PaddingTop(2).Text(text => text.Span("Sign : ").FontSize(7).FontColor(Muted));
                signature.Item().PaddingTop(1).LineHorizontal(0.8f).LineColor(Line);
                signature.Item().PaddingTop(2).Text(text =>
                {
                    text.Span("Position : ").FontSize(7).FontColor(Muted);
                    text.Span(OrEmpty(first?.Position)).FontSize(8);
                });
            });

            // His three lines, in his words, including "in based on" - his controlled cell.
            column.Item().PaddingTop(6).Text("The reported expanded uncertainty in based on a standard").FontSize(7).FontColor(Muted);
            column.Item().Text("uncertainty multiplied by a coverage factor K=2").FontSize(7).FontColor(Muted);
            column.Item().Text("providing a level of confidence of approximately 95%").FontSize(7).FontColor(Muted);

            // His second closing sentence, in his order: the uncertainty evaluation's basis, not a
            // repeat of the certificate-issue sentence that page 1 already carries.
            column.Item().PaddingTop(2).Text("The uncertainty evaluation has been carried out in accordance with EGAC requirements.")
                .FontSize(7).FontColor(Muted);

            if (!string.IsNullOrWhiteSpace(data.FooterText))
            {
                column.Item().PaddingTop(3).Text(data.FooterText!).FontSize(6.5f).FontColor(Muted);
            }
        });
        page.Footer().Element(footer => Footer(footer, data, includeText: false));
    }

}
