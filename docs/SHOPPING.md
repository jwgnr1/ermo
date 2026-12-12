# Shopping 1985

## O cenário

`Assets/Ermo/Scenes/Shopping.unity` é uma fase independente: abra a cena e aperte **Play**. Ela parte do conceito de um shopping americano de 1985 — corredor central, praça de alimentação, fliperama, escadas rolantes cruzadas e vitrines apagadas — e não depende de cena anterior, cena posterior ou conteúdo salvo.

O shopping ocupa **52 × 92 m**: piso térreo em `y = 0`, galeria superior em `y = 4,7` e cobertura em `y = 8,9`. O eixo principal vai de `z = −46` (cinema) a `z = +46` (praça de alimentação), com 26 m para cada lado do corredor.

Tudo é gerado em tempo de execução: formas, texturas, placas luminosas, luzes e quase todo o áudio. A única exceção é a música de fundo, um arquivo importado que toca como rádio distante do shopping. O plano é determinístico (`ShoppingLayout`, seed `shopping-1985`), então a mesma cena é construída sempre com as mesmas 16 lojas, nas mesmas posições.

**Não existe texto em lugar nenhum do cenário.** As placas, letreiros e avisos são caixas e painéis iluminados, sem letras: fachadas com moldura de neon, placas suspensas de dupla face, marquises e o painel da praça de alimentação continuam acesos, mas vazios.

## Como jogar

| Tecla / controle | Ação |
| --- | --- |
| **W A S D** / **analógico esquerdo** | Andar |
| **Shift esquerdo** / **LB** | Correr |
| **Espaço** / **A** | Pular |
| **Mouse** / **analógico direito** | Olhar ao redor |
| **E** / **X** | Interagir (portas e saída do cinema) |
| **Esc**, **F1** ou **Start** | Abrir opções |
| **H** / **Y** | Mostrar ou ocultar as dicas |

No menu, o **direcional** (ou o analógico esquerdo) navega, **A** confirma, **B** ou **Start** volta. As setas do teclado também funcionam. O menu pausa o movimento, ajusta o volume e liga/desliga o enquadramento 4:3 da captura digital. Os avisos e prompts na tela trocam sozinhos entre teclas e botões conforme o dispositivo usado por último — pegue o controle e eles passam a mostrar **A**, **X**, **Start**; volte ao teclado e reaparecem **Espaço**, **E**, **Esc**.

## O que existe no lugar

- **Átrio central** — escultura luminosa, quiosque de informações, relógio, bancos, jardineiras, palmeiras e telefone público.
- **Cinema** — marquise ao sul, com painel de neon e bilheteria.
- **Duas escadas rolantes cruzadas** — uma sobe do lado leste para a galeria oeste e outra do lado oeste para a galeria leste, ambas no miolo do átrio.
- **Galerias superiores** — passarelas com guarda-corpo, neon contínuo e vitrines de dois pavimentos.
- **16 lojas** — oito no térreo e oito na galeria: discos, moda, doces, sapatos, eletrônicos, livraria, brinquedos, perfumaria, tecidos, móveis. Duas delas estão fora do padrão: **LOJA 13** e **VITRINE VAZIA**, com interior desligado e placa apagada.
- **Fliperama** — carpete gráfico, gabinetes com telas emissivas, pinballs, grades de neon no piso e no teto.
- **Praça de alimentação** — no piso superior ao norte, com os balcões **PIZZA 85**, **SORVETE** e **CAFÉ**, mesas de tampo xadrez, luminárias pendentes e um grande painel iluminado.
- **Corredor procedural** — a parede norte se abre num portal luminoso para um corredor infinito de lojas, escadas rolantes e portas geradas em segmentos.

## Construção e estilo

`ShoppingWorld` roda com `[DefaultExecutionOrder(-200)]` e monta a geometria antes de qualquer outro script. O trabalho é dividido entre `ShoppingGeometry` e seus parciais:

| Arquivo | Conteúdo |
| --- | --- |
| `ShoppingGeometry.cs` | materiais, texturas procedurais, primitivas, placas, luzes e ordem de montagem |
| `ShoppingGeometry.Shell.cs` | lajes, paredes, forros, cobertura, guarda-corpos, colunas e escadas |
| `ShoppingGeometry.Stores.cs` | as 16 fachadas, toldos, interiores, manequins e vitrines |
| `ShoppingGeometry.Atrium.cs` | escultura, quiosque, relógio, cinema, bancos, jardineiras |
| `ShoppingGeometry.Amenities.cs` | fliperama, praça de alimentação e luminárias |

Dois shaders próprios ficam em `Assets/Ermo/Resources/Ermo/`:

- **`MallSurface`** — superfície iluminada com luz adicional da URP, emissão, modos de UV e reflexo de neon falso.
- **`MallNeon`** — tubo e painel HDR sem iluminação, com padrões animados.

O âmbar e o magenta dominam o térreo; azul e rosa marcam o piso superior. As vitrines fechadas ficam escuras de propósito, e o contraste com o neon é o que dá o ar de shopping fora de hora.

O antigo corredor de serviço a oeste foi removido; o vão que ele deixava na parede oeste foi fechado com a mesma alvenaria do mall. O reboco manchado, o concreto aparente e a luz fria desse antigo anexo foram reaproveitados nos corredores atrás das portas do corredor procedural.

## Corredor procedural infinito

O shopping continua para o norte por um corredor que não termina. A parede norte do mall é dividida em volta de um portal de 14 m; a partir dele, um pool fixo de 12 segmentos de 12 m é reposicionado e reconfigurado conforme o jogador caminha. Nenhuma geometria é criada ou destruída em movimento: o pool é montado uma vez e apenas troca de índice, de materiais compartilhados e de filhos ativos.

A geração é determinística: o índice absoluto do segmento e a `seed` decidem os eventos e as variações de loja. Cada segmento tem duas vitrines por lado; o vão central entre elas recebe um pilar, uma porta ou uma escada rolante. Por padrão há uma porta a cada 2 segmentos e uma escada a cada 6; porta e escada nunca ocupam o mesmo vão. As portas são visivelmente mais frequentes. Quatro fachadas low poly (vitrine, toldo, painel de cartaz e vitrine com grade) usam a paleta vermelho, azul, amarelo e sépia, com letreiros emissivos e vitrines apagadas. Atrás do pool, duas cortinas escuras fecham a vista e a neblina entra quando o jogador cruza o portal.

| Arquivo | Papel |
| --- | --- |
| `ShoppingCorridorSettings.cs` | ScriptableObject com todos os tamanhos, frequências, variações, luzes e neblina |
| `ShoppingCorridorPlan.cs` | plano puro e determinístico de um segmento: eventos, lados e variações |
| `ShoppingCorridorBuilder.cs` | monta os módulos low poly, materiais, texturas, luzes e reusa tudo por pooling |
| `ShoppingCorridorWorld.cs` | janela de streaming, reciclagem do pool, cortinas, neblina e estatísticas |
| `ShoppingWorld.cs` | abre o portal na parede norte e inicia o corredor depois do jogador |
| `ShoppingGeometry.Shell.cs` | parede norte dividida, verga, moldura neon e placa vazia do portal |

### Parâmetros

Abra **`Assets/Ermo/Settings/ShoppingCorridor.asset`** no Inspector e aperte **Play**. O asset é criado/atualizado por **Ermo → Build Shopping Scene**; se ele não existir, o runtime usa os padrões. Todos os valores abaixo são editáveis sem tocar em código.

| Parâmetro | Padrão | Efeito |
| --- | --- | --- |
| `seed` | `shopping-1985` | mesma seed, mesmo corredor |
| `chunkLength` | 12 m | comprimento de um segmento |
| `halfWidth` | 7 m | metade da largura caminhável (o portal acompanha) |
| `storeDepth` | 4,2 m | profundidade aparente das vitrines |
| `ceilingHeight` | 4,2 m | altura do forro |
| `dividerWidth` | 1,6 m | vão central entre as duas vitrines |
| `pilasterWidth` | 0,5 m | pilar modular nas juntas |
| `escalatorWidth` | 2,2 m | largura da rampa decorativa |
| `doorWidth` | 1,05 m | largura da folha da porta |
| `chunksAhead` | 6 | segmentos prontos à frente |
| `chunksBehind` | 4 | segmentos mantidos atrás |
| `poolPadding` | 1 | folga extra do pool |
| `escalatorInterval` | 6 | uma escada a cada N segmentos |
| `doorInterval` | 2 | uma porta a cada M segmentos (M < N) |
| `escalatorsOnBothSides` | ligado | evento nos dois lados ou só num lado |
| `variations` | 4 | fachada, cor, padrão de neon e vitrine acesa/apagada |
| `lightSpacing` | 6 m | uma luminária a cada X metros |
| `lightIntensity` / `lightRange` | 1,15 / 15 m | intensidade e alcance das luzes |
| `lightColor` / `fillLightColor` | quente / frio | alternância de temperatura das luminárias |
| `doorAccent`, `trimAccentA/B` | laranja, magenta, ciano | neons de porta, pilar e fita |
| `fogInCorridor`, `fogColor`, `fogDensity` | ligado, cinza-escuro, 0,025 | neblina que esconde o fim do corredor |

Para mudar a frequência dos eventos basta editar os intervalos: `doorInterval` precisa continuar menor que `escalatorInterval` (o `Validate` corrige e avisa). Para criar uma nova fachada, acrescente uma entrada em `variations`; para mudar o comprimento do módulo, edite `chunkLength` e o pool se ajusta sozinho.

## Salas de cinema

Toda porta do corredor leva a uma sala de cinema. O backstage compartilhado (duas variantes em L, montadas uma única vez longe do corredor) abriga uma sala por variante; ao entrar por uma porta, a sala escolhida é reconfigurada para aquela porta. Assim o pool continua fixo e não existe criação/destruição de salas enquanto o jogador anda.

Cada porta resolve sua sala de forma determinística a partir da `seed`, do índice do segmento e do lado:

- **normal (maioria)** — o telão mostra uma gravação de câmera de segurança do shopping (corredor, lojas, escadas rolantes, fliperama ou praça de alimentação), granulada e dessaturada. O vão atrás da tela está preenchido por um bloqueio sólido: não há saída.
- **anômala (raras)** — a mesma sala, mas o telão ganha glitch, ruído, pixelização e separação de cor. Só de perto aparece uma fresta vertical; a tela recorta esse trecho e revela o corredor de transição atrás. O bloqueio é removido e a fresta pode ser atravessada.

A chance é `cinemaAnomalyChance` (14% por porta por padrão). O mesmo `seed` reproduz exatamente as mesmas salas anômalas; mudar a seed muda quais portas são saídas.

Para voltar ao corredor principal sem atravessar a fresta, o backstage tem **uma única porta**, a mesma por onde o jogador entrou: uma folha de aço de altura inteira no início do L, com moldura neon vermelha, marcador âmbar e uma faixa de luz vermelha no chão. O jogador chega logo à frente dela; basta virar-se e olhar. O aviso `E voltar ao corredor` aparece ao mirar, e o `ShoppingCorridorUse` também aceita foco por proximidade (até `interactionRange`), então não é preciso acertar o cursor no painel. As paredes do L usam o reboco manchado, o concreto aparente e a luz fria do antigo corredor de serviço do shopping.

O corredor atrás de cada porta (o vão antes do fade) é um trecho do mesmo corredor de serviço: paredes manchadas, piso de concreto, teto baixo, tubo frio e um cano aparente. A parede externa do módulo se abre nesse vão, e o corredor continua para além dela até apagar numa extremidade escura — não há mais parede branca nem preta à vista. O fade para o backstage acontece antes de o jogador alcançar o fim.

### Atalho de debug

Para ir direto à porta de uma sala anômala, sem procurar pelo corredor:

- **F8** durante o jogo.
- Menu de pausa → **Debug: porta da sala anômala (F8)**.
- No editor: **Ermo → Debug → Ir para a Porta da Sala de Cinema Anômala (F8)**.
- No código: `ShoppingWorld.DebugEnterAnomalousCinema()` ou `ShoppingCorridorWorld.DebugEnterCinema(inicio, lado, anomala)`.

O atalho procura a porta anômala determinística mais próxima a partir do segmento atual (ou do `inicio` informado), coloca o jogador no corredor em frente a ela e já abre a folha, deixando o vão de serviço à vista. A sala não é atravessada pelo atalho: entra-se pela porta, como no jogo normal. O feed e a variante da sala continuam determinísticos.

Ao atravessar a fresta, o jogador entra num corredor de transição de 12 m. No fundo dele há um portal que funciona como indicador de pré-carregamento: começa como estática e vai clareando até mostrar uma imagem limpa quando a próxima fase terminou de carregar. Nesse momento o jogador é levado à próxima cena com um fade curto, sem tela de loading.

| Arquivo | Papel |
| --- | --- |
| `ShoppingCinemaRoom.cs` | lógica da sala: lê `isAnomaly`, liga/desliga bloqueio, gatilho e transição |
| `ShoppingCinemaScreen.cs` | apresentação do telão: feed, glitch e fresta por distância |
| `ShoppingCinemaTransition.cs` | corredor de transição, progresso do pré-carregamento e ativação da próxima fase |
| `ShoppingCinemaFeeds.cs` | gera as cinco imagens de câmera de segurança e a prévia do portal |
| `ShoppingCinemaSlit.cs` / `ShoppingCinemaExitTrigger.cs` | gatilhos da fresta e do fim do corredor (com fallback por posição) |
| `Resources/Ermo/MallCinema.shader` | base única do telão normal/anômalo e do portal de pré-carregamento |

### Parâmetros do cinema

Todos ficam em `Assets/Ermo/Settings/ShoppingCorridor.asset`, sem valores fixos no código:

| Parâmetro | Padrão | Efeito |
| --- | --- | --- |
| `cinemaEnabled` | ligado | desliga as salas e as saídas |
| `cinemaAnomalyChance` | 0,14 | chance por porta de a sala ser anômala |
| `securityFeedCount` | 5 | quantas imagens de segurança gerar (mínimo 5) |
| `securityFeedTextures` | vazio | lista opcional de texturas (5+) que substitui as geradas |
| `cinemaGlitchIntensity` | 1 | intensidade do glitch nas salas anômalas |
| `cinemaCrackVisibleDistance` | 4,5 m | distância em que a fresta começa a aparecer |
| `cinemaCrackWidth` / `cinemaCrackHeight` | 0,62 / 2 m | tamanho visual da fresta |
| `cinemaSlitWidth` / `cinemaSlitHeight` | 1,2 / 2,2 m | abertura física atravessável |
| `cinemaPreloadSeconds` | 8 s | espera máxima pelo carregamento assíncrono |
| `cinemaTransitionLength` | 12 m | comprimento do corredor de transição |
| `cinemaTransitionWidth` / `Height` | 3,2 / 3,2 m | seção do corredor de transição |
| `cinemaNextPhase` | `Sitios.unity` | cena pré-carregada e destino da saída |

As imagens de segurança são geradas em tempo de execução (320×200, ponto, sem letras) porque isso é determinístico, não depende de captura ao vivo e mantém o MVP leve. O shader aplica grão, scanlines, dessaturação e o glitch; as salas normais e anômalas usam exatamente o mesmo material base, mudando só glitch, fresta e o bloqueio físico.

## Áudio

`ShoppingAudio` monta a ambiência na inicialização. A música de fundo é o único som importado (`Resources/Ermo/ShoppingRadio.ogg`, mono, convertido do original): toca em loop, com volume baixo e filtro passa-baixa em 1 kHz, como caixas de som de rádio distantes no salão. O resto é sintetizado: ruído de ar-condicionado, zumbido 3D junto às escadas rolantes, bipes do fliperama, murmúrio da praça e passos com variação de altura. O volume do menu controla a mixagem inteira, e os passos param quando o jogo pausa ou o jogador está no ar.

## Câmera e interface

A cena reutiliza a captura digital do projeto: `FirstPersonWalker` para o corpo, `PixelDisplay` + `CyberShotProfile` para o enquadramento 480 linhas com vinheta leve, grão discreto e bloom. Um `Volume` de bloom próprio (`Assets/Ermo/Settings/ShoppingBloom.asset`, camada 31, prioridade 200) deixa o neon brilhar sem estourar o resto da imagem. A abertura tem fade de 2,4 s e as dicas aparecem nos primeiros 16 s.

## Testes

**Ermo → Validate Shopping Layout** confere o plano determinístico, as 16 lojas, as duas escadas, as posições de spawn/átrio/praça, os dois shaders e a lista de cenas do build. Também valida o corredor: pelo menos três variações, intervalos de porta e escada, ausência de sobreposição, determinismo por seed, pool grande o suficiente e mudança de plano ao alterar os intervalos.

**Ermo → Build Shopping Scene** regrava `Shopping.unity`, o perfil de bloom e `EditorBuildSettings.asset` com o Shopping em primeiro lugar.

Em uma cópia isolada do projeto (o editor aberto segura o projeto original):

```
Unity -batchmode -projectPath <copia> -executeMethod Ermo.Editor.ShoppingValidation.RunBatch -logFile <log>
```

O teste em Play Mode verifica spawn livre, subida real pelas escadas rolantes, piso da galeria, câmera de captura, música abafada, ambiência, volume de bloom e ausência de qualquer texto no cenário. No corredor, confere que o portal norte está livre, que o pool tem tamanho fixo, que o streaming mantém a janela cheia, que o piso existe a 30 segmentos de distância, que os segmentos antigos são reciclados sem criar novos objetos e que a neblina liga dentro e desliga no mall. Nas salas de cinema, confere as cinco imagens de segurança, o determinismo da flag `isAnomaly`, a entrada de debug forçando a sala anômala, o bloqueio sólido da sala normal, a fresta aberta e revelada por distância na sala anômala, o piso do corredor de transição e o portal de pré-carregamento. Sem `-nographics`, também grava capturas de inspeção em `Logs/ErmoShopping*.png` — entrada, átrio, fliperama, praça de alimentação, corredor procedural, cinema normal, cinema anômalo, backstage e a porta de entrada/saída. As capturas usam `RenderPipeline.SubmitRenderRequest`, que é o caminho suportado pela URP; `Camera.Render()` devolve quadros fora de sincronia com a cena. Elas mostram o render cru, sem a exposição automática da câmera digital, e por isso aparecem mais escuras do que o jogo.

### Próximos passos sugeridos

- Dar função às escadas: subir um andar, trocar de cenário ou servir de âncora para um evento.
- Reservar variações especiais de segmento (fliperama, praça de alimentação, loja rara) usando o mesmo `ShoppingCorridorPlan`.
- Rebase de origem flutuante para caminhadas muito longas, como em `AtacarejoWorld`.
- Combinar módulos repetidos em malhas maiores (ou LOD) se o pool de 12 segmentos pesar em máquinas antigas.
- Camada de áudio do corredor: passos e zumbido das escadas próprios do corredor, reaproveitando `ShoppingAudio`.
- Cinema: projetar um vídeo curto real (ou uma câmera ao vivo do corredor) em vez das imagens geradas; hoje o feed é procedural para manter o MVP determinístico.
- Cinema: substituir a prévia genérica do portal por uma câmera real da próxima cena depois que o carregamento assíncrono estiver pronto.
