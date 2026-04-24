using System.Collections.Concurrent;
using System.Globalization;

namespace ContatoBrasil.Fakes;

/// <summary>
/// CRM fake usado pela Api (branches 01-03) e depois espelhado dentro do
/// ContatoBrasil.Mcp (branch 04-mcp). Gera 50 clientes pseudo-aleatórios com
/// faturas dos últimos 6 meses e alguns incidentes técnicos.
/// </summary>
public sealed class InMemoryCrm
{
    private static readonly string[] Planos = ["Fibra 300", "Fibra 600", "Fibra Giga", "Móvel 20GB", "Móvel 40GB", "Combo TV+Fibra"];
    private static readonly string[] Nomes =
    [
        "Ana Souza","Bruno Lima","Carla Mendes","Diego Ramos","Elisa Braga",
        "Fábio Torres","Gustavo Peixoto","Helena Rocha","Igor Duarte","Júlia Castro",
        "Karina Silva","Leandro Viana","Marcela Pires","Nicolas Farias","Olívia Barros",
        "Pablo Medeiros","Quésia Dantas","Rodrigo Sales","Sophia Amaral","Thiago Nogueira",
        "Úrsula Moreira","Vitor Cavalcanti","Wesley Prado","Xênia Fontes","Yasmin Teles",
        "Zeca Lopes","Alexandre Costa","Beatriz Fernandes","Caio Andrade","Daniela Ribeiro",
        "Eduardo Xavier","Fernanda Azevedo","Giovanni Reis","Heloísa Correia","Isaac Nunes",
        "Jonas Matos","Kamila Vargas","Lucas Bittencourt","Mariana Perez","Nadia Stein",
        "Otávio Paim","Patrícia Bastos","Quiteria Leal","Ricardo Sá","Simone Alves",
        "Tatiana Monteiro","Ubirajara Pontes","Vanessa Gil","William Garcia","Ximena Ortiz"
    ];

    private readonly ConcurrentDictionary<string, Cliente> _clientes = new();
    private readonly ConcurrentDictionary<string, List<Fatura>> _faturas = new();
    private readonly ConcurrentDictionary<string, List<Incidente>> _incidentes = new();
    private readonly ConcurrentDictionary<string, decimal> _descontosAplicados = new();
    private readonly ConcurrentDictionary<string, ResultadoCancelamento> _cancelamentos = new();
    private readonly Random _random;

    public InMemoryCrm(int seed = 42)
    {
        _random = new Random(seed);
        Seed();
    }

    private void Seed()
    {
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        for (int i = 0; i < Nomes.Length; i++)
        {
            string cpf = (10000000000L + i * 137L).ToString(CultureInfo.InvariantCulture).PadLeft(11, '0');
            string nome = Nomes[i];
            string plano = Planos[_random.Next(Planos.Length)];
            decimal mensalidade = 79.90m + _random.Next(0, 20) * 10m;

            _clientes[cpf] = new Cliente(cpf, nome, plano, mensalidade);

            var faturas = new List<Fatura>(6);
            for (int m = 5; m >= 0; m--)
            {
                var referencia = hoje.AddMonths(-m);
                var vencimento = new DateOnly(referencia.Year, referencia.Month, 10);
                var status = m switch
                {
                    0 => StatusFatura.EmAberto,
                    1 when _random.Next(0, 4) == 0 => StatusFatura.Atrasada,
                    _ => StatusFatura.Paga
                };
                faturas.Add(new Fatura(
                    Cpf: cpf,
                    MesReferencia: referencia.Month,
                    AnoReferencia: referencia.Year,
                    Valor: mensalidade + _random.Next(0, 5) * 3m,
                    Vencimento: vencimento,
                    Status: status,
                    LinkBoleto: $"https://contatobrasil.example/boletos/{cpf}/{referencia:yyyy-MM}"));
            }
            _faturas[cpf] = faturas;

            if (_random.Next(0, 3) != 0)
            {
                var qtd = _random.Next(1, 3);
                var incs = new List<Incidente>(qtd);
                for (int k = 0; k < qtd; k++)
                {
                    incs.Add(new Incidente(
                        Cpf: cpf,
                        Abertura: DateTime.UtcNow.AddDays(-_random.Next(1, 45)),
                        Descricao: _random.Next(0, 2) == 0 ? "Sinal fraco / oscilação" : "Indisponibilidade regional",
                        Status: _random.Next(0, 3) == 0 ? "Em andamento" : "Resolvido"));
                }
                _incidentes[cpf] = incs;
            }
        }
    }

    public IReadOnlyCollection<Cliente> Todos() => _clientes.Values.ToList();

    public Cliente? BuscarCliente(string cpf) => _clientes.TryGetValue(cpf, out var c) ? c : null;

    public Fatura? ConsultarFatura(string cpf, int? mesReferencia = null)
    {
        if (!_faturas.TryGetValue(cpf, out var faturas)) return null;
        if (mesReferencia is null) return faturas.LastOrDefault();
        return faturas.FirstOrDefault(f => f.MesReferencia == mesReferencia);
    }

    public Fatura? EmitirSegundaVia(string cpf, int mesReferencia)
    {
        var fatura = ConsultarFatura(cpf, mesReferencia);
        if (fatura is null) return null;
        var novoVencimento = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3);
        return fatura with
        {
            Vencimento = novoVencimento,
            LinkBoleto = $"https://contatobrasil.example/boletos/{cpf}/{fatura.AnoReferencia:0000}-{fatura.MesReferencia:00}?reissue=1"
        };
    }

    public DiagnosticoConexao DiagnosticarConexao(string cpf)
    {
        var ultimo = _incidentes.TryGetValue(cpf, out var incs)
            ? incs.OrderByDescending(i => i.Abertura).FirstOrDefault()?.Abertura
            : null;

        var sinal = -40.0 - _random.NextDouble() * 20.0;
        var status = sinal < -55 ? "Degradado" : "OK";
        return new DiagnosticoConexao(cpf, status, Math.Round(sinal, 1), ultimo);
    }

    public AgendamentoTecnico AgendarTecnico(string cpf, DateTime data, string turno)
    {
        var protocolo = $"OS-{_random.Next(1_000_000, 9_999_999)}";
        return new AgendamentoTecnico(protocolo, data.Date.AddHours(turno.Equals("manhã", StringComparison.OrdinalIgnoreCase) ? 9 : 14), turno);
    }

    public IReadOnlyList<OfertaRetencao> SimularRetencao(string cpf)
    {
        return
        [
            new OfertaRetencao("RET20", "20% por 6 meses", 20m, 6),
            new OfertaRetencao("UP-FIBRA", "Upgrade gratuito por 3 meses", 0m, 3),
            new OfertaRetencao("RET30-12", "30% por 12 meses (requer aprovação)", 30m, 12)
        ];
    }

    public ResultadoDesconto AplicarDesconto(string cpf, string codigoOferta)
    {
        var cliente = BuscarCliente(cpf) ?? throw new InvalidOperationException($"Cliente {cpf} não encontrado.");
        var perc = codigoOferta switch
        {
            "RET20" => 20m,
            "RET30-12" => 30m,
            _ => 10m
        };
        var nova = Math.Round(cliente.MensalidadeBase * (1 - perc / 100m), 2);
        _descontosAplicados[cpf] = perc;
        return new ResultadoDesconto(cpf, codigoOferta, nova, DateOnly.FromDateTime(DateTime.UtcNow));
    }

    public ResultadoCancelamento CancelarContrato(string cpf, string motivo)
    {
        var protocolo = $"CANC-{_random.Next(1_000_000, 9_999_999)}";
        var resultado = new ResultadoCancelamento(cpf, protocolo, motivo, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30));
        _cancelamentos[cpf] = resultado;
        return resultado;
    }

    public bool EstaCancelado(string cpf) => _cancelamentos.ContainsKey(cpf);
}
