# Histórico de versões

## 0.2 — 2026-11-27
- Novo padrão de qualidade: ultrafast, CRF 18, 1080p / 30 FPS / MKV.
- Modo Muito alta (CRF 15) e Detalhada (superfast, CRF 18).
- Mantidos os dois perfis anteriores para comparação e compatibilidade.
- Opção de resolução nativa sem redimensionamento e filtro bicúbico para saída com dimensões escolhidas.
- Mantidos os caminhos de captura DirectX/GDI, as duas threads e o fluxo de gravação e parada.
- Código-fonte licenciado sob MIT; documentação e histórico de versões adicionados.

## 0.1
- Captura inicial DirectX/GDI, H.264, MKV/MP4, interface WinForms e logs.

## 0.3 — Áudio e preferências (experimental)

- Preserva os comandos de captura, filtros, presets, CRFs e duas threads da v0.2.
- Perfil inicial Muito alta (CRF 15), Full HD, 30 FPS, MKV.
- Áudio do computador e microfone padrão via WASAPI, ativados sob escolha do usuário.
- Modo mix ou mix + duas faixas individuais, união AAC sem recodificar o vídeo.
- Arquivos temporários mantidos quando há falha ou aviso de áudio.
- Preferências locais, contador de sessão e estimativa de MB/min.
- Código WASAPI em C# sob MIT, compilado pelo Windows PowerShell.
- Testes de mux com FFmpeg em Linux; captura/GUI e sincronização pendentes de teste Windows.

## 0.4 — Controles e atalhos (experimental)

- Atalhos globais configuráveis de início e parada, com detecção de conflito.
- Ícone na bandeja com menu, minimização opcional e retorno ao concluir.
- Volume de 0–100% por fonte aplicado às faixas individuais e ao mix na finalização.
- Preferências de volume, atalhos e bandeja salvas junto às anteriores.
- Mantidos o comando de vídeo, o WASAPI, o CRF 15 padrão e a licença MIT.
- Replay instantâneo fora do escopo, conforme solicitado.
- Interface e atalhos pendentes de teste em Windows.

## 0.4.1 — Pausa e correção da bandeja (experimental)

- Atalho global de pausa/retomada configurável (Ctrl + Shift + F8 por padrão), botão e menu da bandeja.
- Pausa por trechos; união final sem recodificar; contador acumulado sem tempo de pausa.
- Restauração da janela via WinForms e SW_RESTORE, protegida do evento de minimização.
- Mantidos o comando de captura, WASAPI, preferências anteriores, perfil CRF 15 e licença MIT. Sem replay instantâneo.
- Teste sintético de concat em MKV e MP4 com três faixas AAC; imagens decodificadas idênticas. MP4 apresentou avisos de timestamps de áudio. GUI, atalhos e sincronização real aguardam Windows.

## 0.4.2 — Backup opcional e bandeja (experimental)
- Retenção de trechos de pausa configurável e persistente; padrão desmarcado.
- Limpeza apenas dos trechos da sessão após união bem-sucedida; preservação em caso de falha.
- Restauração pelo ícone e menu conectada diretamente a eventos C# com timer WinForms.
- Sem alterações no motor de captura, áudio, pausa ou concatenação.
- Pausa e MP4 da v0.4.1 validados pelo usuário; nova GUI e limpeza pendentes de teste em Windows.


## v0.4.3 — Diagnóstico de áudio e seleção de saída

- Botão **Saída de áudio...** lista os dispositivos de reprodução ativos e permite escolher a saída do jogo. Padrão do Windows mantém o comportamento anterior. A escolha fica salva e só muda entre sessões. Se o dispositivo selecionado estiver desconectado, selecione outro antes de gravar.
- O arquivo `diagnostico_...wasapi.log` registra nome do dispositivo realmente aberto, ganho e quantidade de quadros em pacotes sem flag SILENT (não comprova conteúdo audível).
- MP4 recebe nomes via `handler_name`, além de `title` para MKV. O vídeo, a mixagem, o microfone, a pausa e a bandeja não foram alterados.
- Teste primeiro com apenas áudio do computador, microfone desmarcado, saída correta e ganho 100%. Depois ative microfone e faixas separadas. Se persistir, envie o log WASAPI e informe a saída usada pelo jogo. Não foi possível executar ou compilar o código C#/PowerShell em Windows neste ambiente.

## 0.4.4 — Aviso MKV e seleção de entrada

- Aviso de faixas separadas apenas MKV; MP4 com mix recomendado.
- Seleção e persistência da entrada de áudio WASAPI, mantendo a seleção de saída.
- Sem alterações no motor de vídeo, mux, pausa ou backup.
- Testes de interface e WASAPI pendentes no Windows.

## 0.5 — LillacCam (migração experimental)

- Novo nome LillacCam e ícone oficial fornecido pelo usuário, preservado em PNG e convertido para ICO de 16 a 256 px. Ícone incorporado na compilação, usado também na janela e na bandeja.
- Interface WinForms migrada integralmente de PowerShell para C#; o executável é gerado localmente via compilador do .NET Framework 4.x. Não há PowerShell no novo fluxo. O FFmpeg permanece uma dependência separada.
- Botão Iniciar agora usa #BD91F1 com texto escuro. Era o único botão vermelho na versão 0.4.4.
- Atalhos, seleção de entrada/saída, ganhos, aviso de faixas separadas apenas MKV, pausa/retomada, backup opcional, configurações e contador portados para C#.
- Comandos de captura FFmpeg preservados; arquivo WasapiCapture.cs mantido byte a byte. Processamento de áudio e concatenação portados sem mudança intencional de filtros e codecs.
- Preferências da versão anterior importadas quando ainda não existe settings.json do LillacCam. As gravações antigas não são movidas.
- Nova tentativa de correção da bandeja: minimização diferida e normalização do estado da janela enquanto oculta; restauração em C# após o menu fechar. Ainda requer teste em Windows.
- Não inclui replay instantâneo. Licença MIT mantida.
- A migração foi revisada estaticamente, mas não compilada neste ambiente Linux (sem compilador C#); `Compilar.cmd` produz o EXE no Windows. Ainda não há binário pré-compilado nem testes reais de captura nesta versão.

## 0.5.1 — Correção da bandeja

- Minimização interceptada antes de ocultar; início da captura usa o mesmo fluxo.
- Restauração direta pelo menu e pelo duplo clique, sem temporizador.
- Proteção contra pedidos antigos de ocultação e log de diagnóstico em `%LOCALAPPDATA%\LillacCam\bandeja.log`.
- Motor FFmpeg, WASAPI, qualidade, atalhos, pausa, preferências, backup, identidade e licença preservados.
- Compilação e teste da janela no Windows ainda pendentes.
