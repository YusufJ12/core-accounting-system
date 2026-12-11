using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Infrastructure.Services;

public static class CoaImportHelper
{
    private static readonly Dictionary<string, string> TypeAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["KAS"] = "CASH",
        ["KAS & SETARA KAS"] = "CASH",
        ["KAS DAN SETARA KAS"] = "CASH",
        ["KAS KECIL"] = "CASH",
        ["TUNAI"] = "CASH",
        ["现金"] = "CASH",
        ["库存现金"] = "CASH",
        ["BANK"] = "BANK",
        ["银行"] = "BANK",
        ["银行存款"] = "BANK",
        ["PIUTANG"] = "AR",
        ["PIUTANG USAHA"] = "AR",
        ["PIUTANG DAGANG"] = "AR",
        ["RECEIVABLE"] = "AR",
        ["ACCOUNTS RECEIVABLE"] = "AR",
        ["应收账款"] = "AR",
        ["PERSEDIAAN"] = "INV",
        ["PERSEDIAAN BARANG"] = "INV",
        ["INVENTORY"] = "INV",
        ["存货"] = "INV",
        ["BAHAN BAKU"] = "INV_RM",
        ["BARANG DALAM PROSES"] = "INV_WIP",
        ["BARANG JADI"] = "INV_FG",
        ["PAJAK DIBAYAR DIMUKA"] = "TAX_PREPAID",
        ["PAJAK DIBAYAR DI MUKA"] = "TAX_PREPAID",
        ["PPN MASUKAN"] = "TAX_PREPAID",
        ["ASET LANCAR LAINNYA"] = "OTHER_CA",
        ["AKTIVA LANCAR LAINNYA"] = "OTHER_CA",
        ["BIAYA DIBAYAR DI MUKA"] = "OTHER_CA",
        ["BIAYA DIBAYAR DIMUKA"] = "OTHER_CA",
        ["ASET TETAP"] = "FA",
        ["AKTIVA TETAP"] = "FA",
        ["FIXED ASSET"] = "FA",
        ["固定资产"] = "FA",
        ["AKUMULASI PENYUSUTAN"] = "ACCUM_DEP",
        ["AKUMULASI"] = "ACCUM_DEP",
        ["累计折旧"] = "ACCUM_DEP",
        ["ASET TAK BERWUJUD"] = "INTANGIBLE",
        ["UTANG"] = "AP",
        ["HUTANG"] = "AP",
        ["UTANG USAHA"] = "AP",
        ["HUTANG USAHA"] = "AP",
        ["UTANG DAGANG"] = "AP",
        ["HUTANG DAGANG"] = "AP",
        ["PAYABLE"] = "AP",
        ["ACCOUNTS PAYABLE"] = "AP",
        ["应付账款"] = "AP",
        ["UTANG PAJAK"] = "TAX_PAYABLE",
        ["HUTANG PAJAK"] = "TAX_PAYABLE",
        ["PAJAK TERUTANG"] = "TAX_PAYABLE",
        ["PPN KELUARAN"] = "TAX_PAYABLE",
        ["LIABILITAS LANCAR LAINNYA"] = "OTHER_CL",
        ["KEWAJIBAN LANCAR LAINNYA"] = "OTHER_CL",
        ["UTANG JANGKA PANJANG"] = "LONG_LIAB",
        ["HUTANG JANGKA PANJANG"] = "LONG_LIAB",
        ["LIABILITAS JANGKA PANJANG"] = "LONG_LIAB",
        ["MODAL"] = "EQUITY",
        ["EKUITAS"] = "EQUITY",
        ["LABA DITAHAN"] = "EQUITY",
        ["实收资本"] = "EQUITY",
        ["PRIVE"] = "CONTRA_EQUITY",
        ["DIVIDEN"] = "CONTRA_EQUITY",
        ["PENDAPATAN"] = "REV",
        ["PENDAPATAN USAHA"] = "REV",
        ["PENJUALAN"] = "REV",
        ["REVENUE"] = "REV",
        ["SALES"] = "REV",
        ["主营业务收入"] = "REV",
        ["PEMBELIAN"] = "PURCHASE",
        ["HPP"] = "COGS",
        ["HARGA POKOK PENJUALAN"] = "COGS",
        ["BEBAN POKOK PENJUALAN"] = "COGS",
        ["主营业务成本"] = "COGS",
        ["BEBAN PENJUALAN"] = "SELL_EXP",
        ["BEBAN PEMASARAN"] = "SELL_EXP",
        ["销售费用"] = "SELL_EXP",
        ["BEBAN"] = "GA_EXP",
        ["BIAYA"] = "GA_EXP",
        ["BEBAN OPERASIONAL"] = "GA_EXP",
        ["BEBAN ADMINISTRASI"] = "GA_EXP",
        ["BEBAN ADMINISTRASI & UMUM"] = "GA_EXP",
        ["EXPENSE"] = "GA_EXP",
        ["管理费用"] = "GA_EXP",
        ["PENDAPATAN LAIN"] = "OTHER_INC",
        ["PENDAPATAN LAIN-LAIN"] = "OTHER_INC",
        ["其他业务收入"] = "OTHER_INC",
        ["BEBAN LAIN"] = "OTHER_EXP",
        ["BEBAN LAIN-LAIN"] = "OTHER_EXP",
        ["其他支出"] = "OTHER_EXP",
        ["BEBAN PAJAK"] = "TAX_EXP",
        ["PAJAK PENGHASILAN"] = "TAX_EXP",
        ["所得税费用"] = "TAX_EXP",
    };

    private static readonly Dictionary<string, string> ExactNameZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Kas"] = "库存现金",
        ["Kas Besar"] = "库存现金",
        ["Kas Kecil"] = "备用金",
        ["Kas Kecil Operasional"] = "日常备用金",
        ["Bank"] = "银行存款",
        ["Piutang Usaha"] = "应收账款",
        ["Piutang Dagang"] = "应收账款",
        ["Piutang Lain-lain"] = "其他应收款",
        ["Persediaan"] = "存货",
        ["Persediaan Barang Dagang"] = "库存商品",
        ["Aset Tetap"] = "固定资产",
        ["Akumulasi Penyusutan"] = "累计折旧",
        ["Utang Usaha"] = "应付账款",
        ["Hutang Usaha"] = "应付账款",
        ["Utang Pajak"] = "应交税费",
        ["Hutang Pajak"] = "应交税费",
        ["Modal Saham"] = "实收资本",
        ["Laba Ditahan"] = "未分配利润",
        ["Pendapatan Usaha"] = "主营业务收入",
        ["Penjualan"] = "主营业务收入",
        ["Harga Pokok Penjualan"] = "主营业务成本",
        ["Beban Gaji"] = "工资薪酬",
        ["Beban Sewa"] = "租赁费",
        ["Beban Listrik"] = "水电费",
        ["Beban Administrasi"] = "管理费用",
        ["Beban Pemasaran"] = "销售费用",
        ["Beban Lain-lain"] = "其他支出",
    };

    public static AccountType? ResolveAccountType(
        string rawType,
        IReadOnlyDictionary<string, AccountType> byCode,
        IReadOnlyList<AccountType> allTypes)
    {
        var key = rawType.Trim();
        if (string.IsNullOrWhiteSpace(key)) return null;

        if (byCode.TryGetValue(key.ToUpperInvariant(), out var exact))
            return exact;

        var byName = allTypes.FirstOrDefault(t =>
            t.NameId.Equals(key, StringComparison.OrdinalIgnoreCase) ||
            t.NameZh.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (byName is not null)
            return byName;

        if (TypeAliases.TryGetValue(key, out var mappedCode) &&
            byCode.TryGetValue(mappedCode, out var aliased))
            return aliased;

        return null;
    }

    public static NormalBalance ParseNormalBalance(string raw, NormalBalance fallback)
    {
        var s = raw.Trim();
        if (string.IsNullOrWhiteSpace(s)) return fallback;
        if (s.Equals("D", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("DEBIT", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("DEBET", StringComparison.OrdinalIgnoreCase) ||
            s is "借" or "借方")
            return NormalBalance.Debit;

        if (s.Equals("K", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("C", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("CREDIT", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("KREDIT", StringComparison.OrdinalIgnoreCase) ||
            s is "贷" or "贷方")
            return NormalBalance.Credit;

        return Enum.TryParse<NormalBalance>(s, true, out var parsed) ? parsed : fallback;
    }

    public static string SuggestNameZh(string nameId, AccountType accType)
    {
        var trimmed = nameId.Trim();
        if (ExactNameZh.TryGetValue(trimmed, out var zh))
            return zh;

        return string.IsNullOrWhiteSpace(accType.NameZh) ? trimmed : $"{accType.NameZh} ({trimmed})";
    }
}
