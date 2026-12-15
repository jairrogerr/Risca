using System;
using System.Collections.Generic;
using System.Linq;

namespace Risca
{
    // Regras das tarefas que se repetem em certos dias da semana.
    // Os dias são guardados como números: 0 = domingo, 1 = segunda ... 6 = sábado.
    public static class Repeticao
    {
        public static readonly int[] TodoDia = { 0, 1, 2, 3, 4, 5, 6 };
        public static readonly int[] DiasUteis = { 1, 2, 3, 4, 5 };
        static readonly int[] FinsDeSemana = { 0, 6 };

        // Deixa a lista de dias limpa: só valores de 0 a 6, sem repetir e em ordem.
        // Uma lista vazia vira null (a tarefa não se repete).
        public static int[] Normalizar(IEnumerable<int> dias)
        {
            if (dias == null) return null;
            var limpos = dias.Where(d => d >= 0 && d <= 6).Distinct().OrderBy(d => d).ToArray();
            return limpos.Length == 0 ? null : limpos;
        }

        public static bool Cai(int[] dias, DateTime data)
        {
            return Array.IndexOf(dias, (int)data.DayOfWeek) >= 0;
        }

        // Primeiro dia de repetição a partir de "inicio" (o próprio dia conta).
        public static DateTime Proxima(int[] dias, DateTime inicio)
        {
            DateTime dia = inicio.Date;
            for (int i = 0; i < 7; i++, dia = dia.AddDays(1))
            {
                if (Cai(dias, dia)) return dia;
            }
            return inicio.Date; // só aconteceria com uma lista vazia
        }

        public static bool Igual(int[] a, int[] b)
        {
            return a != null && b != null && a.SequenceEqual(b);
        }

        // "Todo dia", "Dias úteis", "Fins de semana" ou "seg, qua, sex" (a semana começando na segunda).
        public static string Descrever(int[] dias)
        {
            if (Igual(dias, TodoDia)) return "Todo dia";
            if (Igual(dias, DiasUteis)) return "Dias úteis";
            if (Igual(dias, FinsDeSemana)) return "Fins de semana";
            return string.Join(", ", dias.OrderBy(d => d == 0 ? 7 : d).Select(Datas.NomeCurto));
        }
    }
}
