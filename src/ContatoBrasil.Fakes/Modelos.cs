namespace ContatoBrasil.Fakes;

public sealed record Cliente(
    string Cpf,
    string Nome,
    string Plano,
    decimal MensalidadeBase);

public sealed record Fatura(
    string Cpf,
    int MesReferencia,
    int AnoReferencia,
    decimal Valor,
    DateOnly Vencimento,
    StatusFatura Status,
    string LinkBoleto);

public enum StatusFatura { EmAberto, Paga, Atrasada, Renegociada }

public sealed record Incidente(
    string Cpf,
    DateTime Abertura,
    string Descricao,
    string Status);

public sealed record DiagnosticoConexao(
    string Cpf,
    string Status,
    double SinalDb,
    DateTime? UltimoIncidente);

public sealed record AgendamentoTecnico(
    string Protocolo,
    DateTime DataJanela,
    string Turno);

public sealed record OfertaRetencao(
    string CodigoOferta,
    string Descricao,
    decimal PercentualDesconto,
    int DuracaoMeses);

public sealed record ResultadoDesconto(
    string Cpf,
    string CodigoOferta,
    decimal NovaMensalidade,
    DateOnly VigenciaInicio);

public sealed record ResultadoCancelamento(
    string Cpf,
    string Protocolo,
    string Motivo,
    DateOnly DataEfetiva);

public sealed record ProtocoloOss(
    string Protocolo,
    string Cpf,
    DateTime Abertura,
    string Status,
    string Categoria);
