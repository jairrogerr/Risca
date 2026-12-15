using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Risca
{
    public class JanelaPrincipal : Window
    {
        // Desenhos dos ícones (no lugar da fonte de ícones do Windows, que não existe no Linux).
        const string IconeCalendario = "M 1.5,3.5 H 12.5 V 12.5 H 1.5 Z M 1.5,6.5 H 12.5 M 4.5,1.5 V 4.5 M 9.5,1.5 V 4.5";
        const string IconeSetaEsquerda = "M 4,0 L 0,4 L 4,8";
        const string IconeSetaDireita = "M 0,0 L 4,4 L 0,8";
        const string IconeRepetir = "M 12,7 A 5,5 0 1 1 10.5,3.5 M 7.8,3.5 H 10.5 V 0.8";

        readonly IBrush corTexto = Tema.Texto;
        readonly IBrush corSuave = Tema.TextoSuave;
        readonly IBrush corApagado = Tema.TextoApagado;

        List<Tarefa> tarefas;
        string avisoAoAbrir;

        Panel camada;
        Grid conteudo;

        TextBlock subtitulo;
        Border barraEntrada;
        TextBox campoTexto;
        TextBlock dicaTexto;

        Button botaoPrazo;
        Path iconePrazo;
        TextBlock rotuloPrazo;
        Popup popupPrazo;
        DateTime? prazoEscolhido;
        DateTime mesVisivel;
        DateTime fechouPopupEm;
        TextBlock tituloMes;
        UniformGrid gradeDias;

        // Dias da semana marcados no seletor de repetição (índice 0 = domingo).
        readonly bool[] diasEscolhidos = new bool[7];
        Button botaoTodoDia;
        Button botaoDiasUteis;
        readonly Button[] botoesDiaDaSemana = new Button[7];

        StackPanel listaPendentes;
        StackPanel listaRiscadas;
        ToggleButton alternadorRiscadas;
        Control areaRiscadas;
        StackPanel listaRepetem;
        ToggleButton alternadorRepetem;
        Control areaRepetem;

        public JanelaPrincipal()
        {
            Title = "Risca";
            Width = 460;
            Height = 640;
            MinWidth = 360;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Tema.Fundo;
            Foreground = corTexto;
            FontSize = 14;
            try
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Risca/recursos/icone.png")));
            }
            catch (Exception) { }

            CarregarTarefas();
            conteudo = MontarInterface();
            camada = new Panel();
            camada.Children.Add(conteudo);
            Content = camada;
            Atualizar();

            UsarBarraDeTituloEscura();

            Opened += async delegate
            {
                campoTexto.Focus();
                if (avisoAoAbrir != null)
                {
                    string aviso = avisoAoAbrir;
                    avisoAoAbrir = null;
                    await Dialogo.Avisar(camada, conteudo, aviso);
                }
            };

            // Esc fecha o calendário de prazo.
            AddHandler(KeyDownEvent, delegate (object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && popupPrazo.IsOpen)
                {
                    popupPrazo.IsOpen = false;
                    campoTexto.Focus();
                    e.Handled = true;
                }
            }, RoutingStrategies.Tunnel);

            // Se o app ficar aberto de um dia para o outro, "Hoje"/"Amanhã" se atualizam sozinhos.
            var dia = DateTime.Today;
            var relogio = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            relogio.Tick += delegate
            {
                if (DateTime.Today != dia)
                {
                    dia = DateTime.Today;
                    Atualizar();
                    AtualizarBotaoPrazo();
                }
            };
            relogio.Start();
        }

        // Chamado quando alguém tenta abrir o Risca de novo: traz esta janela para a frente.
        public void TrazerParaFrente()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Show();
            Activate();
        }

        // ---------- Montagem da tela ----------

        Grid MontarInterface()
        {
            var raiz = new Grid { Margin = new Thickness(20, 18, 20, 14) };
            raiz.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            raiz.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            raiz.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
            raiz.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            // Cabeçalho: nome + data de hoje
            var cabecalho = new StackPanel { Margin = new Thickness(2, 0, 0, 16) };
            cabecalho.Children.Add(new TextBlock { Text = "Risca", FontSize = 24, FontWeight = FontWeight.SemiBold, Foreground = corTexto });
            subtitulo = new TextBlock { Foreground = corSuave, FontSize = 13, Margin = new Thickness(0, 2, 0, 0) };
            cabecalho.Children.Add(subtitulo);
            raiz.Children.Add(cabecalho);

            // Barra de entrada arredondada: texto + prazo + botão
            var entrada = new Grid();
            entrada.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            entrada.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            entrada.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            var caixaTexto = new Grid();
            campoTexto = new TextBox
            {
                Padding = new Thickness(10, 0, 6, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                ContextMenu = MenuDoCampo()
            };
            campoTexto.Classes.Add("entrada");
            dicaTexto = new TextBlock
            {
                Text = "Nova tarefa…",
                Foreground = corApagado,
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            campoTexto.TextChanged += delegate
            {
                dicaTexto.IsVisible = string.IsNullOrEmpty(campoTexto.Text);
            };
            caixaTexto.Children.Add(campoTexto);
            caixaTexto.Children.Add(dicaTexto);
            entrada.Children.Add(caixaTexto);

            botaoPrazo = MontarBotaoPrazo();
            Grid.SetColumn(botaoPrazo, 1);
            entrada.Children.Add(botaoPrazo);

            var adicionar = new Button
            {
                Content = "Adicionar",
                Theme = Tema.Recurso<ControlTheme>("BotaoPrincipal"),
                IsDefault = true, // Enter adiciona a tarefa
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Stretch
            };
            adicionar.Click += delegate { Adicionar(); };
            Grid.SetColumn(adicionar, 2);
            entrada.Children.Add(adicionar);

            barraEntrada = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(4),
                Height = 46,
                Margin = new Thickness(0, 0, 0, 18),
                Child = entrada
            };
            barraEntrada.Classes.Add("barra");
            // Clicar em qualquer ponto vazio da barra leva ao campo de texto.
            barraEntrada.PointerPressed += delegate { campoTexto.Focus(); };
            Grid.SetRow(barraEntrada, 1);
            raiz.Children.Add(barraEntrada);

            popupPrazo = MontarPopupPrazo();
            raiz.Children.Add(popupPrazo);

            // Tarefas pendentes
            listaPendentes = new StackPanel();
            var rolagem = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = listaPendentes,
                Focusable = false
            };
            Grid.SetRow(rolagem, 2);
            raiz.Children.Add(rolagem);

            // Rodapé com as seções "Riscadas" e "Repetem", fechadas por padrão.
            // Só uma fica aberta por vez.
            var rodape = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            var alternadores = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 0, 0, 0) };
            alternadorRiscadas = new ToggleButton { Theme = Tema.Recurso<ControlTheme>("Alternador") };
            alternadorRepetem = new ToggleButton
            {
                Theme = Tema.Recurso<ControlTheme>("Alternador"),
                Margin = new Thickness(4, 0, 0, 0),
                IsVisible = false // só aparece quando existe alguma tarefa que se repete
            };
            ToolTip.SetTip(alternadorRepetem, "Tarefas que voltam sozinhas nos dias escolhidos");
            alternadores.Children.Add(alternadorRiscadas);
            alternadores.Children.Add(alternadorRepetem);

            listaRiscadas = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            areaRiscadas = AreaDoRodape(listaRiscadas);
            listaRepetem = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            areaRepetem = AreaDoRodape(listaRepetem);

            alternadorRiscadas.IsCheckedChanged += delegate
            {
                bool aberta = alternadorRiscadas.IsChecked == true;
                areaRiscadas.IsVisible = aberta;
                if (aberta) alternadorRepetem.IsChecked = false;
            };
            alternadorRepetem.IsCheckedChanged += delegate
            {
                bool aberta = alternadorRepetem.IsChecked == true;
                areaRepetem.IsVisible = aberta;
                if (aberta) alternadorRiscadas.IsChecked = false;
            };
            rodape.Children.Add(new Border { Height = 1, Background = Tema.Borda, Margin = new Thickness(0, 0, 0, 8) });
            rodape.Children.Add(alternadores);
            rodape.Children.Add(areaRiscadas);
            rodape.Children.Add(areaRepetem);
            Grid.SetRow(rodape, 3);
            raiz.Children.Add(rodape);

            return raiz;
        }

        static Control AreaDoRodape(StackPanel lista)
        {
            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 210,
                Content = lista,
                Focusable = false,
                IsVisible = false
            };
        }

        // Menu do botão direito no campo de texto, em português.
        ContextMenu MenuDoCampo()
        {
            var menu = new ContextMenu();
            menu.Items.Add(ItemDeMenu("Recortar", delegate { campoTexto.Cut(); }));
            menu.Items.Add(ItemDeMenu("Copiar", delegate { campoTexto.Copy(); }));
            menu.Items.Add(ItemDeMenu("Colar", delegate { campoTexto.Paste(); }));
            menu.Items.Add(ItemDeMenu("Selecionar tudo", delegate { campoTexto.SelectAll(); }));
            return menu;
        }

        static MenuItem ItemDeMenu(string texto, Action acao)
        {
            var item = new MenuItem { Header = texto };
            item.Click += delegate { acao(); };
            return item;
        }

        // Ícone desenhado com traços que acompanham a cor do texto do botão.
        static Path Icone(string desenho, double margemDireita)
        {
            var icone = new Path
            {
                Data = Geometry.Parse(desenho),
                StrokeThickness = 1.3,
                StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, margemDireita, 0)
            };
            icone.Bind(Shape.StrokeProperty, icone.GetObservable(TextElement.ForegroundProperty));
            return icone;
        }

        // ---------- Seletor de prazo ----------

        Button MontarBotaoPrazo()
        {
            var conteudoBotao = new StackPanel { Orientation = Orientation.Horizontal };
            iconePrazo = Icone(IconeCalendario, 8);
            conteudoBotao.Children.Add(iconePrazo);
            rotuloPrazo = new TextBlock
            {
                Text = "Prazo",
                VerticalAlignment = VerticalAlignment.Center,
                MaxWidth = 120, // repetições longas ("seg, ter, qui, sex") terminam em "…"
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            conteudoBotao.Children.Add(rotuloPrazo);

            var botao = new Button
            {
                Content = conteudoBotao,
                Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                VerticalAlignment = VerticalAlignment.Stretch
            };
            ToolTip.SetTip(botao, DicaPrazoVazio);
            botao.Click += delegate
            {
                // Evita reabrir no mesmo clique que acabou de fechar o calendário.
                if ((DateTime.Now - fechouPopupEm).TotalMilliseconds < 250) return;
                var referencia = prazoEscolhido ?? DateTime.Today;
                mesVisivel = new DateTime(referencia.Year, referencia.Month, 1);
                MontarDias();
                AtualizarSeletorRepeticao();
                popupPrazo.IsOpen = true;
            };
            return botao;
        }

        Popup MontarPopupPrazo()
        {
            var painel = new StackPanel { Width = 252 };

            // Atalhos rápidos
            var atalhos = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 0, 0, 10) };
            atalhos.Children.Add(BotaoAtalho("Hoje", delegate { EscolherPrazo(DateTime.Today); }));
            atalhos.Children.Add(BotaoAtalho("Amanhã", delegate { EscolherPrazo(DateTime.Today.AddDays(1)); }));
            atalhos.Children.Add(BotaoAtalho("Sem prazo", delegate
            {
                DefinirDias(null);
                EscolherPrazo(null);
            }));
            painel.Children.Add(atalhos);

            // Mês + setas
            var cabecalho = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            tituloMes = new TextBlock { FontWeight = FontWeight.SemiBold, Foreground = corTexto, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            cabecalho.Children.Add(tituloMes);
            var anterior = BotaoSeta(IconeSetaEsquerda, "Mês anterior", -1);
            Grid.SetColumn(anterior, 1);
            cabecalho.Children.Add(anterior);
            var proximo = BotaoSeta(IconeSetaDireita, "Próximo mês", 1);
            Grid.SetColumn(proximo, 2);
            cabecalho.Children.Add(proximo);
            painel.Children.Add(cabecalho);

            // Dias da semana
            var semana = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 2) };
            foreach (var letra in new[] { "D", "S", "T", "Q", "Q", "S", "S" })
            {
                semana.Children.Add(new TextBlock
                {
                    Text = letra,
                    FontSize = 11,
                    Foreground = corApagado,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                });
            }
            painel.Children.Add(semana);

            gradeDias = new UniformGrid { Columns = 7, Rows = 6 };
            painel.Children.Add(gradeDias);

            MontarSeletorRepeticao(painel);

            var moldura = new Border
            {
                Background = Tema.Elevado,
                BorderBrush = Tema.Cor("#2A2A2A"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14),
                Child = painel
            };

            var popup = new Popup
            {
                PlacementTarget = barraEntrada,
                Placement = PlacementMode.BottomEdgeAlignedRight,
                VerticalOffset = 8,
                IsLightDismissEnabled = true,
                Child = moldura
            };
            popup.Closed += delegate { fechouPopupEm = DateTime.Now; };
            return popup;
        }

        Button BotaoAtalho(string texto, Action acao)
        {
            var botao = new Button
            {
                Content = texto,
                Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                Height = 30,
                FontSize = 13,
                Margin = new Thickness(0, 0, 4, 0)
            };
            botao.Click += delegate { acao(); };
            return botao;
        }

        Button BotaoSeta(string desenho, string dica, int meses)
        {
            var botao = new Button
            {
                Content = Icone(desenho, 0),
                Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                Width = 30,
                Height = 30,
                Padding = new Thickness(0)
            };
            ToolTip.SetTip(botao, dica);
            botao.Click += delegate
            {
                mesVisivel = mesVisivel.AddMonths(meses);
                MontarDias();
            };
            return botao;
        }

        void MontarDias()
        {
            tituloMes.Text = Datas.MesAno(mesVisivel);

            gradeDias.Children.Clear();
            DateTime inicio = mesVisivel.AddDays(-(int)mesVisivel.DayOfWeek);
            for (int i = 0; i < 42; i++)
            {
                DateTime dia = inicio.AddDays(i);
                bool escolhido = prazoEscolhido.HasValue && prazoEscolhido.Value == dia;
                var botao = new Button
                {
                    Content = dia.Day.ToString(),
                    Theme = Tema.Recurso<ControlTheme>(escolhido ? "BotaoPrincipal" : "BotaoDiscreto"),
                    Height = 32,
                    Margin = new Thickness(1),
                    Padding = new Thickness(0),
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                if (!escolhido)
                {
                    botao.Foreground = dia.Month != mesVisivel.Month ? corApagado : corTexto;
                    if (dia == DateTime.Today) botao.BorderBrush = Tema.Cor("#5A5A5A");
                }
                botao.Click += delegate { EscolherPrazo(dia); };
                gradeDias.Children.Add(botao);
            }
        }

        void EscolherPrazo(DateTime? dia)
        {
            prazoEscolhido = dia;
            popupPrazo.IsOpen = false;
            AtualizarBotaoPrazo();
            campoTexto.Focus();
        }

        const string DicaPrazoVazio = "Escolher prazo ou repetição (opcional)";

        void AtualizarBotaoPrazo()
        {
            int[] dias = DiasEscolhidos();
            if (dias != null)
            {
                string descricao = Repeticao.Descrever(dias);
                iconePrazo.Data = Geometry.Parse(IconeRepetir);
                rotuloPrazo.Text = descricao;
                botaoPrazo.Foreground = corTexto;
                string dica = "Repete: " + descricao;
                if (prazoEscolhido.HasValue && prazoEscolhido.Value > DateTime.Today)
                    dica += "\nA partir de " + Datas.Curta(prazoEscolhido.Value);
                ToolTip.SetTip(botaoPrazo, dica);
                return;
            }

            iconePrazo.Data = Geometry.Parse(IconeCalendario);
            ToolTip.SetTip(botaoPrazo, DicaPrazoVazio);
            if (prazoEscolhido.HasValue)
            {
                string texto;
                IBrush cor, fundo;
                DescreverPrazo(prazoEscolhido.Value, out texto, out cor, out fundo);
                rotuloPrazo.Text = texto;
                botaoPrazo.Foreground = corTexto;
            }
            else
            {
                rotuloPrazo.Text = "Prazo";
                botaoPrazo.ClearValue(ForegroundProperty);
            }
        }

        // ---------- Seletor de repetição (no rodapé do calendário) ----------

        void MontarSeletorRepeticao(StackPanel painel)
        {
            painel.Children.Add(new Border { Height = 1, Background = Tema.Borda, Margin = new Thickness(0, 10, 0, 10) });

            var linha = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            linha.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            linha.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            linha.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            linha.Children.Add(new TextBlock
            {
                Text = "Repetir",
                FontWeight = FontWeight.SemiBold,
                Foreground = corTexto,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            });

            // Clicar de novo num atalho já escolhido desfaz a repetição.
            botaoTodoDia = BotaoAtalho("Todo dia", delegate
            {
                DefinirDias(Repeticao.Igual(DiasEscolhidos(), Repeticao.TodoDia) ? null : Repeticao.TodoDia);
            });
            Grid.SetColumn(botaoTodoDia, 1);
            linha.Children.Add(botaoTodoDia);

            botaoDiasUteis = BotaoAtalho("Dias úteis", delegate
            {
                DefinirDias(Repeticao.Igual(DiasEscolhidos(), Repeticao.DiasUteis) ? null : Repeticao.DiasUteis);
            });
            botaoDiasUteis.Margin = new Thickness(0);
            // Espaçamento fixo: assim o botão não muda de largura ao ficar branco.
            botaoTodoDia.Padding = new Thickness(10, 0);
            botaoDiasUteis.Padding = new Thickness(10, 0);
            Grid.SetColumn(botaoDiasUteis, 2);
            linha.Children.Add(botaoDiasUteis);
            painel.Children.Add(linha);

            // Um botão por dia da semana, para escolher dias soltos (ex.: seg, qua, sex).
            var semana = new UniformGrid { Columns = 7 };
            string[] letras = { "D", "S", "T", "Q", "Q", "S", "S" };
            for (int i = 0; i < 7; i++)
            {
                int dia = i;
                var botao = new Button
                {
                    Content = letras[i],
                    Height = 30,
                    Margin = new Thickness(1),
                    Padding = new Thickness(0),
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                ToolTip.SetTip(botao, Maiuscula(Datas.NomeDoDia(dia)));
                botao.Click += delegate
                {
                    diasEscolhidos[dia] = !diasEscolhidos[dia];
                    AoMudarRepeticao();
                };
                botoesDiaDaSemana[i] = botao;
                semana.Children.Add(botao);
            }
            painel.Children.Add(semana);

            AtualizarSeletorRepeticao();
        }

        // Dias marcados no seletor, ou null se a tarefa não vai se repetir.
        int[] DiasEscolhidos()
        {
            return Repeticao.Normalizar(Enumerable.Range(0, 7).Where(d => diasEscolhidos[d]));
        }

        void DefinirDias(int[] dias)
        {
            for (int d = 0; d < 7; d++) diasEscolhidos[d] = dias != null && Array.IndexOf(dias, d) >= 0;
            AoMudarRepeticao();
        }

        void AoMudarRepeticao()
        {
            AtualizarSeletorRepeticao();
            AtualizarBotaoPrazo();
        }

        // Pinta de branco o que está escolhido.
        void AtualizarSeletorRepeticao()
        {
            var principal = Tema.Recurso<ControlTheme>("BotaoPrincipal");
            var discreto = Tema.Recurso<ControlTheme>("BotaoDiscreto");
            int[] dias = DiasEscolhidos();
            botaoTodoDia.Theme = Repeticao.Igual(dias, Repeticao.TodoDia) ? principal : discreto;
            botaoDiasUteis.Theme = Repeticao.Igual(dias, Repeticao.DiasUteis) ? principal : discreto;
            for (int d = 0; d < 7; d++) botoesDiaDaSemana[d].Theme = diasEscolhidos[d] ? principal : discreto;
        }

        static string Maiuscula(string texto)
        {
            return char.ToUpperInvariant(texto[0]) + texto.Substring(1);
        }

        // ---------- Listas ----------

        void Atualizar()
        {
            // Uma tarefa que se repete só aparece nas pendentes a partir do dia em que deve ser feita.
            var pendentes = tarefas
                .Where(t => !t.Concluida && (!t.Recorrente || t.Prazo.Value.Date <= DateTime.Today))
                .OrderBy(t => t.Prazo.HasValue ? 0 : 1)
                .ThenBy(t => t.Prazo)
                .ThenBy(t => t.CriadaEm)
                .ToList();

            string resumo = pendentes.Count == 0 ? "tudo em dia"
                : pendentes.Count == 1 ? "1 pendente" : pendentes.Count + " pendentes";
            subtitulo.Text = Datas.Extenso(DateTime.Today) + "  ·  " + resumo;

            listaPendentes.Children.Clear();
            foreach (var t in pendentes) listaPendentes.Children.Add(LinhaPendente(t));
            if (pendentes.Count == 0)
            {
                listaPendentes.Children.Add(new TextBlock
                {
                    Text = "Nada pendente por aqui.",
                    Foreground = corApagado,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 48, 0, 0)
                });
            }

            listaRiscadas.Children.Clear();
            var riscadas = tarefas
                .Where(t => t.Concluida)
                .OrderByDescending(t => t.ConcluidaEm)
                .ToList();
            foreach (var t in riscadas) listaRiscadas.Children.Add(LinhaRiscada(t));
            if (riscadas.Count == 0)
            {
                listaRiscadas.Children.Add(new TextBlock
                {
                    Text = "Nenhuma tarefa riscada ainda.",
                    Foreground = corApagado,
                    FontSize = 13,
                    Margin = new Thickness(6, 2, 0, 6)
                });
            }

            alternadorRiscadas.Content = "Riscadas  ·  " + riscadas.Count;

            listaRepetem.Children.Clear();
            var repetem = tarefas
                .Where(t => t.Recorrente && !t.Concluida)
                .OrderBy(t => t.Prazo)
                .ThenBy(t => t.CriadaEm)
                .ToList();
            foreach (var t in repetem) listaRepetem.Children.Add(LinhaRepete(t));
            alternadorRepetem.Content = "Repetem  ·  " + repetem.Count;
            alternadorRepetem.IsVisible = repetem.Count > 0;
            if (repetem.Count == 0) alternadorRepetem.IsChecked = false;
        }

        Control LinhaPendente(Tarefa t)
        {
            var texto = new TextBlock { Text = t.Texto, TextWrapping = TextWrapping.Wrap, Foreground = corTexto };
            var caixa = new CheckBox { Content = texto };

            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grade.Children.Add(caixa);

            if (t.Prazo.HasValue)
            {
                string descricao;
                IBrush cor, fundo;
                DescreverPrazo(t.Prazo.Value, out descricao, out cor, out fundo);
                // A cor vale para o texto e para o ícone de repetição.
                var dentro = new StackPanel { Orientation = Orientation.Horizontal };
                dentro.SetValue(TextElement.ForegroundProperty, cor);
                if (t.Recorrente)
                {
                    var icone = Icone(IconeRepetir, 5);
                    icone.Width = 10;
                    icone.Height = 10;
                    icone.Stretch = Stretch.Uniform;
                    dentro.Children.Add(icone);
                }
                dentro.Children.Add(new TextBlock { Text = descricao, FontSize = 12 });
                var etiqueta = new Border
                {
                    Background = fundo,
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 2, 8, 3),
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = dentro
                };
                if (t.Recorrente) ToolTip.SetTip(etiqueta, "Repete: " + Repeticao.Descrever(t.Repete));
                Grid.SetColumn(etiqueta, 1);
                grade.Children.Add(etiqueta);
            }

            caixa.IsCheckedChanged += delegate
            {
                if (caixa.IsChecked != true) return;
                // Mostra o risco por um instante antes de mover a tarefa para baixo.
                texto.TextDecorations = TextDecorations.Strikethrough;
                texto.Foreground = corSuave;
                caixa.IsHitTestVisible = false;
                Depois(350, delegate
                {
                    Riscar(t);
                    Salvar();
                    Atualizar();
                });
            };

            var cartao = new Border { Child = grade, ContextMenu = MenuDaTarefa(t) };
            cartao.Classes.Add("cartao");
            return cartao;
        }

        Control LinhaRiscada(Tarefa t)
        {
            var texto = new TextBlock
            {
                Text = t.Texto,
                TextWrapping = TextWrapping.Wrap,
                TextDecorations = TextDecorations.Strikethrough,
                Foreground = corSuave
            };
            var caixa = new CheckBox { Content = texto, IsChecked = true };
            ToolTip.SetTip(caixa, "Desmarque para voltar às pendentes");

            var grade = new Grid { Opacity = 0.75 };
            grade.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grade.Children.Add(caixa);

            var quando = new TextBlock
            {
                Text = Datas.DiaMes(t.ConcluidaEm.Value),
                Foreground = corApagado,
                FontSize = 12,
                Margin = new Thickness(12, 1, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetColumn(quando, 1);
            grade.Children.Add(quando);

            caixa.IsCheckedChanged += delegate
            {
                if (caixa.IsChecked == true) return;
                Depois(1, delegate
                {
                    Desriscar(t);
                    Salvar();
                    Atualizar();
                });
            };

            return new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(10, 6, 10, 6),
                CornerRadius = new CornerRadius(8),
                Child = grade,
                ContextMenu = MenuDaTarefa(t)
            };
        }

        // Linha da seção "Repetem": a tarefa, os dias em que se repete e, na dica, quando ela volta.
        Control LinhaRepete(Tarefa t)
        {
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grade.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            // Ícone no lugar da caixinha, do mesmo tamanho, para alinhar com as outras listas.
            var icone = Icone(IconeRepetir, 0);
            icone.Width = 14;
            icone.Height = 14;
            icone.Stretch = Stretch.Uniform;
            icone.Margin = new Thickness(2, 3, 2, 0);
            icone.VerticalAlignment = VerticalAlignment.Top;
            icone.SetValue(TextElement.ForegroundProperty, corSuave);
            grade.Children.Add(icone);

            var texto = new TextBlock
            {
                Text = t.Texto,
                TextWrapping = TextWrapping.Wrap,
                Foreground = corTexto,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(texto, 1);
            grade.Children.Add(texto);

            var dias = new TextBlock
            {
                Text = Repeticao.Descrever(t.Repete),
                Foreground = corSuave,
                FontSize = 12,
                Margin = new Thickness(12, 1, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetColumn(dias, 2);
            grade.Children.Add(dias);

            var linha = new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(10, 6, 10, 6),
                CornerRadius = new CornerRadius(8),
                Child = grade,
                ContextMenu = MenuDaTarefa(t)
            };
            ToolTip.SetTip(linha, QuandoVolta(t.Prazo.Value) + "\nBotão direito: parar de repetir ou excluir");
            return linha;
        }

        // "Volta às pendentes na segunda-feira, 21/12"
        static string QuandoVolta(DateTime prazo)
        {
            int dias = (prazo.Date - DateTime.Today).Days;
            if (dias <= 0) return "Está nas pendentes";
            if (dias == 1) return "Volta às pendentes amanhã";
            var semana = prazo.DayOfWeek;
            string artigo = semana == DayOfWeek.Saturday || semana == DayOfWeek.Sunday ? "no " : "na ";
            return "Volta às pendentes " + artigo + Datas.NomeDoDia((int)semana) + ", " + Datas.Curta(prazo);
        }

        ContextMenu MenuDaTarefa(Tarefa t)
        {
            var menu = new ContextMenu();
            if (t.Recorrente) menu.Items.Add(ItemDeMenu("Parar de repetir", delegate { PararDeRepetir(t); }));
            menu.Items.Add(ItemDeMenu("Excluir tarefa", delegate { Excluir(t); }));
            return menu;
        }

        void DescreverPrazo(DateTime prazo, out string texto, out IBrush cor, out IBrush fundo)
        {
            int dias = (prazo.Date - DateTime.Today).Days;
            fundo = Tema.FundoEtiqueta;
            if (dias < 0) { texto = "Atrasada · " + Datas.Curta(prazo); cor = Tema.CorAtrasada; fundo = Tema.FundoAtrasada; }
            else if (dias == 0) { texto = "Hoje"; cor = Tema.CorHoje; fundo = Tema.FundoHoje; }
            else if (dias == 1) { texto = "Amanhã"; cor = corTexto; }
            else if (dias < 7) { texto = Datas.DiaCurto(prazo); cor = corSuave; }
            else { texto = Datas.Curta(prazo); cor = corSuave; }
        }

        // ---------- Ações ----------

        void Adicionar()
        {
            string texto = (campoTexto.Text ?? "").Trim();
            if (texto.Length == 0)
            {
                campoTexto.Focus();
                return;
            }

            int[] dias = DiasEscolhidos();
            DateTime? prazo = prazoEscolhido;
            if (dias != null)
            {
                // O prazo escolhido (se houver) é o dia a partir do qual a tarefa começa a se repetir.
                DateTime inicio = prazoEscolhido.HasValue && prazoEscolhido.Value > DateTime.Today
                    ? prazoEscolhido.Value : DateTime.Today;
                prazo = Repeticao.Proxima(dias, inicio);
            }

            tarefas.Add(new Tarefa
            {
                Id = Guid.NewGuid().ToString("N"),
                Texto = texto,
                Prazo = prazo,
                CriadaEm = DateTime.Now,
                Repete = dias
            });
            Salvar();

            campoTexto.Clear();
            prazoEscolhido = null;
            DefinirDias(null);
            Atualizar();
            // Se ela só aparece num dia mais adiante, mostra onde foi parar.
            if (dias != null && prazo.Value > DateTime.Today) alternadorRepetem.IsChecked = true;
            campoTexto.Focus();
        }

        // Numa tarefa comum, marca como feita. Numa que se repete, guarda uma cópia
        // riscada e passa a tarefa para o próximo dia em que ela se repete.
        void Riscar(Tarefa t)
        {
            if (!t.Recorrente)
            {
                t.ConcluidaEm = DateTime.Now;
                return;
            }

            tarefas.Add(new Tarefa
            {
                Id = Guid.NewGuid().ToString("N"),
                Texto = t.Texto,
                Prazo = t.Prazo,
                CriadaEm = DateTime.Now,
                ConcluidaEm = DateTime.Now,
                RepeticaoDe = t.Id
            });

            // Os dias que ficaram para trás sem ser feitos não se acumulam: a próxima vez
            // é o dia seguinte ao riscado ou, se ele já passou, a partir de hoje.
            DateTime seguinte = t.Prazo.Value.Date.AddDays(1);
            if (seguinte < DateTime.Today) seguinte = DateTime.Today;
            t.Prazo = Repeticao.Proxima(t.Repete, seguinte);
        }

        // Desfaz o "riscar". Se a tarefa saiu de uma que se repete, a de origem volta
        // para o dia que tinha sido riscado.
        void Desriscar(Tarefa t)
        {
            var origem = t.RepeticaoDe == null ? null
                : tarefas.FirstOrDefault(o => o.Id == t.RepeticaoDe && o.Recorrente && !o.Concluida);
            if (origem != null && t.Prazo.HasValue)
            {
                if (t.Prazo.Value.Date < origem.Prazo.Value) origem.Prazo = t.Prazo.Value.Date;
                tarefas.Remove(t);
                return;
            }
            t.ConcluidaEm = null;
            t.RepeticaoDe = null;
        }

        // A tarefa fica como uma tarefa comum, com o prazo da próxima vez que viria.
        void PararDeRepetir(Tarefa t)
        {
            t.Repete = null;
            Salvar();
            Atualizar();
            campoTexto.Focus();
        }

        async void Excluir(Tarefa t)
        {
            string mensagem = "Excluir \"" + t.Texto + "\"?\n" +
                (t.Recorrente ? "Ela deixa de se repetir. " : "") + "Isso não pode ser desfeito.";
            bool confirmou = await Dialogo.Confirmar(camada, conteudo, mensagem, "Excluir");
            if (confirmou)
            {
                tarefas.Remove(t);
                Salvar();
                Atualizar();
            }
            campoTexto.Focus();
        }

        // ---------- Dados ----------

        void CarregarTarefas()
        {
            try
            {
                tarefas = Armazenamento.Carregar();
                // Arruma dados estranhos (arquivo editado à mão, por exemplo).
                foreach (var t in tarefas)
                {
                    t.Repete = Repeticao.Normalizar(t.Repete);
                    if (t.Recorrente && !t.Prazo.HasValue) t.Prazo = Repeticao.Proxima(t.Repete, DateTime.Today);
                }
            }
            catch (Exception)
            {
                string copia = null;
                try { copia = Armazenamento.GuardarCopiaDanificada(); } catch (Exception) { }
                // A janela ainda não está na tela: o aviso aparece assim que ela abrir.
                avisoAoAbrir = "Não foi possível ler o arquivo de tarefas." +
                    (copia != null ? "\n\nUma cópia dele foi guardada em:\n" + copia : "");
                tarefas = new List<Tarefa>();
            }
        }

        async void Salvar()
        {
            try
            {
                Armazenamento.Salvar(tarefas);
            }
            catch (Exception ex)
            {
                await Dialogo.Avisar(camada, conteudo, "Não foi possível salvar as tarefas:\n\n" + ex.Message);
            }
        }

        // ---------- Utilidades ----------

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr janela, IntPtr depoisDe, int x, int y, int largura, int altura, uint opcoes);

        // No Windows, deixa a barra de título escura, combinando com o app.
        // (No Linux, quem desenha a barra é o próprio sistema, conforme o tema escolhido.)
        void UsarBarraDeTituloEscura()
        {
            if (!OperatingSystem.IsWindows()) return;
            try
            {
                var alca = TryGetPlatformHandle();
                if (alca == null) return;
                int sim = 1;
                if (DwmSetWindowAttribute(alca.Handle, 20, ref sim, sizeof(int)) != 0)
                    DwmSetWindowAttribute(alca.Handle, 19, ref sim, sizeof(int)); // versões mais antigas do Windows 10
                // Pede ao Windows para redesenhar a moldura já com a cor nova
                // (sem mover, redimensionar nem mudar a ordem da janela).
                SetWindowPos(alca.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0020 | 0x0001 | 0x0002 | 0x0004 | 0x0010);
            }
            catch (Exception) { }
        }

        static void Depois(int milissegundos, Action acao)
        {
            DispatcherTimer.RunOnce(acao, TimeSpan.FromMilliseconds(milissegundos));
        }
    }
}
