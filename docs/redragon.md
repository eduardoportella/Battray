# Adaptação Redragon / validação

O projeto mantém os providers originais e usa os novos providers Redragon nas listas da CLI e da bandeja.
O teste físico inicial do K707 retornou 83%. A leitura e a escala do M917 ainda devem ser confirmadas em hardware. Não foram adicionados comandos de configuração, RGB ou firmware.

## K707-RGB-PRO

O arquivo `Dev/kb/KB.ini` do [instalador oficial](https://redragonshop.com/blogs/product-download/star-blade-k707-pro) v2.0 de 2024-10-10 informa `258A:010C` no cabo e `3554:FA09` sem fio.
O receptor 2.4 GHz usa o mesmo VID/PID empregado pelo AULA F75; o software pertence à família BYCOMBO4. O código tenta primeiro a consulta já implementada pelo Battray original (relatório 13, comando 05 e notificação 0A) e depois a consulta direta 4A da família BY.
O ID compartilhado não identifica exclusivamente o modelo; conectar outro teclado com o mesmo receptor pode gerar uma leitura associada ao nome incorreto no fork.

## M917-PRO

O teste com o receptor do próprio usuário identificou `25A7:FA7C` e duas coleções separadas: feature de 17 bytes e input de 17 bytes com ID 09. A [documentação Areson](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/main/docs/areson.md) descreve o formato GetPower: comando 04 via feature report 08 e resposta via input report 09. O mesmo PID, em dispositivos da família Fantech Helios Go XD5 / Areson, usa percentual direto e não a escala 0..10. O código testa essa variante primeiro e exige resposta válida antes de exibir uma leitura.

Os IDs `3554:F5D5` (dongle) e `3554:F55E` (cabo) e o relatório de 17 bytes foram documentados em [libratbag #1854](https://github.com/libratbag/libratbag/issues/1854), para o M917 GB Pro. O provider usa a consulta de bateria Kysona/Compx, descrita para dispositivos da mesma família em [documentação de protocolo](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/main/docs/zaopin_8k_receiver.md).
A leitura usa os comandos 03 (conexão) e 04 (bateria) e verifica o checksum. Revisões diferentes podem usar outros identificadores ou formatos. O modo Bluetooth não é consultado.

## Teste em equipamento real

1. Execute a CLI com `--list-hid` para conferir os IDs e relatórios.
2. Ative `BATTRAY_DEBUG=1` no PowerShell (veja README.md) e execute a CLI.
3. Compare o percentual com o software oficial; teste desligado, acordado e carregando.
4. Repita com o receptor do teclado e do mouse conectados simultaneamente.
5. Se a resposta não chegar ou o valor não corresponder, registre os resultados e os pacotes TX/RX para ajustar o protocolo. Não invente percentuais quando não houver resposta.
