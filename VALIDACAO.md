# Validação da versão 0.5

- Ícone original conferido byte a byte; ICO com 16, 24, 32, 48, 64, 128 e 256 pixels e transparência.
- `WasapiCapture.cs` conferido byte a byte contra o ZIP 0.4.4.
- Revisão estática dos fontes C# (delimitadores e tokens; não substitui compilação).
- Teste sintético dos filtros FFmpeg: H.264 30 FPS, dois trechos de 30 quadros; MKV com mix e duas faixas separadas, MP4 com mix único, ganho de microfone 50%. Em ambos os casos, a união manteve os 60 hashes de quadros decodificados idênticos aos de entrada e o número esperado de faixas de áudio. Os comandos foram testados diretamente no FFmpeg Linux, não pelo novo executável.
- Não foi possível compilar nem executar o C# nesta máquina (compilador ausente). Não houve teste de GUI, WASAPI, bandeja ou captura DirectX/GDI da versão 0.5 no Windows. A compilação é local pelo script Compilar.cmd.

## Validação da versão 0.5.1

- Revisão estática da interceptação de SC_MINIMIZE, do caminho alternativo de minimização, dos estados de visibilidade e da restauração direta.
- Captura WASAPI, ícones, licença e inicializador preservados byte a byte. As rotinas de gravação, pausa e união mantêm os mesmos comandos; apenas a chamada de minimização ao iniciar foi substituída.
- Não compilado nem executado no Windows neste ambiente. Testar restauração pelo menu e duplo clique em repouso, durante captura e em pausa, repetindo o ciclo de minimizar/restaurar. Verificar que os atalhos continuam ativos e que desmarcar a bandeja mantém a minimização normal pela barra de tarefas.
