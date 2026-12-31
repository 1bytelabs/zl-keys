<div align="center">

<picture><source media="(max-width: 600px)" srcset="assets/readme/banner-m.svg"><img src="assets/readme/banner.svg" width="100%" alt="ZL KEYS — 1Byte Labs" /></picture>

Expansor de texto para Windows: você digita um atalho curto, aperta Enter ou espaço, e ele vira o texto que você cadastrou. Funciona no chat do jogo, no navegador, no bloco de notas e em qualquer outro programa.

Gratuito e de código aberto, licença MIT.

<a href="https://github.com/1bytelabs/zl-keys/releases/latest"><img src="assets/readme/baixar.svg" width="200" alt="Baixar o instalador" /></a>
<a href="https://livepix.gg/1bytelabs"><img src="assets/readme/apoiar.svg" width="200" alt="Apoiar o projeto" /></a>
<a href="https://www.youtube.com/@1bytelabs"><img src="assets/readme/youtube.svg" width="200" alt="YouTube da 1Byte Labs" /></a>

<picture><source media="(max-width: 600px)" srcset="assets/readme/t-recursos-m.svg"><img src="assets/readme/t-recursos.svg" width="100%" alt="Recursos" /></picture>

<p><img src="assets/readme/r1.svg" width="300" alt="Atalhos próprios: crie, edite, apague, ligue e desligue na própria tela. O atalho tem até 10 caracteres; o texto pode ter várias linhas." />
<img src="assets/readme/r2.svg" width="300" alt="Enter ou espaço: com Enter, o texto entra e já é enviado; com espaço, só entra." /></p>

<p><img src="assets/readme/r3.svg" width="300" alt="Pausar tudo: pelo botão ou por uma tecla que você escolhe (padrão Ctrl+Alt+K)." />
<img src="assets/readme/r4.svg" width="300" alt="Importar e exportar os atalhos." /></p>

<p><img src="assets/readme/r5.svg" width="300" alt="Aviso de atualização: ao abrir a janela (dá para desligar) ou pela aba Sobre. O botão Atualizar agora abre a página da release; nada é baixado sozinho." />
<img src="assets/readme/r6.svg" width="300" alt="Bandeja do Windows: o X esconde a janela; para encerrar, use Sair no ícone da bandeja." /></p>

<p><img src="assets/readme/r7.svg" width="300" alt="Inicialização com o Windows (pode ser desligada)." />
<img src="assets/readme/r8.svg" width="300" alt="Idiomas: português, inglês e espanhol." /></p>

<picture><source media="(max-width: 600px)" srcset="assets/readme/t-telas-m.svg"><img src="assets/readme/t-telas.svg" width="100%" alt="Telas" /></picture>

<img src="assets/atalhos.png" width="100%" alt="Lista de atalhos, com o campo de teste" />

<sub>Lista de atalhos, com o campo de teste</sub>

<img src="assets/configuracoes.png" width="100%" alt="Configurações: iniciar com o Windows, tecla de pausa, importar e exportar" />

<sub>Configurações: iniciar com o Windows, tecla de pausa, importar e exportar</sub>

<picture><source media="(max-width: 600px)" srcset="assets/readme/t-mais-m.svg"><img src="assets/readme/t-mais.svg" width="100%" alt="Mais informações" /></picture>

</div>

## Privacidade e jogos

O programa usa apenas o teclado do Windows: não tem driver, não injeta nada em outros programas, não lê a memória nem a tela de jogos e não grava o que você digita. Ainda assim, quem decide o que um anti-cheat bloqueia é o fabricante do jogo.

## Requisitos

- Windows 10 ou 11, 64 bits.
- Microsoft Edge WebView2 (já vem no Windows 11).

## Instalação

1. Baixe o `ZLKeys-Setup-0.1.3.exe` na página de [Releases](https://github.com/1bytelabs/zl-keys/releases/latest).
2. Execute o instalador e siga as telas. Não precisa de administrador.
3. Abra o ZL Keys pelo atalho ou pelo menu Iniciar.

Para atualizar, execute o instalador da versão nova por cima da anterior. Seus atalhos são mantidos.

O Windows pode mostrar um aviso de editor desconhecido, porque o instalador não tem assinatura digital. Confira a origem do arquivo antes de executar.

## Como usar

1. Clique em **+ Novo atalho**, escreva o atalho e o texto, e salve.
2. Em qualquer programa, digite o atalho e aperte Enter ou espaço.

Em programas ou jogos abertos como administrador, o Windows não deixa o ZL Keys digitar.

## Dados salvos

Os atalhos e as configurações ficam em `%APPDATA%\ZL Keys\config.json`.

## Desinstalar

Use **Configurações > Aplicativos** do Windows, ou o atalho de desinstalação no menu Iniciar.

## Compilar a partir do código

Você precisa do [.NET 8 SDK](https://dotnet.microsoft.com/download) e, para gerar o instalador, do [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
dotnet publish src\ZLKeys.csproj -c Release -r win-x64 --self-contained true -o src\publish
```

Depois, compile o instalador:

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "src\installer-src\ZLKeys.iss"
```

O instalador é gerado em `dist\`.

## Dependências e licenças

- [.NET 8](https://github.com/dotnet/runtime): licença MIT.
- [Microsoft Edge WebView2 SDK](https://developer.microsoft.com/microsoft-edge/webview2/): licença BSD de 3 cláusulas.
- [Inno Setup](https://jrsoftware.org/isinfo.php) (usado para gerar o instalador): licença própria do projeto.

Textos completos em [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).

## Licença

Distribuído sob a [licença MIT](LICENSE).

## Nome e logo

O nome "ZL Keys", a logo ZK e a marca 1Byte Labs pertencem à 1Byte Labs e **não fazem parte da licença MIT**. O código pode ser usado, modificado e distribuído conforme a licença, mas uma versão modificada precisa usar outro nome e outra logo, sem dar a entender que é oficial. Compartilhar o instalador oficial, sem alterações, é permitido.
