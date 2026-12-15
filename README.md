<p align="center">
  <img src="recursos/icone.png" width="96" alt="Ícone do Risca">
</p>

<h1 align="center">Risca</h1>

<p align="center">App de tarefas simples para Windows e Linux. Sem conta, sem internet, sem instalação.</p>

<p align="center">
  <img src="recursos/captura.jpg" width="400" alt="Tela do Risca">
</p>

## O que ele faz

- Cria tarefas, com prazo opcional.
- Tarefas que se repetem: todo dia, só nos dias úteis ou nos dias da semana que você escolher.
  Elas voltam sozinhas para a lista no dia certo.
- Mostra as tarefas com prazo primeiro, da mais urgente para a menos urgente
  (vermelho = atrasada, amarelo = vence hoje).
- Ao marcar a caixinha, a tarefa é riscada e vai para a seção **Riscadas**,
  no rodapé, que fica fechada.

Só isso. De propósito.

## Baixar

Na página da **[versão mais recente](https://github.com/jaidesu/Risca/releases/latest)**,
em **Assets**, baixe o arquivo do seu sistema:

- **Windows:** o que termina em `windows-x64.zip`. Extraia e abra o **Risca.exe**.
  O executável não tem assinatura digital: se o Windows mostrar um aviso na primeira vez,
  clique em **Mais informações** → **Executar assim mesmo**.
- **Linux:** o que termina em `linux-x64.tar.gz`. Extraia e siga as instruções em [Linux](#linux).

## Como usar

- Digite a tarefa e aperte **Enter** (ou clique em **Adicionar**).
- Para definir um prazo, clique em **Prazo**: escolha um dia no calendário ou use
  os atalhos **Hoje**, **Amanhã** e **Sem prazo**.
- Para uma tarefa que se repete, clique em **Prazo** e, embaixo do calendário, em **Repetir**:
  escolha **Todo dia**, **Dias úteis** (segunda a sexta) ou marque os dias soltos (D S T Q Q S S).
  Se escolher também um dia no calendário, ela começa a se repetir a partir dele.
- Ao riscar uma tarefa que se repete, ela vai para **Riscadas** e some da lista até o próximo
  dia em que se repete. Se um dia passar sem ela ser feita, ela fica como atrasada, uma vez só
  (não acumula uma por dia).
- Todas as tarefas que se repetem ficam na seção **Repetem**, no rodapé. Ali, com o botão direito,
  dá para **Parar de repetir** ou **Excluir tarefa**.
- Para voltar uma tarefa às pendentes, abra **Riscadas** e desmarque a caixinha.
- Para apagar uma tarefa criada por engano: botão direito sobre ela → **Excluir tarefa**.

## Linux

Depois de extrair o arquivo baixado, abra o terminal na pasta que foi criada
(ela tem `Risca`, `risca.png` e `instalar.sh`) e escolha uma das formas:

- **Abrir direto:** rode `./Risca`.
- **Colocar no menu de aplicativos:** rode `sh instalar.sh`.
  Não é preciso senha de administrador. Para tirar do menu, rode `sh instalar.sh --remover`.

Funciona em distribuições de 64 bits com área de trabalho gráfica (Ubuntu, Mint, Fedora,
Debian, Zorin etc.). Não é preciso instalar o .NET: o arquivo já leva tudo junto.

## Onde ficam as tarefas

Num arquivo no seu computador:

- **Windows:** `%APPDATA%\Risca\tarefas.json`
  (cole esse caminho na barra do Explorador de Arquivos para abrir a pasta).
- **Linux:** `~/.config/Risca/tarefas.json`

Para fazer backup, basta copiar esse arquivo. O formato é o mesmo nos dois sistemas:
dá para levar as tarefas de um computador para o outro copiando o arquivo.

## Requisitos

- **Windows:** Windows 10 ou 11, 64 bits.
- **Linux:** qualquer distribuição de 64 bits (x86-64) com área de trabalho gráfica.

## Como gerar os executáveis

Precisa do [.NET SDK 10](https://dotnet.microsoft.com/download) (só para gerar; para usar, não).

- **No Windows:** dê dois cliques em **compilar.bat**.
- **No Linux:** rode `sh compilar.sh`.

Os dois geram as duas versões na pasta `publicar`:
`publicar/windows/Risca.exe` e `publicar/linux/Risca`.

## Estrutura

| Caminho | O que é |
| --- | --- |
| `src/Programa.cs` | Início do app (fonte, uma única janela aberta) |
| `src/App.axaml` | Tema: cores e estilo dos botões, caixinhas e menus |
| `src/JanelaPrincipal.cs` | A janela, as listas e o calendário de prazo |
| `src/Dialogo.cs` | Caixa de confirmação no estilo do app |
| `src/Tarefa.cs` | A tarefa e a gravação no arquivo |
| `src/Repeticao.cs` | Regras das tarefas que se repetem (próximo dia, nomes como "Dias úteis") |
| `src/Datas.cs` | Nomes de dias e meses em português |
| `src/InstanciaUnica.cs` | Impede abrir duas janelas do Risca ao mesmo tempo |
| `src/Risca.csproj` | Projeto (.NET 10 + Avalonia) |
| `linux/instalar.sh` | Coloca o Risca no menu de aplicativos do Linux |
| `recursos/Risca.ico` | Ícone do app |
| `ferramentas/gerar-icone.ps1` | Script que desenha o ícone |
