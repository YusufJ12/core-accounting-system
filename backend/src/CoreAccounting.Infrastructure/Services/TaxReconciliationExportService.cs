using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class TaxReconciliationExportService
{
    private static string Label(string id, string zh, string lang) => PdfDocumentLayout.Label(id, zh, lang);
    private static string SafeText(string? val) => ExcelExportService.SafeText(val);

    public static byte[] GenerateTaxReconciliationXlsx(Company co, CorporateTaxComputationDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("RekonsiliasiFiskal", "纳税调整表", lang));
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"SPT PPh Badan {r.TaxYear} ({r.AppliedRegulationRef})", $"企业所得税纳税调整 ({r.TaxYear}年度 · {r.AppliedRegulationRef})", lang);
        ws.SheetView.FreezeRows(4);

        string[] hdrs =
        [
            Label("Kode", "代码", lang), Label("Akun / Koreksi", "会计科目 / 调整项", lang),
            Label("Komersial", "会计金额", lang), Label("Koreksi (+)", "纳税调增", lang),
            Label("Koreksi (-)", "纳税调减", lang), Label("Fiskal", "税法金额", lang),
            Label("Keterangan", "调整依据", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, 7).Style.Font.Bold = true;
        ws.Range(4, 1, 4, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

        var row = 5;
        var corrStart = row;
        foreach (var l in r.AccountReconciliations)
        {
            ws.Cell(row, 1).Value = SafeText(l.AccountCode);
            ws.Cell(row, 2).Value = SafeText(Label(l.NameId, l.NameZh, lang));
            ExcelExportService.SetAmt(ws.Cell(row, 3), l.CommercialAmount);
            ExcelExportService.SetAmt(ws.Cell(row, 4), l.PositiveCorrection);
            ExcelExportService.SetAmt(ws.Cell(row, 5), l.NegativeCorrection);
            ExcelExportService.SetAmt(ws.Cell(row, 6), l.FiscalAmount, true);
            ws.Cell(row, 7).Value = SafeText(ExportLocalizationHelper.FiscalReasonLabel(l.FiscalCategory, l.Section, l.ReasonCode, lang));
            row++;
        }

        foreach (var m in r.ManualAdjustments)
        {
            ws.Cell(row, 1).Value = "MANUAL";
            ws.Cell(row, 2).Value = SafeText(m.Description);
            ExcelExportService.SetAmt(ws.Cell(row, 3), 0m);
            ExcelExportService.SetAmt(ws.Cell(row, 4), m.PositiveCorrection);
            ExcelExportService.SetAmt(ws.Cell(row, 5), m.NegativeCorrection);
            ExcelExportService.SetFormulaAmt(ws.Cell(row, 6), $"D{row}-E{row}", true);
            ws.Cell(row, 7).Value = SafeText(m.RegulationRef ?? Label("Koreksi Manual", "手工调整", lang));
            row++;
        }

        var corrEnd = row - 1;
        var totCorrRow = row++;
        ws.Cell(totCorrRow, 2).Value = Label("Total Koreksi Fiskal", "纳税调整合计", lang);
        ws.Cell(totCorrRow, 2).Style.Font.Bold = true;
        ExcelExportService.SetFormulaAmt(ws.Cell(totCorrRow, 4), corrEnd >= corrStart ? $"SUM(D{corrStart}:D{corrEnd})" : "0");
        ExcelExportService.SetFormulaAmt(ws.Cell(totCorrRow, 5), corrEnd >= corrStart ? $"SUM(E{corrStart}:E{corrEnd})" : "0");

        if (r.LossUsages.Count > 0)
        {
            row++;
            ws.Cell(row, 2).Value = Label("Kompensasi Rugi Fiskal (5 Tahun FIFO)", "以前年度亏损弥补 (5年先进先出)", lang);
            ws.Cell(row, 2).Style.Font.Bold = true;
            row++;
            foreach (var lu in r.LossUsages)
            {
                ws.Cell(row, 1).Value = lu.LossYear.ToString();
                ws.Cell(row, 2).Value = Label($"Rugi {lu.LossYear} (s/d {lu.ExpiresInYear})", $"{lu.LossYear}年亏损 (至{lu.ExpiresInYear})", lang);
                ExcelExportService.SetAmt(ws.Cell(row, 3), lu.AvailableAmount);
                ExcelExportService.SetAmt(ws.Cell(row, 5), lu.UsedThisYear);
                ExcelExportService.SetAmt(ws.Cell(row, 6), lu.RemainingAfter);
                row++;
            }
        }

        row++;
        int WriteVal(string id, string zh, decimal amt)
        {
            var cur = row++;
            ws.Cell(cur, 2).Value = Label(id, zh, lang);
            ws.Cell(cur, 2).Style.Font.Bold = true;
            ExcelExportService.SetAmt(ws.Cell(cur, 6), amt, true);
            return cur;
        }
        int WriteFormula(string id, string zh, string formula)
        {
            var cur = row++;
            ws.Cell(cur, 2).Value = Label(id, zh, lang);
            ws.Cell(cur, 2).Style.Font.Bold = true;
            ExcelExportService.SetFormulaAmt(ws.Cell(cur, 6), formula, true);
            return cur;
        }

        var comRow = WriteVal("Laba / (Rugi) Komersial", "税前会计利润", r.CommercialProfitBeforeTax);
        _ = WriteFormula("Penghasilan Neto Fiskal", "税法应税所得", $"F{comRow}+D{totCorrRow}-E{totCorrRow}");
        _ = WriteVal("Kompensasi Rugi Fiskal", "弥补以前年度亏损", -r.TotalLossCompensated);
        _ = WriteVal("PKP (Dibulatkan Rp 1.000)", "应纳税所得额 (PKP)", r.TaxableIncomePkpRounded);
        if (r.AppliedRegime == TaxRegime.UmkmFinalPp55)
            _ = WriteVal("Estimasi PPh Final UMKM (PP 55)", "小微企业最终所得税 (PP 55)", r.UmkmFinalTaxEstimate);
        else
        {
            _ = WriteVal($"PKP Fasilitas Pasal 31E ({r.FacilityRatePercent:0.##}%)", $"31E优惠应税额 ({r.FacilityRatePercent:0.##}%)", r.Facility31EPkp);
            _ = WriteVal($"PKP Non-Fasilitas ({r.StandardRatePercent:0.##}%)", $"标准税率应税额 ({r.StandardRatePercent:0.##}%)", r.NonFacilityPkp);
        }
        var taxRow = WriteVal("PPh Badan Terutang", "应纳企业所得税", r.CorporateTaxPayable);
        var crStart = WriteVal("Kredit Pajak PPh Pasal 22", "已预缴 PPh 22", r.CreditPph22);
        _ = WriteVal("Kredit Pajak PPh Pasal 23", "已预缴 PPh 23", r.CreditPph23);
        _ = WriteVal("Kredit Pajak PPh Pasal 24", "境外税收抵免 PPh 24", r.CreditPph24);
        var crEnd = WriteVal("Kredit Pajak PPh Pasal 25", "已预缴 PPh 25", r.CreditPph25);
        var totCrRow = WriteFormula("Total Kredit Pajak", "税收抵免合计", $"SUM(F{crStart}:F{crEnd})");
        var setRow = WriteFormula("PPh 29 Kurang / (28A Lebih) Bayar", "应补 PPh 29 / (应退 PPh 28A)", $"F{taxRow}-F{totCrRow}");
        ws.Range(setRow, 1, setRow, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        _ = WriteVal("Estimasi Angsuran PPh 25 / Bulan Tahun Depan", "下年度预计月缴 PPh 25", r.EstimatedNextYearMonthlyPph25);

        ExcelExportService.WriteSheetFooter(ws, row, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }

    public static byte[] GenerateTaxReconciliationPdf(Company co, CorporateTaxComputationDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Rekonsiliasi Fiskal & PPh Badan ({r.TaxYear})", $"纳税调整工作底稿与所得税计算 ({r.TaxYear}年度)", lang);
        var reportDate = new DateOnly(r.TaxYear, 12, 31);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(PdfDocumentLayout.BaseStyle());
            page.Header().Element(c => PdfDocumentLayout.HeaderBlock(c, co, cfg, title, r.AppliedRegulationRef, lang));
            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(8);
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.ConstantColumn(55); cols.RelativeColumn(); cols.ConstantColumn(80); cols.ConstantColumn(80); cols.ConstantColumn(80); cols.ConstantColumn(80); });
                    t.Header(h =>
                    {
                        string[] hdrs = [Label("Kode", "代码", lang), Label("Akun / Koreksi", "科目 / 调整项", lang), Label("Komersial", "会计金额", lang), Label("+ Positif", "调增", lang), Label("- Negatif", "调减", lang), Label("Fiskal", "税法金额", lang)];
                        foreach (var lbl in hdrs) h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(lbl).SemiBold();
                    });

                    foreach (var line in r.AccountReconciliations)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(line.AccountCode);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(Label(line.NameId, line.NameZh, lang));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, line.CommercialAmount));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, line.PositiveCorrection));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, line.NegativeCorrection));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, line.FiscalAmount, true));
                    }

                    foreach (var m in r.ManualAdjustments)
                    {
                        var label = string.IsNullOrWhiteSpace(m.RegulationRef) ? m.Description : $"{m.Description} ({m.RegulationRef})";
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text("MANUAL");
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(label);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, 0m));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, m.PositiveCorrection));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, m.NegativeCorrection));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, m.PositiveCorrection - m.NegativeCorrection, true));
                    }
                });

                if (r.LossUsages.Count > 0)
                {
                    col.Item().Border(0.75f).BorderColor("#CBD5E1").Padding(6).Column(lbox =>
                    {
                        lbox.Item().Text(Label("Kompensasi Kerugian Fiskal (5 Tahun FIFO)", "以前年度亏损弥补 (5年先进先出)", lang)).SemiBold();
                        foreach (var lu in r.LossUsages)
                        {
                            lbox.Item().Row(rw =>
                            {
                                rw.RelativeItem().Text($"{lu.LossYear} ({Label("s/d", "至", lang)} {lu.ExpiresInYear})");
                                rw.ConstantItem(110).Element(c => PdfDocumentLayout.CellAmt(c, lu.AvailableAmount));
                                rw.ConstantItem(110).Element(c => PdfDocumentLayout.CellAmt(c, -lu.UsedThisYear, true));
                                rw.ConstantItem(110).Element(c => PdfDocumentLayout.CellAmt(c, lu.RemainingAfter));
                            });
                        }
                    });
                }

                col.Item().Border(1).BorderColor("#CBD5E1").Padding(8).Column(box =>
                {
                    void Row(string id, string zh, decimal amt, bool highlight = false) =>
                        box.Item().Background(highlight ? "#EFF6FF" : "#FFFFFF").PaddingVertical(1.5f).Row(rw =>
                        {
                            rw.RelativeItem().Text(Label(id, zh, lang)).SemiBold();
                            rw.ConstantItem(135).Element(c => PdfDocumentLayout.CellAmt(c, amt, true));
                        });

                    Row("Laba/(Rugi) Komersial", "税前会计利润", r.CommercialProfitBeforeTax);
                    Row("Penghasilan Neto Fiskal", "纳税调整后所得", r.FiscalNetIncome);
                    Row("Kompensasi Rugi Fiskal", "弥补以前年度亏损", -r.TotalLossCompensated);
                    Row("PKP (Dibulatkan Rp 1.000)", "应纳税所得额 (PKP)", r.TaxableIncomePkpRounded);
                    if (r.AppliedRegime == TaxRegime.UmkmFinalPp55)
                        Row("Estimasi PPh Final UMKM (PP 55)", "小微企业最终所得税 (PP 55)", r.UmkmFinalTaxEstimate, true);
                    else
                    {
                        Row($"PKP Fasilitas Pasal 31E ({r.FacilityRatePercent:0.##}%)", $"31E优惠部分 ({r.FacilityRatePercent:0.##}%)", r.Facility31EPkp);
                        Row($"PKP Non-Fasilitas ({r.StandardRatePercent:0.##}%)", $"标准税率部分 ({r.StandardRatePercent:0.##}%)", r.NonFacilityPkp);
                    }
                    Row("PPh Badan Terutang", "应纳企业所得税", r.CorporateTaxPayable);
                    Row("Kredit PPh 22 / PPh 23", "已预缴 PPh 22 / 23", -(r.CreditPph22 + r.CreditPph23));
                    Row("Kredit PPh 24 / PPh 25", "已预缴 PPh 24 / 25", -(r.CreditPph24 + r.CreditPph25));
                    Row("Total Kredit Pajak (22/23/24/25)", "税收抵免合计 (22/23/24/25)", -r.TotalTaxCredits);
                    Row("PPh 29 Kurang / (28A Lebih) Bayar", "应补 PPh 29 / (应退 PPh 28A)", r.UnderOrOverPaymentAmount, true);
                    Row("Estimasi Angsuran PPh 25 / Bulan", "下年度预计月缴 PPh 25", r.EstimatedNextYearMonthlyPph25);
                });
                col.Item().Element(c => PdfDocumentLayout.SignatureBlock(c, co, cfg, reportDate, lang));
            });
            page.Footer().Element(c => PdfDocumentLayout.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }
}
