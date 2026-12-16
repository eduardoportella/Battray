<img src="docs/img/logo.png" width="96" alt="Ícone do Battray">

# Battray

**Português** · [English](README.en.md)

Fork do Battray voltado ao mouse **Redragon M917-PRO** e ao teclado **Redragon K707-RGB-PRO**, para consultar a carga na bandeja do Windows sem depender do software do fabricante. A leitura do K707 foi confirmada em um teste (83%); o suporte ao mouse ainda é experimental.

![Ícones da bandeja em cada estado](docs/img/tray-icons.png)

Cada dispositivo tem um ícone, e a cor indica o nível:

| Cor | Significado |
|---|---|
| Branco | acima de 50% |
| Amarelo | 21 a 50% |
| Vermelho | até 20% |
| Verde | carregando |
| Cinza | sem leitura |

## Como usar

- **Parar o mouse sobre o ícone:** mostra a porcentagem, o status e a legenda das cores.
- **Clicar com o botão esquerdo:** lê a bateria na hora. Sem clicar, a leitura acontece a cada 2 minutos.
- **Clicar com o botão direito:** abre o menu com a hora da última leitura, *Atualizar agora*, *Iniciar com o Windows* e *Sair*.

Há também uma versão de terminal, que lê uma vez e sai:

```
> Battray-cli.exe
M917 Pro: 89% (descarregando)
K707 Pro: 88% (descarregando)
```

## Dispositivos compatíveis

| Dispositivo | Conexão | USB (VID:PID) |
|---|---|---|
| Redragon K707-RGB-PRO | dongle 2.4 GHz | `3554:FA09` |
| Redragon M917-PRO (receptor identificado no teste) | dongle 2.4 GHz | `25A7:FA7C` |
| Redragon M917-PRO (ID relatado para M917 GB Pro) | dongle 2.4 GHz | `3554:F5D5` |
| Redragon M917-PRO (ID relatado para M917 GB Pro) | cabo USB | `3554:F55E` |

Bluetooth e teclado diretamente no cabo não são suportados nesta versão. Esses IDs podem ser compartilhados com outros modelos; por isso, o fork destina-se a um setup com apenas os dois periféricos indicados. O código dos providers originais está preservado.

## Diagnóstico no Windows

Com os dispositivos acordados e com os receptores conectados, feche os programas da Redragon e qualquer Battray já aberto. Rode:

```powershell
dotnet run --project Battray.Cli -- --list-hid
$env:BATTRAY_DEBUG = '1'
dotnet run --project Battray.Cli
Remove-Item Env:BATTRAY_DEBUG
```

O primeiro comando apenas lista IDs e tamanhos dos relatórios; o segundo teste registra o tráfego dos comandos de leitura de bateria. Compare os percentuais com a indicação do software oficial.

## Compilar

Você precisa do Windows 64 bits e do [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/eduardoportella/Battray.git
cd Battray
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Use os executáveis da pasta `dist`. Para rodar em outro PC, instale nele o .NET 8 Desktop Runtime ou compile com `--self-contained true`, que gera um arquivo maior e sem dependências.

## Aviso do Windows ao abrir

Ao abrir os executáveis da página de Releases pela primeira vez, o Windows pode mostrar a mensagem **"O Windows protegeu o computador"**. Ela aparece porque os arquivos não têm assinatura digital.

O Battray é um projeto pequeno, feito para uso pessoal, e o custo de um certificado de assinatura não faria sentido para ele.

Para abrir mesmo assim, clique em **Mais informações** e depois em **Executar assim mesmo**. Se preferir não confiar em um executável pronto, o código está todo aqui e você pode compilar o seu, como explicado acima.

## Perguntas comuns

**Um ícone fica cinza logo depois do login.** O dispositivo provavelmente está dormindo ou o dongle ainda não respondeu. O Battray tenta de novo a cada 5 segundos, até 12 vezes, e depois a cada 2 minutos.

**Não vejo os ícones.** O Windows 11 esconde ícones novos na setinha `^`. Arraste-os para a barra de tarefas para deixá-los sempre visíveis.

## Documentação

- [Adaptação Redragon e validação](docs/redragon.md).
- [Protocolo de bateria do AULA F75](docs/protocolo-aula-f75.md): como a leitura foi descoberta e o formato das mensagens.
- [Guia de desenvolvimento](docs/desenvolvimento.md): organização do código e como adicionar um dispositivo.

## Licença

[MIT](LICENSE). A leitura USB usa a biblioteca [HidSharp](https://www.nuget.org/packages/HidSharp), de licença Apache 2.0.

Fork de [dellabeneta/Battray](https://github.com/dellabeneta/Battray), projeto independente e sem vínculo com a Redragon. As marcas pertencem aos seus donos.
