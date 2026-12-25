using System.Globalization;
using System.Text;

namespace DataAnalysis.Application.Features.Reporting.Common;

/// <summary>
/// Hesaplanan ölçü formülü. Türkçe yazılır, Excel'deki gibi bağımsız değişken
/// ayırıcısı noktalı virgüldür; diğer ölçülere Id ile başvurulur:
/// <code>BÖL({ölçü:2} + {ölçü:3}; {ölçü:1})</code>
///
/// Desteklenenler: <c>+ - * /</c>, parantez, tekli eksi, sayı (ondalık nokta ya da
/// virgül), <c>{ölçü:N}</c> ve <c>BÖL(pay; payda)</c>. Sıfıra bölme (BÖL ya da /)
/// boş değer verir ve boş değer işlemlerde boş olarak yayılır; ekranda "—" görünür.
/// </summary>
public sealed partial class MeasureExpression
{
    private readonly Node _root;

    private MeasureExpression(string text, Node root, IReadOnlySet<int> references)
    {
        Text = text;
        _root = root;
        References = references;
    }

    public string Text { get; }

    /// <summary>Formülde geçen ölçü Id'leri.</summary>
    public IReadOnlySet<int> References { get; }

    /// <exception cref="FormatException">Formül geçersizse; mesaj Türkçe ve konumludur.</exception>
    public static MeasureExpression Parse(string text) => Parse(text, resolveName: null);

    /// <summary>
    /// Editörden gelen formül: ölçülere adlarıyla da başvurulabilir,
    /// <c>BÖL([Ödenen hasar] + [Muallak hasar]; [Kazanılmış prim])</c>.
    /// <paramref name="resolveName"/> adı ölçü Id'sine çevirir; bulamazsa null döner
    /// ve hata, adın formüldeki konumuyla verilir. Saklamak için <see cref="ToStorage"/>.
    /// </summary>
    /// <exception cref="FormatException">Formül geçersizse ya da ad bilinmiyorsa.</exception>
    public static MeasureExpression Parse(string text, Func<string, int?>? resolveName)
    {
        var parser = new Parser(text, resolveName);
        var root = parser.ParseAll();
        return new MeasureExpression(text, root, parser.References);
    }

    /// <summary>Saklanan biçim: ölçülere Id ile ({ölçü:N}), sayılar ondalık noktayla.</summary>
    public string ToStorage() => _root.Storage(parentPrecedence: 0);

    /// <param name="resolve">Ölçü Id'sinin değeri; boş olabilir.</param>
    public decimal? Evaluate(Func<int, decimal?> resolve)
    {
        try
        {
            return _root.Evaluate(resolve);
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    /// <summary>Formülü ölçü adlarıyla yazar (ör. Tanımlar sayfası ve "Nasıl hesaplandı").</summary>
    public string ToDisplay(Func<int, string> nameOf) => _root.Display(nameOf, parentPrecedence: 0);

    /// <summary>
    /// Formülü Excel formülüne çevirir (başında "=" olmadan, İngilizce sözdizimiyle).
    /// <paramref name="cellOf"/> ölçünün bulunduğu hücre adresidir. Sıfıra bölme ve
    /// boş değer Excel'de hata verir; çağıran taraf IFERROR(…,"") ile sarar ki
    /// sonuç ekrandaki gibi boş kalsın.
    /// </summary>
    public string ToExcel(Func<int, string> cellOf) => _root.Excel(cellOf, parentPrecedence: 0);

    private abstract record Node
    {
        public abstract decimal? Evaluate(Func<int, decimal?> resolve);
        public abstract string Display(Func<int, string> nameOf, int parentPrecedence);
        public abstract string Excel(Func<int, string> cellOf, int parentPrecedence);
        public abstract string Storage(int parentPrecedence);
    }

    private sealed record Number(decimal Value) : Node
    {
        public override decimal? Evaluate(Func<int, decimal?> resolve) => Value;
        public override string Display(Func<int, string> nameOf, int parentPrecedence) =>
            Value.ToString(CultureInfo.GetCultureInfo("tr-TR"));
        public override string Excel(Func<int, string> cellOf, int parentPrecedence) =>
            Value.ToString(CultureInfo.InvariantCulture);
        public override string Storage(int parentPrecedence) => Value.ToString(CultureInfo.InvariantCulture);
    }

    private sealed record Reference(int MeasureId) : Node
    {
        public override decimal? Evaluate(Func<int, decimal?> resolve) => resolve(MeasureId);
        public override string Display(Func<int, string> nameOf, int parentPrecedence) => $"[{nameOf(MeasureId)}]";
        public override string Excel(Func<int, string> cellOf, int parentPrecedence) => cellOf(MeasureId);
        public override string Storage(int parentPrecedence) => $"{{ölçü:{MeasureId}}}";
    }

    private sealed record Negate(Node Operand) : Node
    {
        public override decimal? Evaluate(Func<int, decimal?> resolve) => -Operand.Evaluate(resolve);
        public override string Display(Func<int, string> nameOf, int parentPrecedence) =>
            "-" + Operand.Display(nameOf, parentPrecedence: 3);
        public override string Excel(Func<int, string> cellOf, int parentPrecedence) =>
            "-" + Operand.Excel(cellOf, parentPrecedence: 3);
        public override string Storage(int parentPrecedence) => "-" + Operand.Storage(parentPrecedence: 3);
    }

    private sealed record Binary(char Operator, Node Left, Node Right) : Node
    {
        private int Precedence => Operator is '+' or '-' ? 1 : 2;

        public override decimal? Evaluate(Func<int, decimal?> resolve)
        {
            var left = Left.Evaluate(resolve);
            var right = Right.Evaluate(resolve);
            if (left is null || right is null)
                return null;

            return Operator switch
            {
                '+' => left + right,
                '-' => left - right,
                '*' => left * right,
                '/' => right == 0 ? null : left / right,
                _ => throw new InvalidOperationException(),
            };
        }

        public override string Display(Func<int, string> nameOf, int parentPrecedence)
        {
            // Sağ tarafta aynı öncelik parantez ister: a - (b - c), a / (b * c).
            var text = $"{Left.Display(nameOf, Precedence)} {Operator} {Right.Display(nameOf, Precedence + 1)}";
            return Precedence < parentPrecedence ? $"({text})" : text;
        }

        public override string Excel(Func<int, string> cellOf, int parentPrecedence)
        {
            var text = $"{Left.Excel(cellOf, Precedence)}{Operator}{Right.Excel(cellOf, Precedence + 1)}";
            return Precedence < parentPrecedence ? $"({text})" : text;
        }

        public override string Storage(int parentPrecedence)
        {
            var text = $"{Left.Storage(Precedence)} {Operator} {Right.Storage(Precedence + 1)}";
            return Precedence < parentPrecedence ? $"({text})" : text;
        }
    }

    private sealed record Divide(Node Numerator, Node Denominator) : Node
    {
        public override decimal? Evaluate(Func<int, decimal?> resolve)
        {
            var numerator = Numerator.Evaluate(resolve);
            var denominator = Denominator.Evaluate(resolve);
            return numerator is null || denominator is null || denominator == 0 ? null : numerator / denominator;
        }

        public override string Display(Func<int, string> nameOf, int parentPrecedence) =>
            $"BÖL({Numerator.Display(nameOf, 0)}; {Denominator.Display(nameOf, 0)})";

        // Her zaman parantezli: BÖL tek bir değerdir, çevresindeki işlemle karışmamalı.
        public override string Excel(Func<int, string> cellOf, int parentPrecedence) =>
            $"({Numerator.Excel(cellOf, 2)}/{Denominator.Excel(cellOf, 3)})";

        public override string Storage(int parentPrecedence) =>
            $"BÖL({Numerator.Storage(0)}; {Denominator.Storage(0)})";
    }

    private sealed class Parser(string text, Func<string, int?>? resolveName)
    {
        private const string ReferencePrefix = "{ölçü:";
        private int _pos;

        public HashSet<int> References { get; } = new();

        public Node ParseAll()
        {
            var node = ParseSum();
            SkipSpaces();
            if (_pos < text.Length)
                throw Error($"beklenmeyen '{text[_pos]}'");
            return node;
        }

        private Node ParseSum()
        {
            var node = ParseProduct();
            while (TryConsume('+', '-') is { } op)
                node = new Binary(op, node, ParseProduct());
            return node;
        }

        private Node ParseProduct()
        {
            var node = ParseUnary();
            while (TryConsume('*', '/') is { } op)
                node = new Binary(op, node, ParseUnary());
            return node;
        }

        private Node ParseUnary()
        {
            if (TryConsume('-') is not null)
                return new Negate(ParseUnary());
            if (TryConsume('+') is not null)
                return ParseUnary();
            return ParsePrimary();
        }

        private Node ParsePrimary()
        {
            SkipSpaces();
            if (_pos >= text.Length)
                throw Error("formül eksik bitiyor");

            var c = text[_pos];

            if (c == '(')
            {
                _pos++;
                var inner = ParseSum();
                Expect(')');
                return inner;
            }

            if (text.AsSpan(_pos).StartsWith(ReferencePrefix, StringComparison.OrdinalIgnoreCase))
                return ParseReference();

            if (c == '[' && resolveName is not null)
                return ParseNamedReference();

            if (char.IsDigit(c))
                return ParseNumber();

            if (char.IsLetter(c))
                return ParseFunction();

            throw Error($"beklenmeyen '{c}'");
        }

        private Node ParseReference()
        {
            var start = _pos;
            _pos += ReferencePrefix.Length;
            var digitsStart = _pos;
            while (_pos < text.Length && char.IsDigit(text[_pos]))
                _pos++;

            if (_pos == digitsStart || _pos >= text.Length || text[_pos] != '}'
                || !int.TryParse(text.AsSpan(digitsStart, _pos - digitsStart), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                _pos = start;
                throw Error("ölçü başvurusu {ölçü:N} biçiminde olmalı");
            }

            _pos++;
            References.Add(id);
            return new Reference(id);
        }

        /// <summary>[Ölçü adı]: ad, editörün verdiği çözücüyle Id'ye çevrilir.</summary>
        private Node ParseNamedReference()
        {
            var start = _pos;
            var close = text.IndexOf(']', _pos + 1);
            if (close < 0)
                throw ErrorAt(start, "ölçü adı ']' ile kapanmalı");

            var name = text[(start + 1)..close].Trim();
            if (name.Length == 0)
                throw ErrorAt(start, "köşeli parantez içinde ölçü adı olmalı");

            if (resolveName!(name) is not { } id)
                throw ErrorAt(start, $"'{name}' adında bir ölçü yok");

            _pos = close + 1;
            References.Add(id);
            return new Reference(id);
        }

        private Node ParseNumber()
        {
            var sb = new StringBuilder();
            while (_pos < text.Length && (char.IsDigit(text[_pos]) || text[_pos] is '.' or ','))
            {
                var c = text[_pos++];
                sb.Append(c == ',' ? '.' : c);
            }

            if (!decimal.TryParse(sb.ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
                throw Error($"geçersiz sayı '{sb}'");

            return new Number(value);
        }

        private Node ParseFunction()
        {
            var start = _pos;
            while (_pos < text.Length && char.IsLetter(text[_pos]))
                _pos++;
            var name = text[start.._pos].ToUpper(CultureInfo.GetCultureInfo("tr-TR"));

            Expect('(');
            var arguments = new List<Node> { ParseSum() };
            while (TryConsume(';') is not null)
                arguments.Add(ParseSum());
            Expect(')');

            return name switch
            {
                "BÖL" when arguments.Count == 2 => new Divide(arguments[0], arguments[1]),
                "BÖL" => throw ErrorAt(start, "BÖL iki değer alır: BÖL(pay; payda)"),
                _ => throw ErrorAt(start, $"bilinmeyen işlev '{name}'"),
            };
        }

        private char? TryConsume(params char[] options)
        {
            SkipSpaces();
            if (_pos < text.Length && Array.IndexOf(options, text[_pos]) >= 0)
                return text[_pos++];
            return null;
        }

        private void Expect(char c)
        {
            if (TryConsume(c) is null)
                throw Error($"'{c}' bekleniyor");
        }

        private void SkipSpaces()
        {
            while (_pos < text.Length && char.IsWhiteSpace(text[_pos]))
                _pos++;
        }

        private FormatException Error(string message) => ErrorAt(_pos, message);

        private static FormatException ErrorAt(int position, string message) =>
            new($"Formül hatası ({position + 1}. karakter): {message}.");
    }
}
