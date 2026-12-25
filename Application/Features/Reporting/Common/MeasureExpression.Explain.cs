using System.Globalization;
using System.Text;
using DataAnalysis.Domain.Entities.Reporting;

namespace DataAnalysis.Application.Features.Reporting.Common;

/// <summary>Açıklama için formülün başvurduğu ölçünün bilgisi.</summary>
public sealed record ExplainedMeasure(string Name, string Code, MeasureFormat Format);

/// <summary>
/// Formülün ekranda parça parça çizilmesi için: ölçüler çip, işlemler simge olarak
/// gösterilir; önizlemede ölçü yerine değeri yazılarak örnek hesap kurulur.
/// </summary>
public sealed record FormulaToken
{
    /// <summary>measure, number, operator ya da paren.</summary>
    public string Kind { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public int? MeasureId { get; init; }
    public string? Code { get; init; }
}

/// <summary>
/// Formül bir kalıba uyuyorsa kalıbın seçimleri (ölçü adlarıyla); sihirbaz var olan
/// ölçüyü açarken bunlarla doldurulur. Uymuyorsa formül "özel"dir.
/// </summary>
public sealed record FormulaTemplate
{
    /// <summary>ratio, product, difference ya da sum.</summary>
    public string Type { get; init; } = string.Empty;
    public IReadOnlyList<string> Numerator { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Denominator { get; init; } = Array.Empty<string>();
    public string? A { get; init; }
    public string? B { get; init; }
    public IReadOnlyList<string> Items { get; init; } = Array.Empty<string>();

    /// <summary>Pay, payda ve zincir; her terim önündeki işlemle (+, -, *). İlk terimin işlemi "+".</summary>
    public IReadOnlyList<FormulaTerm> NumeratorTerms { get; init; } = Array.Empty<FormulaTerm>();
    public IReadOnlyList<FormulaTerm> DenominatorTerms { get; init; } = Array.Empty<FormulaTerm>();
    public IReadOnlyList<FormulaTerm> ItemTerms { get; init; } = Array.Empty<FormulaTerm>();
}

/// <summary>Kalıptaki bir terim: ölçü adı ve önündeki işlem (+, - ya da *).</summary>
public sealed record FormulaTerm(string Name, string Op);

/// <summary>Formülün iş birimine anlatımı: ne yapar, sonucu hangi birimde, nelere dikkat.</summary>
public sealed record FormulaExplanation
{
    /// <summary>ratio, product, difference, sum ya da custom.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Oran, Çarpım, Fark, Toplam ya da Özel formül.</summary>
    public string TypeLabel { get; init; } = string.Empty;

    /// <summary>Tek cümlelik Türkçe anlatım (ör. "Ödenen hasar ve Muallak hasar toplamı, Net prim değerine bölünür.").</summary>
    public string Sentence { get; init; } = string.Empty;

    /// <summary>Formül, işlem simgeleriyle (÷ ×) ve ölçü adlarıyla: "(Ödenen hasar + Muallak hasar) ÷ Net prim".</summary>
    public string Plain { get; init; } = string.Empty;

    public IReadOnlyList<FormulaToken> Tokens { get; init; } = Array.Empty<FormulaToken>();
    public FormulaTemplate? Template { get; init; }

    /// <summary>Sonucun birimi: rate, amount, count, constant; çıkarılamıyorsa null.</summary>
    public string? Unit { get; init; }

    /// <summary>Birim hesabı (ör. "tutar ÷ tutar → oran").</summary>
    public string? UnitText { get; init; }

    /// <summary>Birime uygun biçim: Percent, Currency ya da Number.</summary>
    public string? SuggestedFormat { get; init; }

    /// <summary>Bilgi: sıfıra bölme, toplamlar üzerinden hesap gibi.</summary>
    public IReadOnlyList<string> Notes { get; init; } = Array.Empty<string>();

    /// <summary>Olası yanlışlık (ör. tutar ile adet toplanıyor); yayını engellemez.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed partial class MeasureExpression
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// Formülü iş birimine anlatır. <paramref name="lookup"/> başvurulan ölçünün adını,
    /// kodunu ve biçimini verir; birim biçimden çıkarılır (yüzde → oran, tutar → TL,
    /// sayı → adet). Uyarılar yayını engellemez, kullanıcıyı düşündürür.
    /// </summary>
    public FormulaExplanation Explain(Func<int, ExplainedMeasure> lookup)
    {
        var explainer = new Explainer(lookup);
        var tokens = new List<FormulaToken>();
        explainer.Tokens(_root, 0, tokens);

        var unit = explainer.UnitOf(_root);
        var (type, template) = explainer.Shape(_root);

        var notes = new List<string>();
        if (Contains(_root, n => n is Divide || n is Binary { Operator: '/' }))
        {
            notes.Add("Bölen (payda) sıfır olduğunda sonuç hata vermez, boş (—) görünür.");
            notes.Add("Hesap toplamlar üzerinden yapılır: önce seçili satırlardaki her ölçü toplanır, sonra bölünür. " +
                      "Satır satır oranların ortalaması alınmaz; bu yüzden yıl ve toplam satırları birbiriyle tutarlıdır.");
        }
        foreach (var factor in ConstantFactors(_root).Where(f => f is > 0 and < 1).Distinct())
            notes.Add($"{Num(factor)} ile çarpmak, değerin yüzde {Num(factor * 100)} kadarını almak demektir.");

        return new FormulaExplanation
        {
            Type = type,
            TypeLabel = type switch
            {
                "ratio" => "Oran",
                "product" => "Çarpım",
                "difference" => "Fark",
                "sum" => "Toplam",
                _ => "Özel formül",
            },
            Sentence = explainer.Sentence(_root),
            Plain = Join(tokens),
            Tokens = tokens,
            Template = template,
            Unit = unit is Unit.Unknown ? null : unit.ToString().ToLowerInvariant(),
            UnitText = explainer.UnitText(_root, unit),
            SuggestedFormat = unit switch
            {
                Unit.Rate => nameof(MeasureFormat.Percent),
                Unit.Amount => nameof(MeasureFormat.Currency),
                Unit.Count or Unit.Constant => nameof(MeasureFormat.Number),
                _ => null,
            },
            Notes = notes,
            Warnings = explainer.Warnings.Distinct().ToList(),
        };
    }

    private static string Num(decimal value) => value.ToString("0.######", TurkishCulture);

    private static bool Contains(Node node, Func<Node, bool> predicate) => predicate(node) || node switch
    {
        Negate n => Contains(n.Operand, predicate),
        Binary b => Contains(b.Left, predicate) || Contains(b.Right, predicate),
        Divide d => Contains(d.Numerator, predicate) || Contains(d.Denominator, predicate),
        _ => false,
    };

    /// <summary>Sabit sayıyla çarpılan yerlerdeki sabitler (0,9 × Muallak hasar gibi).</summary>
    private static IEnumerable<decimal> ConstantFactors(Node node) => node switch
    {
        Binary { Operator: '*', Left: Number l } b => ConstantFactors(b.Right).Prepend(l.Value),
        Binary { Operator: '*', Right: Number r } b => ConstantFactors(b.Left).Prepend(r.Value),
        Binary b => ConstantFactors(b.Left).Concat(ConstantFactors(b.Right)),
        Divide d => ConstantFactors(d.Numerator).Concat(ConstantFactors(d.Denominator)),
        Negate n => ConstantFactors(n.Operand),
        _ => Enumerable.Empty<decimal>(),
    };

    private static string Join(IReadOnlyList<FormulaToken> tokens)
    {
        var sb = new StringBuilder();
        foreach (var t in tokens)
        {
            var noSpace = sb.Length == 0 || sb[^1] == '(' || t.Text == ")"
                || (sb[^1] == '−' && sb.Length == 1);
            if (!noSpace) sb.Append(' ');
            sb.Append(t.Text);
        }
        return sb.ToString();
    }

    private enum Unit { Unknown, Constant, Rate, Amount, Count }

    private sealed class Explainer(Func<int, ExplainedMeasure> lookup)
    {
        public List<string> Warnings { get; } = new();

        // ------------------------------------------------------------ simgeler

        public void Tokens(Node node, int parentPrecedence, List<FormulaToken> output)
        {
            switch (node)
            {
                case Number n:
                    output.Add(new FormulaToken { Kind = "number", Text = Num(n.Value) });
                    break;
                case Reference r:
                    var m = lookup(r.MeasureId);
                    output.Add(new FormulaToken { Kind = "measure", Text = m.Name, MeasureId = r.MeasureId, Code = m.Code });
                    break;
                case Negate neg:
                    output.Add(Op("−"));
                    Tokens(neg.Operand, 3, output);
                    break;
                case Binary b:
                    Infix(b.Operator, b.Left, b.Right, parentPrecedence, output);
                    break;
                case Divide d:
                    Infix('/', d.Numerator, d.Denominator, parentPrecedence, output);
                    break;
            }
        }

        private void Infix(char op, Node left, Node right, int parentPrecedence, List<FormulaToken> output)
        {
            var precedence = op is '+' or '-' ? 1 : 2;
            var wrap = precedence < parentPrecedence;
            if (wrap) output.Add(new FormulaToken { Kind = "paren", Text = "(" });
            Tokens(left, precedence, output);
            output.Add(Op(op switch { '+' => "+", '-' => "−", '*' => "×", _ => "÷" }));
            Tokens(right, precedence + 1, output);
            if (wrap) output.Add(new FormulaToken { Kind = "paren", Text = ")" });
        }

        private static FormulaToken Op(string text) => new() { Kind = "operator", Text = text };

        private string Plain(Node node)
        {
            var tokens = new List<FormulaToken>();
            Tokens(node, 0, tokens);
            return Join(tokens);
        }

        // -------------------------------------------------------------- cümle

        public string Sentence(Node node) => node switch
        {
            Reference r => $"{lookup(r.MeasureId).Name} değeri aynen alınır.",
            Number n => $"Sabit değer: {Num(n.Value)}.",
            Negate n => $"{Noun(n.Operand)} değerinin işareti ters çevrilir.",
            Divide d => $"{Noun(d.Numerator)}, {Noun(d.Denominator)} değerine bölünür.",
            Binary { Operator: '/' } b => $"{Noun(b.Left)}, {Noun(b.Right)} değerine bölünür.",
            Binary { Operator: '*', Right: Number k } b => $"{Noun(b.Left)}, {Num(k.Value)} ile çarpılır.",
            Binary { Operator: '*', Left: Number k } b => $"{Noun(b.Right)}, {Num(k.Value)} ile çarpılır.",
            Binary { Operator: '*' } b => $"{Noun(b.Left)} ile {Noun(b.Right)} çarpılır.",
            Binary { Operator: '+' } b when PlusTerms(b) is { } terms => $"{List(terms.Select(Noun))} toplanır.",
            Binary { Operator: '-' } b when MinusTerms(b) is [var first, .. var rest] =>
                $"{Noun(first)} değerinden {List(rest.Select(Noun))} çıkarılır.",
            _ => $"{Plain(node)} hesaplanır.",
        };

        /// <summary>Cümle içinde bir parçanın adı: "A ve B toplamı", "A ÷ B oranı".</summary>
        private string Noun(Node node) => node switch
        {
            Reference r => lookup(r.MeasureId).Name,
            Number n => Num(n.Value),
            Binary { Operator: '+' } b when PlusTerms(b) is { } terms => $"{List(terms.Select(Noun))} toplamı",
            Binary { Operator: '-' } b => $"{Plain(b)} farkı",
            Binary { Operator: '*', Right: Number k } b => $"{Noun(b.Left)} (× {Num(k.Value)})",
            Binary { Operator: '*', Left: Number k } b => $"{Noun(b.Right)} (× {Num(k.Value)})",
            Binary { Operator: '*' } b => $"{Plain(b)} çarpımı",
            Binary { Operator: '/' } or Divide => $"{Plain(node)} oranı",
            _ => Plain(node),
        };

        private static string List(IEnumerable<string> items)
        {
            var list = items.ToList();
            return list.Count <= 1 ? string.Concat(list) : $"{string.Join(", ", list.Take(list.Count - 1))} ve {list[^1]}";
        }

        /// <summary>
        /// A − B − C zinciri: [A, B, C]. İlk terim + içerebilir ("A ve B toplamı değerinden C
        /// çıkarılır"); çıkarılanlardan biri +/− ise zincir burada biter ve o terim tek parça kalır.
        /// </summary>
        private static List<Node> MinusTerms(Node node) =>
            node is Binary { Operator: '-' } b ? [.. MinusTerms(b.Left), b.Right] : [node];

        /// <summary>Yalnız + ile bağlı terimler (A + B + C); arada − varsa null.</summary>
        private static List<Node>? PlusTerms(Node node)
        {
            if (node is not Binary { Operator: '+' } b) return [node];
            var left = PlusTerms(b.Left);
            var right = b.Right is Binary { Operator: '+' or '-' } ? null : new List<Node> { b.Right };
            return left is null || right is null ? null : [.. left, .. right];
        }

        // -------------------------------------------------------------- kalıp

        public (string Type, FormulaTemplate? Template) Shape(Node node)
        {
            List<string>? Names(Node n) =>
                PlusTerms(n) is { } terms && terms.All(t => t is Reference)
                    ? terms.Select(t => lookup(((Reference)t).MeasureId).Name).ToList()
                    : null;
            string? NameOf(Node n) => n is Reference r ? lookup(r.MeasureId).Name : null;
            FormulaTemplate? Ratio(Node num, Node den) =>
                Terms(num) is { } nt && Terms(den) is { } dt
                    ? new FormulaTemplate
                    {
                        Type = "ratio",
                        Numerator = Names(num) ?? [],
                        Denominator = Names(den) ?? [],
                        NumeratorTerms = nt,
                        DenominatorTerms = dt,
                    }
                    : null;

            switch (node)
            {
                case Divide d:
                    return ("ratio", Ratio(d.Numerator, d.Denominator));
                case Binary { Operator: '/' } b:
                    return ("ratio", Ratio(b.Left, b.Right));
                case Binary { Operator: '*' } b when NameOf(b.Left) is { } a && NameOf(b.Right) is { } c:
                    return ("product", new FormulaTemplate { Type = "product", A = a, B = c });
                case Binary { Operator: '-' } b when NameOf(b.Left) is { } a2 && NameOf(b.Right) is { } c2:
                    return ("difference", new FormulaTemplate { Type = "difference", A = a2, B = c2 });
                case Binary { Operator: '+' or '-' or '*' } b:
                    var kind = b.Operator switch { '*' => "product", '-' => "difference", _ => "sum" };
                    return Terms(b) is { Count: >= 2 } items
                        ? ("sum", new FormulaTemplate { Type = "sum", Items = Names(b) ?? [], ItemTerms = items })
                        : (kind, null);
                default:
                    return ("custom", null);
            }
        }

        /// <summary>
        /// Soldan sağa yazılabilen terim zinciri: A − B × C + D → [(A,+), (B,-), (C,*), (D,+)].
        /// Yazıldığı gibi okunduğunda (× önce) aynı ağaç çıkmıyorsa, ör. (A + B) × C ya da
        /// A − (B + C), null: bu formül kalıba sığmaz, serbest formül olarak açılır.
        /// </summary>
        private List<FormulaTerm>? Terms(Node node)
        {
            if (node is Binary { Operator: '+' or '-' } b)
            {
                var left = Terms(b.Left);
                var right = Product(b.Right);
                if (left is null || right is null) return null;
                right[0] = right[0] with { Op = b.Operator.ToString() };
                return [.. left, .. right];
            }
            return Product(node);
        }

        /// <summary>Yalnız × ile bağlı ölçüler: A × B × C.</summary>
        private List<FormulaTerm>? Product(Node node) => node switch
        {
            Reference r => [new FormulaTerm(lookup(r.MeasureId).Name, "+")],
            Binary { Operator: '*', Right: Reference r } b when Product(b.Left) is { } left =>
                [.. left, new FormulaTerm(lookup(r.MeasureId).Name, "*")],
            _ => null,
        };

        // -------------------------------------------------------------- birim

        public Unit UnitOf(Node node)
        {
            switch (node)
            {
                case Number:
                    return Unit.Constant;
                case Reference r:
                    return lookup(r.MeasureId).Format switch
                    {
                        MeasureFormat.Percent => Unit.Rate,
                        MeasureFormat.Currency => Unit.Amount,
                        _ => Unit.Count,
                    };
                case Negate n:
                    return UnitOf(n.Operand);
                case Divide d:
                    return Quotient(d.Numerator, d.Denominator);
                case Binary { Operator: '/' } b:
                    return Quotient(b.Left, b.Right);
                case Binary { Operator: '*' } b:
                {
                    var (l, r) = (UnitOf(b.Left), UnitOf(b.Right));
                    if (l == Unit.Unknown || r == Unit.Unknown) return Unit.Unknown;
                    if (r == Unit.Constant) return l;
                    if (l == Unit.Constant || l == Unit.Rate) return r;
                    if (r == Unit.Rate) return l;
                    if (l != r) return Unit.Amount; // tutar × adet (ortalama × adet = toplam tutar)
                    if (l == Unit.Amount)
                        Warnings.Add($"{Plain(b)}: iki tutar çarpılıyor; sonuç TL × TL olur, raporda genelde anlamlı değildir.");
                    return Unit.Unknown;
                }
                case Binary b:
                {
                    var (l, r) = (UnitOf(b.Left), UnitOf(b.Right));
                    if (l == Unit.Unknown || r == Unit.Unknown) return Unit.Unknown;
                    if (l == Unit.Constant) return r;
                    if (r == Unit.Constant || l == r) return l;
                    var verb = b.Operator == '+' ? "toplanıyor" : "çıkarılıyor";
                    Warnings.Add($"{Plain(b.Left)} ({Label(l)}) ile {Plain(b.Right)} ({Label(r)}) {verb}. " +
                                 "Farklı birimler toplanıp çıkarılınca sonuç anlamsız olur; doğru ölçüleri seçtiğinizden emin olun.");
                    return Unit.Unknown;
                }
                default:
                    return Unit.Unknown;
            }
        }

        private Unit Quotient(Node numerator, Node denominator)
        {
            var (n, d) = (UnitOf(numerator), UnitOf(denominator));
            if (n == Unit.Unknown || d == Unit.Unknown) return Unit.Unknown;
            if (d == Unit.Constant || d == Unit.Rate) return n;
            if (n == d) return Unit.Rate;                              // tutar ÷ tutar, adet ÷ adet
            if (n == Unit.Amount && d == Unit.Count) return Unit.Amount; // ortalama tutar
            if (n == Unit.Count && d == Unit.Amount)
                Warnings.Add($"{Plain(numerator)} (adet), {Plain(denominator)} (tutar) değerine bölünüyor; " +
                             "sonuç \"TL başına adet\" olur. Pay ile paydanın yeri ters olmasın?");
            return Unit.Unknown;
        }

        public string? UnitText(Node node, Unit result)
        {
            var top = node switch
            {
                Divide d => (UnitOf(d.Numerator), "÷", UnitOf(d.Denominator)),
                Binary b => (UnitOf(b.Left), b.Operator switch { '+' => "+", '-' => "−", '*' => "×", _ => "÷" }, UnitOf(b.Right)),
                _ => ((Unit, string, Unit)?)null,
            };

            // Uyarılar UnitOf içinde yazılır; burada tekrar oluşanlar Explain sonunda tekilleşir.
            if (result == Unit.Unknown)
                return top is { } u && u.Item1 != Unit.Unknown && u.Item3 != Unit.Unknown
                    ? $"{Label(u.Item1)} {u.Item2} {Label(u.Item3)} → birimi belirsiz"
                    : null;

            var meaning = result == Unit.Amount && node is Divide or Binary { Operator: '/' } && top?.Item3 == Unit.Count
                ? "tutar (adet başına ortalama)"
                : Label(result);
            return top is { } t ? $"{Label(t.Item1)} {t.Item2} {Label(t.Item3)} → {meaning}" : $"Sonuç: {meaning}";
        }

        private static string Label(Unit unit) => unit switch
        {
            Unit.Rate => "oran",
            Unit.Amount => "tutar",
            Unit.Count => "adet",
            Unit.Constant => "sabit sayı",
            _ => "belirsiz",
        };
    }
}
