<p align="center">
  <img src="assets/LillacCam.png" width="150" alt="Ícone do LillacCam">
</p>

# LillacCam

**Gravador de tela leve, simples e de código aberto para Windows.**

![Versão](https://img.shields.io/badge/vers%C3%A3o-0.5.1-BD91F1) ![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-BD91F1) ![Windows](https://img.shields.io/badge/plataforma-Windows-BD91F1)

## Recursos

- Captura DirectX, com GDI como alternativa, e codificação H.264 pela CPU (FFmpeg/libx264).
- Gravação em MP4 e MKV, perfis de qualidade e resolução configuráveis.
- Áudio do sistema e microfone via WASAPI, seleção de dispositivos e ganhos individuais.
- Faixas de áudio separadas (recomendadas em MKV), pausa, retomada e backup opcional.
- Atalhos globais, bandeja do Windows e preferências persistentes.
- Interface em português, sem replay instantâneo e sem dependência do PowerShell.

A versão 0.5.1 teve a restauração da janela pela bandeja confirmada pelo usuário no Windows. A compatibilidade com outros computadores e a regressão de todas as funções nesta versão não foram verificadas sistematicamente.


Gravador leve para Windows 10/11, anteriormente GPU Recorder Lite. Código aberto sob licença MIT. A nova interface e o controle da gravação são C# / Windows Forms, com o motor de vídeo FFmpeg e captura de áudio WASAPI. Não há dependência de PowerShell, nem replay instantâneo.

## Primeiro uso

1. Extraia todo o ZIP em uma pasta nova e gravável (não use Program Files). Guarde a versão 0.5 como alternativa.
2. Copie o mesmo `ffmpeg.exe` que funcionou na versão anterior para a pasta que contém `Abrir.cmd`. FFmpeg não está incluído e não é compilado por este projeto. Precisa conter libx264, ddagrab, gdigrab e AAC.
3. Execute `Abrir.cmd`. Na primeira execução, ele chama `Compilar.cmd` para gerar `LillacCam.exe` com o compilador C# do .NET Framework 4.x instalado no Windows. Depois, abre o gravador e encerra o CMD. Não é necessário Visual Studio nem privilégios de administrador em uma instalação normal do Windows 10/11 com .NET Framework 4.x.
4. Nas próximas vezes, abra `LillacCam.exe` diretamente. Se modificar os fontes, feche o gravador e execute `Compilar.cmd` novamente. Se falhar, envie `compilacao.log`. O ZIP contém os fontes, não um EXE pré-compilado.

## Perfil de referência

Testado pelo usuário nas versões anteriores em iMac 21,5" 2011, 16 GB RAM, AMD Radeon HD 6750M e Windows 10 LTSC: Full HD 1920×1080, 30 FPS, H.264 libx264, CRF 15, preset ultrafast, 2 threads, sem perda perceptível de desempenho no Roblox. Estes são os padrões da versão 0.5; o método padrão é DirectX (ddagrab), com GDI como alternativa. A codificação continua pela CPU, não por hardware AMF. O modo Nativa não redimensiona, e os demais preservam proporção e usam bicúbico. O áudio começa desativado se não houver preferências anteriores.

| Modo | Preset | CRF |
| --- | --- | --- |
| Alta nitidez | ultrafast | 18 |
| Muito alta (padrão) | ultrafast | 15 |
| Leve | ultrafast | 23 |
| Equilibrada | superfast | 21 |
| Detalhada | superfast | 18 |

## Áudio, pausa e atalhos

- Saída de áudio e entrada de áudio listam dispositivos ativos; selecione a saída que reproduz o jogo e o microfone desejado. Padrão do Windows mantém o comportamento anterior. A seleção não modifica o dispositivo padrão do sistema.
- Com as duas fontes ativas, o padrão de mixagem usa normalização para reduzir saturação. Em **MP4**, desmarque **Faixas separadas (apenas MKV)**, conforme resultado do teste do usuário. Em MKV, marque a opção para salvar mix + computador + microfone. O aviso é apenas informativo, como solicitado. O formato MP4 pode suportar várias faixas, mas alguns players selecionam a faixa errada neste projeto.
- Ganhos individuais de 0–100% aplicados na finalização, sem alterar o volume do Windows. AAC estéreo 48 kHz, 160 kb/s por faixa. WAVs temporários são reunidos ao vídeo com `-c:v copy`, sem recodificar o H.264. Sincronização baseada nos timestamps WASAPI; teste antes de gravar conteúdo importante.
- Atalhos padrão: Ctrl+Shift+F9 iniciar, Ctrl+Shift+F8 pausar/retomar, Ctrl+Shift+F10 parar. Use as listas e Aplicar para alterar. Funcionam enquanto o aplicativo está aberto, inclusive na bandeja. Se houver conflito, escolha teclas diferentes e aplique novamente.
- Pausar encerra a captura do trecho atual. Espere o estado Pausado antes de retomar; Parar enquanto pausado finaliza os trechos existentes. Os trechos são unidos sem recodificar. Não altere resolução ou dispositivos entre trechos.
- Backup opcional: com mais de um trecho, desmarcar a opção remove os arquivos de partes e a lista após sucesso do FFmpeg e checagem básica do arquivo final (existência e tamanho > 1024 bytes). Em caso de erro, preserva os intermediários disponíveis. Com um trecho, renomeia. Logs ficam preservados. Para gravações importantes, mantenha backup até conferir o vídeo.
- Bandeja: minimize com a opção marcada e tente Abrir gravador pelo botão direito ou duplo clique. A v0.5.1 intercepta a minimização antes de ocultar a janela, restaura diretamente sem temporizador e invalida pedidos antigos de ocultação. A restauração foi confirmada pelo usuário no Windows. Se falhar em outro ambiente, envie `%LOCALAPPDATA%\LillacCam\bandeja.log` (registra eventos e estados da janela). Se não funcionar, desmarque minimizar para bandeja antes de gravar e use a barra de tarefas.

## Preferências e armazenamento

O programa salva em `%LOCALAPPDATA%\LillacCam\settings.json`. Na primeira abertura, se o arquivo novo não existir, lê o arquivo `%LOCALAPPDATA%\GPU Recorder Lite\settings.json` da versão anterior e salva as preferências no novo local, inclusive a pasta escolhida anteriormente. A pasta padrão em instalação nova é Vídeos\LillacCam. Não modifica os arquivos de configurações antigos. Exclua somente o arquivo de preferências novo para redefinir (a configuração antiga poderá ser importada outra vez enquanto existir).

O contador usa o relógio da sessão e desconta pausas; o tamanho em MB/min é estimado pela média observada, sem contar WAVs temporários. Mantenha espaço adicional para vídeo intermediário, áudio e concatenação. Os WAVs temporários têm limite aproximado de 3,75 GB por fonte; divida gravações longas. CRF 15 pode gerar arquivos grandes conforme o conteúdo. Logs podem incluir nomes de dispositivos e caminhos locais; revise antes de compartilhar.

## Código-fonte e dependências

- `src/Program.cs`: ponto de entrada e metadados do executável.
- `src/RecorderForm.cs`: interface e controle de captura, mux, pausa e preferências em C#.
- `src/HotkeyForm.cs`: atalhos nativos e restauração da janela.
- `src/WasapiCapture.cs`: captura de áudio Windows, idêntica à v0.4.4.
- `assets/LillacCam.png`: ícone original fornecido pelo usuário; `.ico`: conversão para Windows, 7 tamanhos com transparência.
- `Compilar.cmd`, `Abrir.cmd`: compilação e lançamento; `LICENSE`: licença MIT do código original; `CHANGELOG.md`: histórico.
- FFmpeg e libx264 não distribuídos, sujeitos às próprias licenças: https://ffmpeg.org/legal.html. FFmpeg é uma dependência externa: obtenha-o pelo site oficial https://ffmpeg.org/download.html.

## Teste de aceitação da versão 0.5.1

A compilação e execução não foram realizadas no ambiente Linux de desenvolvimento. O usuário confirmou que a correção da bandeja funciona no Windows. Os testes abaixo continuam úteis em outras máquinas e após alterações.

1. Abra o executável e confira o nome, ícone, botão lilás, preferências e a ausência do console durante o uso.
2. Minimize, clique com o botão direito no ícone da bandeja e selecione Abrir gravador. Teste também o duplo clique durante uma gravação e enquanto pausado.
3. Grave 20 s sem áudio usando as configurações aprovadas. Compare a fluidez e a nitidez com a v0.4.4.
4. Grave MP4 com as duas fontes, faixas separadas desmarcadas; depois MKV com faixas separadas, conferindo os dispositivos e sincronização.
5. Grave, pause, aguarde Pausado, retome e pare. Confira se o período pausado não está no resultado. Teste o backup ligado/desligado e parar enquanto pausado.
6. Se falhar, conserve as partes e envie o `compilacao.log` ou `diagnostico_*.log` relevante. Mantenha a v0.4.4 disponível para uso.

## Contribuições

Sugestões e relatórios de problemas são bem-vindos na seção Issues do repositório. Inclua a versão do Windows, o método de captura e os passos para reproduzir o problema. Não publique gravações privadas nem logs sem revisar dados pessoais.

## Licença

O código original é disponibilizado sob a [licença MIT](LICENSE). FFmpeg/libx264 têm licenças próprias e não são incluídos neste pacote.
