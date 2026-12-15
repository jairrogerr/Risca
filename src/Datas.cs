using System;

namespace Risca
{
    // Nomes de dias e meses em português escritos aqui mesmo, sem depender dos
    // dados de idioma do sistema (no Linux eles nem sempre estão instalados).
    public static class Datas
    {
        static readonly string[] Meses =
        {
            "janeiro", "fevereiro", "março", "abril", "maio", "junho",
            "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"
        };

        static readonly string[] Dias =
        {
            "domingo", "segunda-feira", "terça-feira", "quarta-feira",
            "quinta-feira", "sexta-feira", "sábado"
        };

        static readonly string[] DiasCurtos = { "dom", "seg", "ter", "qua", "qui", "sex", "sáb" };

        // "Sexta-feira, 4 de dezembro"
        public static string Extenso(DateTime data)
        {
            return Maiuscula(Dias[(int)data.DayOfWeek]) + ", " + data.Day + " de " + Meses[data.Month - 1];
        }

        // "Dezembro de 2026"
        public static string MesAno(DateTime data)
        {
            return Maiuscula(Meses[data.Month - 1]) + " de " + data.Year;
        }

        // "sex, 04/12"
        public static string DiaCurto(DateTime data)
        {
            return DiasCurtos[(int)data.DayOfWeek] + ", " + DiaMes(data);
        }

        // "segunda-feira" (0 = domingo ... 6 = sábado)
        public static string NomeDoDia(int dia)
        {
            return Dias[dia];
        }

        // "seg" (0 = domingo ... 6 = sábado)
        public static string NomeCurto(int dia)
        {
            return DiasCurtos[dia];
        }

        // "04/12"
        public static string DiaMes(DateTime data)
        {
            return data.Day.ToString("00") + "/" + data.Month.ToString("00");
        }

        // "04/12" neste ano, "04/12/2027" em outro ano
        public static string Curta(DateTime data)
        {
            return data.Year == DateTime.Today.Year ? DiaMes(data) : DiaMes(data) + "/" + data.Year;
        }

        static string Maiuscula(string texto)
        {
            return char.ToUpperInvariant(texto[0]) + texto.Substring(1);
        }
    }
}
