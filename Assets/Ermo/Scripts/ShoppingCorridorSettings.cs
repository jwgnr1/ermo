using System;
using UnityEngine;

namespace Ermo
{
    // How a shopfront is dressed. The styles only change the facade; the shell,
    // the sign cabinet and the dark display window are shared.
    public enum ShoppingStoreStyle
    {
        Display = 0,
        Awning = 1,
        Poster = 2,
        Grille = 3
    }

    [Serializable]
    public sealed class ShoppingStoreVariation
    {
        public string name = "Loja";
        public ShoppingStoreStyle style = ShoppingStoreStyle.Display;
        public Color accent = new Color(1f, .30f, .20f);
        [Tooltip("0 = static neon; 1 = scanline; 2 = slow pulse.")]
        [Range(0, 2)] public int neonPattern;
        [Min(.5f)] public float neonIntensity = 2.2f;
        [Tooltip("Vitrines apagadas são o padrão. Marque para uma vitrine com luz quente.")]
        public bool lit;
    }

    // Every size, interval and variation of the procedural corridor lives here.
    // The scene points at Assets/Ermo/Settings/ShoppingCorridor.asset; tweak the
    // asset in the Inspector and press Play, no code changes required.
    [CreateAssetMenu(menuName = "Ermo/Shopping Corridor Settings")]
    public sealed class ShoppingCorridorSettings : ScriptableObject
    {
        public const float DefaultChunkLength = 12f;
        public const float DefaultHalfWidth = 7f;
        public const float DefaultCeilingHeight = 4.2f;

        [Header("Identidade")]
        [Tooltip("A mesma seed gera exatamente o mesmo corredor.")]
        public string seed = "shopping-1985";

        [Header("Módulos (metros)")]
        [Min(6f)] public float chunkLength = DefaultChunkLength;
        [Tooltip("Metade da largura caminhável do corredor. A fachada fica em x = ±halfWidth.")]
        [Min(4f)] public float halfWidth = DefaultHalfWidth;
        [Min(1f)] public float storeDepth = 4.2f;
        [Min(2.6f)] public float ceilingHeight = DefaultCeilingHeight;
        [Tooltip("Largura da parede/porta entre duas lojas do mesmo segmento.")]
        [Min(.8f)] public float dividerWidth = 1.6f;
        [Min(.18f)] public float pilasterWidth = .5f;
        [Min(1.2f)] public float escalatorWidth = 2.2f;
        [Range(.8f, 2.4f)] public float doorWidth = 1.05f;

        [Header("Geração (segmentos)")]
        [Min(1)] public int chunksAhead = 6;
        [Min(0)] public int chunksBehind = 4;
        [Tooltip("Uma escada rolante a cada N segmentos (N > M).")]
        [Min(2)] public int escalatorInterval = 6;
        [Tooltip("Uma porta entre lojas a cada M segmentos.")]
        [Min(1)] public int doorInterval = 2;
        [Tooltip("Um segmento especial (fliperama ou praça) a cada S segmentos. " +
            "Deve ser maior que escalatorInterval: especiais são os mais raros.")]
        [Min(3)] public int specialInterval = 18;
        public bool escalatorsOnBothSides = true;

        [Header("Variações de loja")]
        public ShoppingStoreVariation[] variations = DefaultVariations();

        [Header("Segundo andar")]
        [Tooltip("A escada rolante sobe para um segundo andar idêntico, sem portas.")]
        public bool upperFloor = true;
        [Tooltip("Altura do piso do segundo andar, acima do forro do térreo.")]
        [Min(3.2f)] public float upperFloorHeight = 4.7f;

        [Header("Portas interativas")]
        [Range(.2f, 2f)] public float doorOpenSeconds = .55f;
        [Tooltip("O batente tem pouco fundo, então a folha abre até quase 90°.")]
        [Range(70f, 100f)] public float doorOpenAngle = 92f;
        [Min(1.5f)] public float interactionRange = 2.8f;

        [Header("Corredor em L e cinema")]
        [Min(4f)] public float lCorridorLength = 9f;
        [Min(2f)] public float lCorridorWidth = 2.8f;
        [Min(2.2f)] public float lCorridorHeight = 3.1f;
        [Min(8f)] public float cinemaWidth = 13f;
        [Min(8f)] public float cinemaDepth = 16f;
        [Min(3f)] public float cinemaHeight = 4.8f;

        [Header("Salas de cinema — anomalia e tela")]
        [Tooltip("Ligado: cada porta leva a uma sala normal ou anômala. Desligado: nenhuma porta vira saída.")]
        public bool cinemaEnabled = true;
        [Tooltip("Chance, por porta, de a sala ser anômala. A mesma seed repete as mesmas salas.")]
        [Range(0f, 1f)] public float cinemaAnomalyChance = .14f;
        [Tooltip("Quantidade de imagens de câmera de segurança geradas (mínimo 5).")]
        [Min(5)] public int securityFeedCount = 5;
        [Tooltip("Opcional. Se tiver 5 ou mais texturas, substitui as imagens geradas.")]
        public Texture2D[] securityFeedTextures = new Texture2D[0];
        [Min(0f)] public float cinemaGlitchIntensity = 1f;
        [Tooltip("Distância (m) em que a fresta começa a ser perceptível. Mais perto, ela abre.")]
        [Min(.5f)] public float cinemaCrackVisibleDistance = 4.5f;
        [Tooltip("Largura visual da fresta (m). Pode ser menor que a abertura física.")]
        [Min(.1f)] public float cinemaCrackWidth = .62f;
        [Tooltip("Altura visual da fresta (m).")]
        [Min(.5f)] public float cinemaCrackHeight = 2f;
        [Tooltip("Abertura física na parede (m). Precisa ser maior que o diâmetro do jogador.")]
        [Min(.8f)] public float cinemaSlitWidth = 1.2f;
        [Min(1.8f)] public float cinemaSlitHeight = 2.2f;
        [Tooltip("Tempo máximo de espera pelo carregamento assíncrono antes de ativar a cena.")]
        [Min(1f)] public float cinemaPreloadSeconds = 8f;

        [Header("Corredor de transição")]
        [Min(4f)] public float cinemaTransitionLength = 12f;
        [Min(1.6f)] public float cinemaTransitionWidth = 3.2f;
        [Min(2.4f)] public float cinemaTransitionHeight = 3.2f;
        [Tooltip("Cena carregada enquanto o jogador atravessa o corredor de transição.")]
        public PhaseDestination cinemaNextPhase = new PhaseDestination();

        [Header("Iluminação")]
        [Min(2f)] public float lightSpacing = 6f;
        public Color lightColor = new Color(1f, .89f, .70f);
        [Min(0f)] public float lightIntensity = 1.15f;
        [Min(1f)] public float lightRange = 15f;
        [Tooltip("Luz fria das luminárias entre as lojas.")]
        public Color fillLightColor = new Color(.80f, .90f, 1f);

        [Header("Neon e materiais")]
        public Color doorAccent = new Color(.92f, .56f, .20f);
        public Color trimAccentA = new Color(1f, .24f, .58f);
        public Color trimAccentB = new Color(.16f, .78f, 1f);
        public Color signBoardColor = new Color(.075f, .07f, .085f);

        [Header("Atmosfera")]
        public bool fogInCorridor = true;
        public Color fogColor = new Color(.095f, .085f, .105f);
        [Range(0f, .2f)] public float fogDensity = .025f;

        [Header("Pool")]
        [Min(0)] public int poolPadding = 1;

        public float BayWidth => Mathf.Max(1.5f, (chunkLength - dividerWidth) * .5f);
        public float OuterWallX => halfWidth + storeDepth;
        public float UpperFloorY => Mathf.Max(ceilingHeight + .45f, upperFloorHeight);
        public float RampTopY => upperFloor
            ? UpperFloorY
            : Mathf.Max(1.2f, Mathf.Min(ceilingHeight - 1.05f, 3.3f));
        public int PoolSize => Mathf.Max(2, chunksAhead + chunksBehind + 1 + poolPadding);
        public int WindowSize => chunksAhead + chunksBehind + 1;

        public void Validate()
        {
            seed = string.IsNullOrWhiteSpace(seed) ? "shopping-1985" : seed.Trim();
            chunkLength = Mathf.Max(6f, chunkLength);
            halfWidth = Mathf.Max(4f, halfWidth);
            storeDepth = Mathf.Max(1f, storeDepth);
            ceilingHeight = Mathf.Max(2.6f, ceilingHeight);
            dividerWidth = Mathf.Clamp(dividerWidth, .8f, chunkLength - 3f);
            pilasterWidth = Mathf.Clamp(pilasterWidth, .18f, dividerWidth);
            escalatorWidth = Mathf.Clamp(escalatorWidth, 1.2f, halfWidth - 1f);
            doorWidth = Mathf.Clamp(doorWidth, .8f, dividerWidth - .2f);
            chunksAhead = Mathf.Max(1, chunksAhead);
            chunksBehind = Mathf.Max(0, chunksBehind);
            poolPadding = Mathf.Max(0, poolPadding);
            lightSpacing = Mathf.Max(2f, lightSpacing);
            lightRange = Mathf.Max(1f, lightRange);
            fogDensity = Mathf.Clamp(fogDensity, 0f, .2f);
            if (doorInterval >= escalatorInterval)
            {
                doorInterval = Mathf.Max(1, escalatorInterval - 1);
                Debug.LogWarning("Shopping corridor: a porta precisa ser mais frequente que a escada; " +
                    "doorInterval foi ajustado para " + doorInterval + ".");
            }
            // Rare specials sit above escalators in the frequency ladder:
            // doors > escalators > arcade / food court.
            specialInterval = Mathf.Max(escalatorInterval + 1, specialInterval);
            upperFloorHeight = Mathf.Max(ceilingHeight + .45f, upperFloorHeight);
            doorOpenSeconds = Mathf.Max(.2f, doorOpenSeconds);
            doorOpenAngle = Mathf.Clamp(doorOpenAngle, 70f, 100f);
            interactionRange = Mathf.Max(1.5f, interactionRange);
            lCorridorLength = Mathf.Max(4f, lCorridorLength);
            lCorridorWidth = Mathf.Max(2f, lCorridorWidth);
            lCorridorHeight = Mathf.Max(2.2f, lCorridorHeight);
            cinemaWidth = Mathf.Max(8f, cinemaWidth);
            cinemaDepth = Mathf.Max(8f, cinemaDepth);
            cinemaHeight = Mathf.Max(3f, cinemaHeight);
            cinemaAnomalyChance = Mathf.Clamp01(cinemaAnomalyChance);
            securityFeedCount = Mathf.Max(5, securityFeedCount);
            if (securityFeedTextures == null) securityFeedTextures = new Texture2D[0];
            cinemaGlitchIntensity = Mathf.Max(0f, cinemaGlitchIntensity);
            cinemaCrackVisibleDistance = Mathf.Max(.5f, cinemaCrackVisibleDistance);
            cinemaCrackWidth = Mathf.Max(.1f, cinemaCrackWidth);
            cinemaCrackHeight = Mathf.Max(.5f, cinemaCrackHeight);
            cinemaSlitWidth = Mathf.Max(.8f, cinemaSlitWidth);
            cinemaSlitHeight = Mathf.Max(1.8f, cinemaSlitHeight);
            cinemaPreloadSeconds = Mathf.Max(1f, cinemaPreloadSeconds);
            cinemaTransitionLength = Mathf.Max(4f, cinemaTransitionLength);
            cinemaTransitionWidth = Mathf.Max(1.6f, cinemaTransitionWidth);
            cinemaTransitionHeight = Mathf.Max(2.4f, cinemaTransitionHeight);
            if (cinemaNextPhase == null) cinemaNextPhase = new PhaseDestination();
            if (string.IsNullOrWhiteSpace(cinemaNextPhase.scenePath))
                cinemaNextPhase.scenePath = PhaseDestination.SitioScene;
            if (variations == null || variations.Length < 3)
            {
                variations = DefaultVariations();
                Debug.LogWarning("Shopping corridor: são necessárias pelo menos três variações de loja; " +
                    "as variações padrão foram restauradas.");
            }
            for (int i = 0; i < variations.Length; i++)
            {
                if (variations[i] == null) variations[i] = new ShoppingStoreVariation();
                variations[i].name = string.IsNullOrWhiteSpace(variations[i].name)
                    ? "Loja " + (i + 1) : variations[i].name;
                variations[i].neonIntensity = Mathf.Max(.5f, variations[i].neonIntensity);
            }
        }

        public static ShoppingStoreVariation[] DefaultVariations() => new[]
        {
            new ShoppingStoreVariation
            {
                name = "Vermelho", style = ShoppingStoreStyle.Display,
                accent = new Color(.92f, .22f, .18f), neonPattern = 0, neonIntensity = 2.2f
            },
            new ShoppingStoreVariation
            {
                name = "Azul", style = ShoppingStoreStyle.Awning,
                accent = new Color(.16f, .36f, .92f), neonPattern = 0, neonIntensity = 2f
            },
            new ShoppingStoreVariation
            {
                name = "Amarelo", style = ShoppingStoreStyle.Poster,
                accent = new Color(1f, .74f, .12f), neonPattern = 1, neonIntensity = 2.1f
            },
            new ShoppingStoreVariation
            {
                name = "Sépia", style = ShoppingStoreStyle.Grille,
                accent = new Color(.78f, .62f, .38f), neonPattern = 2, neonIntensity = 1.6f
            }
        };

        private void OnValidate() => Validate();
    }
}
