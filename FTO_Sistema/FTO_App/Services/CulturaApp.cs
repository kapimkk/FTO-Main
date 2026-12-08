using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

namespace FTO_App.Services
{
    /// <summary>
    /// Cultura fixa do sistema: português do Brasil, em qualquer máquina.
    ///
    /// Antes o app herdava o formato regional do Windows. Numa máquina configurada em formato
    /// americano (mês/dia), o DatePicker lia "08/12/2026" como 12 de agosto — e a nota saía com
    /// 12/08/2026. Pior na NFS-e: a competência vai para a SEFIN, então a nota era autorizada com
    /// o mês errado. Um sistema fiscal brasileiro não pode depender do formato regional de quem usa.
    /// </summary>
    public static class CulturaApp
    {
        /// <summary>
        /// pt-BR SEM as personalizações do usuário (<c>useUserOverride: false</c>): se alguém
        /// trocou o formato de data curta do Windows, o sistema continua em dd/MM/yyyy.
        /// </summary>
        public static CultureInfo PtBr { get; } = CultureInfo.ReadOnly(new CultureInfo("pt-BR", useUserOverride: false));

        private static readonly object Trava = new();
        private static bool _idiomaWpfAplicado;

        private static readonly string[] FormatosIso =
        {
            "yyyy-MM-dd",
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm:ss.FFFFFFF",
            "yyyy-MM-ddTHH:mm",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFF"
        };

        private static readonly string[] FormatosIsoComFuso =
        {
            "yyyy-MM-ddTHH:mm:sszzz",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFFzzz",
            "yyyy-MM-ddTHH:mm:ssZ",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFFZ"
        };

        private static readonly string[] FormatosBrasileiros =
        {
            "dd/MM/yyyy", "d/M/yyyy",
            "dd/MM/yyyy HH:mm", "d/M/yyyy HH:mm",
            "dd/MM/yyyy HH:mm:ss", "d/M/yyyy HH:mm:ss"
        };

        /// <summary>
        /// Fixa pt-BR na thread atual, nas threads novas (async/Task.Run) e no idioma padrão dos
        /// elementos WPF (formatação de bindings). Chamar no início do <c>App.OnStartup</c>,
        /// antes de criar qualquer janela.
        /// </summary>
        public static void Aplicar()
        {
            CultureInfo.DefaultThreadCurrentCulture = PtBr;
            CultureInfo.DefaultThreadCurrentUICulture = PtBr;
            Thread.CurrentThread.CurrentCulture = PtBr;
            Thread.CurrentThread.CurrentUICulture = PtBr;

            lock (Trava)
            {
                if (_idiomaWpfAplicado) return;
                _idiomaWpfAplicado = true;

                // O WPF ignora a cultura do Windows e usa en-US como idioma padrão dos elementos —
                // é o que vale para StringFormat e conversores de binding.
                try
                {
                    FrameworkElement.LanguageProperty.OverrideMetadata(
                        typeof(FrameworkElement),
                        new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(PtBr.IetfLanguageTag)));
                }
                catch (ArgumentException)
                {
                    // Metadados já fixados (algum elemento foi criado antes): a cultura das
                    // threads, que é o que o DatePicker usa, já está aplicada acima.
                }
            }
        }

        /// <summary>
        /// Lê data em texto aceitando só formatos sem ambiguidade: ISO (yyyy-MM-dd, com ou sem hora
        /// e fuso) ou brasileiro (dd/MM/yyyy). Nunca usa a cultura invariante para texto livre — ela
        /// é americana (MM/dd/yyyy) e lia "08/12/2026" como 12 de agosto.
        /// </summary>
        public static bool TentarLerData(string? texto, out DateTime data)
        {
            data = default;
            string s = (texto ?? "").Trim();
            if (s.Length == 0) return false;

            if (DateTime.TryParseExact(s, FormatosIso, CultureInfo.InvariantCulture, DateTimeStyles.None, out data))
                return true;

            // Com fuso: mantém a hora do relógio como foi escrita (14:30-03:00 → 14:30).
            if (DateTimeOffset.TryParseExact(s, FormatosIsoComFuso, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var comFuso))
            {
                data = comFuso.DateTime;
                return true;
            }

            return DateTime.TryParseExact(s, FormatosBrasileiros, PtBr, DateTimeStyles.None, out data);
        }

        /// <summary>Atalho para quem precisa de nulo em vez de bool.</summary>
        public static DateTime? LerDataOuNulo(string? texto) =>
            TentarLerData(texto, out var data) ? data : null;
    }
}
