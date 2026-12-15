using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Risca
{
    [DataContract]
    public class Tarefa
    {
        [DataMember(Order = 1)] public string Id { get; set; }
        [DataMember(Order = 2)] public string Texto { get; set; }
        [DataMember(Order = 3)] public DateTime? Prazo { get; set; }
        [DataMember(Order = 4)] public DateTime CriadaEm { get; set; }
        [DataMember(Order = 5)] public DateTime? ConcluidaEm { get; set; }

        // Dias da semana em que a tarefa se repete (0 = domingo ... 6 = sábado).
        // Numa tarefa que se repete, o Prazo é sempre o próximo dia em que ela deve ser feita.
        [DataMember(Order = 6, EmitDefaultValue = false)] public int[] Repete { get; set; }

        // Numa tarefa riscada que saiu de uma que se repete: o Id da tarefa de origem.
        [DataMember(Order = 7, EmitDefaultValue = false)] public string RepeticaoDe { get; set; }

        public bool Concluida { get { return ConcluidaEm.HasValue; } }
        public bool Recorrente { get { return Repete != null && Repete.Length > 0; } }
    }

    // Guarda as tarefas num arquivo JSON na pasta do usuário:
    // %APPDATA%\Risca no Windows, ~/.config/Risca no Linux.
    public static class Armazenamento
    {
        public static readonly string Pasta = DefinirPasta();
        public static readonly string Arquivo = Path.Combine(Pasta, "tarefas.json");

        static string DefinirPasta()
        {
            // Permite usar outra pasta (útil para testes) sem mexer nos dados reais.
            string outra = Environment.GetEnvironmentVariable("RISCA_PASTA_DADOS");
            if (!string.IsNullOrEmpty(outra)) return outra;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Risca");
        }

        static DataContractJsonSerializer Serializador()
        {
            var config = new DataContractJsonSerializerSettings();
            config.DateTimeFormat = new DateTimeFormat("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
            return new DataContractJsonSerializer(typeof(List<Tarefa>), config);
        }

        public static List<Tarefa> Carregar()
        {
            if (!File.Exists(Arquivo)) return new List<Tarefa>();
            using (var fluxo = File.OpenRead(Arquivo))
            {
                if (fluxo.Length == 0) return new List<Tarefa>();
                var lista = Serializador().ReadObject(fluxo) as List<Tarefa>;
                return lista ?? new List<Tarefa>();
            }
        }

        public static void Salvar(List<Tarefa> tarefas)
        {
            Directory.CreateDirectory(Pasta);
            // Grava primeiro num arquivo temporário e depois troca,
            // para não perder tudo se o PC desligar no meio da gravação.
            string temporario = Arquivo + ".tmp";
            using (var fluxo = File.Create(temporario))
            {
                Serializador().WriteObject(fluxo, tarefas);
            }
            if (File.Exists(Arquivo)) File.Replace(temporario, Arquivo, null);
            else File.Move(temporario, Arquivo);
        }

        // Se o arquivo estiver danificado, guarda uma cópia dele em vez de apagá-lo.
        public static string GuardarCopiaDanificada()
        {
            string copia = Path.Combine(Pasta, "tarefas.danificado-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            File.Move(Arquivo, copia);
            return copia;
        }
    }
}
