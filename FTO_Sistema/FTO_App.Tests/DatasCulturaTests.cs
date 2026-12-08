using System.Globalization;
using System.Threading;
using System.Windows.Controls;
using FTO_App.Services;

namespace FTO_App.Tests;

/// <summary>
/// Data digitada 08/12/2026 aparecia na nota como 12/08/2026. O app não definia a própria cultura
/// e herdava o formato regional do Windows: numa máquina em formato americano (mês/dia) o
/// DatePicker lia "08/12/2026" como 12 de agosto. Estes testes simulam exatamente essa máquina.
/// </summary>
public class DatasCulturaTests
{
    private static readonly CultureInfo EnUs = new("en-US");

    /// <summary>Roda numa thread própria (STA, exigida pelos controles WPF) que começa em en-US.</summary>
    private static void EmMaquinaAmericana(Action acao)
    {
        Exception? erro = null;
        var thread = new Thread(() =>
        {
            Thread.CurrentThread.CurrentCulture = EnUs;
            Thread.CurrentThread.CurrentUICulture = EnUs;
            try { acao(); }
            catch (Exception ex) { erro = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (erro != null) throw new Xunit.Sdk.XunitException(erro.ToString());
    }

    /// <summary>
    /// Controle: prova que o cenário reproduz o bug. Sem a cultura do app, a mesma máquina lê
    /// 08/12/2026 como 12 de agosto — se este teste parar de dar agosto, o teste de baixo deixou
    /// de provar alguma coisa.
    /// </summary>
    [Fact]
    public void DatePicker_EmMaquinaAmericana_SemCulturaDoApp_TrocaDiaEMes()
    {
        EmMaquinaAmericana(() =>
        {
            var dp = new DatePicker { Text = "08/12/2026" };

            Assert.Equal(new DateTime(2026, 8, 12), dp.SelectedDate);
        });
    }

    [Fact]
    public void DatePicker_EmMaquinaAmericana_ComCulturaDoApp_LeDiaAntesDoMes()
    {
        EmMaquinaAmericana(() =>
        {
            CulturaApp.Aplicar();

            var dp = new DatePicker { Text = "08/12/2026" };

            Assert.Equal(new DateTime(2026, 12, 8), dp.SelectedDate);
        });
    }

    [Fact]
    public void CulturaApp_ForcaPtBrMesmoComWindowsEmIngles()
    {
        EmMaquinaAmericana(() =>
        {
            CulturaApp.Aplicar();

            Assert.Equal("pt-BR", CultureInfo.CurrentCulture.Name);
            Assert.Equal("dd/MM/yyyy", CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern);
            Assert.Equal("08/12/2026", new DateTime(2026, 12, 8).ToString("d"));
            // Threads novas (async, Task.Run) também nascem em pt-BR.
            Assert.Equal("pt-BR", CultureInfo.DefaultThreadCurrentCulture?.Name);
        });
    }

    [Theory]
    [InlineData("08/12/2026", 2026, 12, 8, 0, 0)]
    [InlineData("8/12/2026", 2026, 12, 8, 0, 0)]
    [InlineData("08/12/2026 14:30", 2026, 12, 8, 14, 30)]
    [InlineData("08/12/2026 14:30:00", 2026, 12, 8, 14, 30)]
    [InlineData("2026-12-08", 2026, 12, 8, 0, 0)]
    [InlineData("2026-12-08 14:30:00", 2026, 12, 8, 14, 30)]
    [InlineData("2026-12-08 14:30:00.123456", 2026, 12, 8, 14, 30)]
    [InlineData("2026-12-08T14:30:00", 2026, 12, 8, 14, 30)]
    [InlineData("2026-12-08T14:30:00-03:00", 2026, 12, 8, 14, 30)]
    public void LerData_TextoBrasileiroOuIso_IndependeDaCulturaDaMaquina(
        string texto, int ano, int mes, int dia, int hora, int minuto)
    {
        EmMaquinaAmericana(() =>
        {
            Assert.True(CulturaApp.TentarLerData(texto, out var data), $"não leu \"{texto}\"");
            var ateMinuto = new DateTime(data.Year, data.Month, data.Day, data.Hour, data.Minute, 0);
            Assert.Equal(new DateTime(ano, mes, dia, hora, minuto, 0), ateMinuto);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("não é data")]
    [InlineData("31/02/2026")]
    public void LerData_TextoInvalido_NaoInventaData(string? texto)
    {
        Assert.False(CulturaApp.TentarLerData(texto, out _));
    }
}
