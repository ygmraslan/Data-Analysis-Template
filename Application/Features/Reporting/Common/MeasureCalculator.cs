using DataAnalysis.Application.Features.Reporting.Models;

namespace DataAnalysis.Application.Features.Reporting.Common;

/// <summary>
/// Bir grubun temel toplamlarından raporun bütün ölçülerini hesaplar.
/// Hesaplanan ölçüler toplamdan sonra uygulanır (oranların ortalaması değil,
/// toplamların oranı); hesaplanan bir ölçü başka bir hesaplanan ölçüyü
/// kullanabilir (Risk primi = Frekans × Ort. hasar).
/// </summary>
public sealed class MeasureCalculator
{
    /// <summary>Yanıttaki ondalık basamak; yüzde 0,01 baz puan hassasiyetinin çok üstünde.</summary>
    private const int ResultDecimals = 8;

    private readonly IReadOnlyList<ReportMeasureInfo> _measures;
    private readonly Dictionary<int, ReportMeasureInfo> _byId;
    private readonly Dictionary<int, MeasureExpression> _expressions = new();

    public MeasureCalculator(IReadOnlyList<ReportMeasureInfo> measures)
    {
        _measures = measures;
        _byId = measures.ToDictionary(m => m.MeasureId);

        foreach (var measure in measures.Where(m => m.Expression is not null))
            _expressions[measure.MeasureId] = MeasureExpression.Parse(measure.Expression!);
    }

    /// <param name="baseValues">Temel ölçü kodu → toplam.</param>
    /// <returns>Ölçü kodu → değer; hesaplanamayan (sıfıra bölme) ölçü null.</returns>
    public Dictionary<string, decimal?> Evaluate(IReadOnlyDictionary<string, decimal> baseValues)
    {
        var memo = new Dictionary<int, decimal?>();
        var inProgress = new HashSet<int>();

        decimal? Get(int id)
        {
            if (memo.TryGetValue(id, out var known))
                return known;

            if (!_byId.TryGetValue(id, out var measure) || !inProgress.Add(id))
                return null; // tanımsız ölçü ya da döngüsel formül

            decimal? value = _expressions.TryGetValue(id, out var expression)
                ? expression.Evaluate(Get)
                : baseValues.TryGetValue(measure.Code, out var sum) ? sum : null;

            inProgress.Remove(id);
            return memo[id] = value;
        }

        return _measures.ToDictionary(
            m => m.Code,
            m => Get(m.MeasureId) is { } v ? Math.Round(v, ResultDecimals) : (decimal?)null);
    }
}
