using System.ComponentModel;
using ContatoBrasil.Fakes;

namespace ContatoBrasil.Api.Tools;

public sealed class TecnicoTools(InMemoryCrm crm, InMemoryOss oss)
{
    [Description("Executa um diagnóstico de conexão para o cliente e retorna status, sinal em dB e último incidente.")]
    public DiagnosticoDto DiagnosticarConexao(
        [Description("CPF do cliente, 11 dígitos.")] string cpf)
    {
        var d = crm.DiagnosticarConexao(cpf);
        return new DiagnosticoDto(
            Cpf: d.Cpf,
            Status: d.Status,
            SinalDb: d.SinalDb,
            UltimoIncidente: d.UltimoIncidente?.ToString("yyyy-MM-ddTHH:mm:ssZ"));
    }

    [Description("Agenda visita técnica. Retorna o protocolo OSS e a janela de atendimento.")]
    public AgendamentoDto AgendarTecnico(
        [Description("CPF do cliente, 11 dígitos.")] string cpf,
        [Description("Data desejada (ISO 8601, ex: 2026-04-30).")] DateTime data,
        [Description("Turno desejado: 'manhã' ou 'tarde'.")] string turno)
    {
        var agenda = crm.AgendarTecnico(cpf, data, turno);
        // Abre protocolo no OSS espelhado.
        var proto = oss.AbrirProtocolo(cpf, "agendamento-tecnico");
        return new AgendamentoDto(
            Protocolo: proto.Protocolo,
            Janela: agenda.DataJanela.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            Turno: agenda.Turno);
    }
}

public sealed record DiagnosticoDto(string Cpf, string Status, double SinalDb, string? UltimoIncidente);
public sealed record AgendamentoDto(string Protocolo, string Janela, string Turno);
