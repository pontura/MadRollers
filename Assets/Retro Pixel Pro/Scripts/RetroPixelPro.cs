using UnityEngine;
using System.Collections;
using System.Collections.Generic;


namespace AlpacaSound.RetroPixelPro
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("Image Effects/Custom/Retro Pixel Pro")]
    public class RetroPixelPro : MonoBehaviour
    {

        /// <summary>
        /// The resolution of the pixelated image can be set in two ways.
        /// Either by setting absolute values (ConstantResolution)
        /// or by setting the pixel size (ConstantPixelSize).
        /// </summary>
        public ResolutionMode resolutionMode = ResolutionMode.ConstantPixelSize;

        /// <summary>
        /// The resolution of the pixelated image.
        /// X = width, Y = height.
        /// Only used if resolution mode is ResolutionMode.ConstantResolution.
        /// </summary>
        public Vector2Int resolution = new Vector2Int(Screen.width, Screen.height);

        /// <summary>
        /// Size of the pixels in the pixelated image.
        /// Only used if resolution mode is ResolutionMode.ConstantPixelSize.
        /// </summary>
        public int pixelSize = 1;

        /// <summary>
        /// Coloring dither amount.
        /// Clamped in the range [0, 1]
        /// </summary>
        public float dither = 1;

        /// <summary>
        /// Alpha of the colorization.
        /// Clamped in the range [0, 1]
        /// </summary>
        public float opacity = 1;

        /// <summary>
        /// Contains palette and pre-computed color data.
        /// </summary>
        public Colormap colormap;

        // ---- MadRollers: efecto CRT (monitor de tubo) ----
        // Apagado por defecto: lo prende GameCamera para la cámara del juego (Data.useCRT).
        [Header("CRT (MadRollers)")]
        public bool crt = false;
        [Tooltip("Abombado de la pantalla. 0 = plana")]
        [Range(0f, 0.3f)] public float crtCurvature = 0.06f;
        [Tooltip("Intensidad de las líneas horizontales")]
        [Range(0f, 1f)] public float crtScanlines = 0.35f;
        [Tooltip("Cantidad aproximada de líneas en pantalla (240 = TV de los 80s/90s)")]
        [Range(120f, 480f)] public float crtScanlineCount = 240f;
        [Tooltip("Intensidad de la grilla de fósforo RGB")]
        [Range(0f, 1f)] public float crtMask = 0.15f;
        [Tooltip("Oscurecimiento de los bordes")]
        [Range(0f, 1f)] public float crtVignette = 0.35f;
        [Tooltip("Desfase de color en los bordes, en píxeles. 0 = sin desfase")]
        [Range(0f, 4f)] public float crtAberration = 0.8f;
        [Tooltip("Compensa el brillo que se pierde con scanlines y máscara")]
        [Range(1f, 2f)] public float crtBrightness = 1.2f;
        [Tooltip("Parpadeo leve de brillo, como un tubo viejo")]
        [Range(0f, 0.2f)] public float crtFlicker = 0.03f;
        [Tooltip("Estática animada")]
        [Range(0f, 0.3f)] public float crtNoise = 0.04f;
        [Tooltip("Intensidad de la franja de interferencia que baja por la pantalla (VHS). 0 = sin franja")]
        [Range(0f, 1f)] public float crtBand = 0.3f;
        [Tooltip("Velocidad de la franja, en pantallas por segundo")]
        [Range(0.01f, 0.5f)] public float crtBandSpeed = 0.08f;
        [Tooltip("Alto de la franja (fracción de la pantalla)")]
        [Range(0.01f, 0.3f)] public float crtBandWidth = 0.06f;
        [Tooltip("Cuánto se corren a los costados las líneas dentro de la franja, en píxeles")]
        [Range(0f, 20f)] public float crtBandDistort = 3f;

        const int PASS_PALETTE = 0;
        const int PASS_CRT = 1;
        const int PASS_PALETTE_CRT = 2;

        static readonly int ID_CRTOutputSize = Shader.PropertyToID("_CRTOutputSize");
        static readonly int ID_CRTCurvature = Shader.PropertyToID("_CRTCurvature");
        static readonly int ID_CRTScanlines = Shader.PropertyToID("_CRTScanlines");
        static readonly int ID_CRTScanlineCount = Shader.PropertyToID("_CRTScanlineCount");
        static readonly int ID_CRTMask = Shader.PropertyToID("_CRTMask");
        static readonly int ID_CRTVignette = Shader.PropertyToID("_CRTVignette");
        static readonly int ID_CRTAberration = Shader.PropertyToID("_CRTAberration");
        static readonly int ID_CRTBrightness = Shader.PropertyToID("_CRTBrightness");
        static readonly int ID_CRTNoise = Shader.PropertyToID("_CRTNoise");
        static readonly int ID_CRTNoiseSeed = Shader.PropertyToID("_CRTNoiseSeed");
        static readonly int ID_CRTBand = Shader.PropertyToID("_CRTBand");
        static readonly int ID_CRTBandPos = Shader.PropertyToID("_CRTBandPos");
        static readonly int ID_CRTBandWidth = Shader.PropertyToID("_CRTBandWidth");
        static readonly int ID_CRTBandDistort = Shader.PropertyToID("_CRTBandDistort");

        Texture3D colormapTexture;

        Texture2D colormapPalette;
        Material m_material = null;

        /*
		public Material material
		{
			get
			{
				if (m_material == null)
				{
					string shaderName = "AlpacaSound/RetroPixelPro";
					Shader shader = Shader.Find(shaderName);

					if (shader == null)
					{
						Debug.LogWarning("Shader '" + shaderName + "' not found. Was it deleted?");
						enabled = false;
					}

					m_material = new Material(shader);
					m_material.hideFlags = HideFlags.DontSave;
				}

				return m_material;
			}
		}
		*/

        public Material material
        {
            get
            {
                if (m_material == null)
                {
                    string shaderName = "AlpacaSound/RetroPixelPro";
                    Shader shader = Shader.Find(shaderName);

                    if (shader == null)
                    {
                        Debug.LogWarning("Shader '" + shaderName + "' not found. Was it deleted?");
                        enabled = false;
                    }

                    m_material = new Material(shader);
                    m_material.hideFlags = HideFlags.DontSave;

                    Texture2D texture = Resources.Load("RetroPixelProResources/Textures/blue_noise") as Texture2D;

                    if (texture == null)
                    {
                        Debug.LogWarning("RetroPixelProResources/Textures/blue_noise.png not found. Was it moved or deleted?");
                    }

                    m_material.SetTexture("_BlueNoise", texture);

                }

                return m_material;
            }
        }


        void Start()
        {
            if (!SystemInfo.supportsImageEffects)
            {
                Debug.LogWarning("This system does not support image effects.");
                enabled = false;
            }
        }

        Colormap oldColormap = null;

        void Reset()
        {
            resolutionMode = ResolutionMode.ConstantPixelSize;
            //resolution.x = Screen.width;
            //resolution.y = Screen.height;
            pixelSize = 3;
            opacity = 1;
            dither = 1;
            colormap = null;
        }


        void OnEnable()
        {
            ApplyColormapToMaterial();
        }


        void OnDisable()
        {
            if (m_material != null)
            {
                DestroyImmediate(m_material);
                m_material = null;
            }
        }


        public void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (colormap != null && (colormap.changedInternally || oldColormap != colormap))
            {
                colormap.changedInternally = false;
                ApplyColormapToMaterial();
            }

            oldColormap = colormap;

            ApplyMaterialVariables();

            // MadRollers: si la resolución pixelada es igual a la de la imagen (pixelSize 1, el caso
            // normal durante el juego), la textura intermedia y la segunda copia no cambian nada:
            // se aplica la paleta directo al destino y nos ahorramos una pasada de pantalla completa.
            // Importante: siempre pasar el número de pasada. Blit sin pasada dibuja TODAS las del shader.
            if (crt)
                ApplyCRTVariables(src.width, src.height);

            if (resolution.x == src.width && resolution.y == src.height)
            {
                if (colormap == null)
                {
                    if (crt) Graphics.Blit(src, dest, material, PASS_CRT);
                    else Graphics.Blit(src, dest);
                }
                else
                {
                    Graphics.Blit(src, dest, material, crt ? PASS_PALETTE_CRT : PASS_PALETTE);
                }
                return;
            }

            RenderTexture scaled = RenderTexture.GetTemporary(resolution.x, resolution.y);
            scaled.filterMode = FilterMode.Point;

            if (colormap == null)
            {
                Graphics.Blit(src, scaled);
            }
            else
            {
                Graphics.Blit(src, scaled, material, PASS_PALETTE);
            }

            // El CRT va en la copia final a resolución de pantalla (scanlines y máscara en píxeles reales).
            if (crt)
                Graphics.Blit(scaled, dest, material, PASS_CRT);
            else
                Graphics.Blit(scaled, dest);
            RenderTexture.ReleaseTemporary(scaled);
        }

        void ApplyCRTVariables(int width, int height)
        {
            Material m = material;
            m.SetVector(ID_CRTOutputSize, new Vector4(width, height, 1f / width, 1f / height));
            m.SetFloat(ID_CRTCurvature, crtCurvature);
            m.SetFloat(ID_CRTScanlines, crtScanlines);

            // Alinear las scanlines a píxeles reales (período entero) para evitar moiré.
            float period = Mathf.Max(2f, Mathf.Round(height / Mathf.Max(1f, crtScanlineCount)));
            m.SetFloat(ID_CRTScanlineCount, height / period);

            m.SetFloat(ID_CRTMask, crtMask);
            m.SetFloat(ID_CRTVignette, crtVignette);
            m.SetFloat(ID_CRTAberration, crtAberration);

            // Tiempo sin escalar: el "televisor" sigue vivo durante la cámara lenta y la pausa.
            float t = Time.unscaledTime;

            // Parpadeo: ruido suave (no aleatorio puro) para que no moleste.
            float flicker = 1f - crtFlicker * Mathf.PerlinNoise(t * 12f, 0.37f);
            m.SetFloat(ID_CRTBrightness, crtBrightness * flicker);

            // Semilla de la estática: cambia cada frame sin tocar UnityEngine.Random (que usa el gameplay).
            m.SetFloat(ID_CRTNoiseSeed, (Time.frameCount % 997) * 1.37f);
            m.SetFloat(ID_CRTNoise, crtNoise);

            // Franja VHS: baja por la pantalla (uv.y va de 1 arriba a 0 abajo).
            m.SetFloat(ID_CRTBand, crtBand);
            m.SetFloat(ID_CRTBandPos, 1f - Mathf.Repeat(t * crtBandSpeed, 1f));
            m.SetFloat(ID_CRTBandWidth, Mathf.Max(0.001f, crtBandWidth));
            m.SetFloat(ID_CRTBandDistort, crtBandDistort);
        }


        public void ApplyMaterialVariables()
        {
            pixelSize = (int)Mathf.Clamp(pixelSize, 1, float.MaxValue);

            if (resolutionMode == ResolutionMode.ConstantPixelSize)
            {
                resolution.x = Screen.width / pixelSize;
                resolution.y = Screen.height / pixelSize;
            }

            resolution.x = Mathf.Clamp(resolution.x, 1, 16384);
            resolution.y = Mathf.Clamp(resolution.y, 1, 16384);

            opacity = Mathf.Clamp01(opacity);
            dither = Mathf.Clamp01(dither);

            material.SetFloat("_Opacity", opacity);
            material.SetFloat("_Dither", dither);
        }

        public void ApplyColormapToMaterial()
        {
            if (colormap != null)
            {
                ApplyPalette();
                ApplyMap();
            }
        }


        void ApplyPalette()
        {
            colormapPalette = new Texture2D(256, 1, TextureFormat.RGB24, false);
            colormapPalette.filterMode = FilterMode.Point;
            colormapPalette.wrapMode = TextureWrapMode.Clamp;

            for (int i = 0; i < colormap.numberOfColors; ++i)
            {
                colormapPalette.SetPixel(i, 0, colormap.palette[i]);
            }

            colormapPalette.Apply();

            material.SetTexture("_Palette", colormapPalette);
        }


        public void ApplyMap()
        {
            int colorsteps = ColormapUtils.GetColormapSize3D(colormap.preview);
            colormapTexture = new Texture3D(colorsteps, colorsteps, colorsteps, TextureFormat.RGB24, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            colormapTexture.SetPixels32(colormap.pixels);
            colormapTexture.Apply();
            material.SetTexture("_Colormap", colormapTexture);
        }


    }

    public enum ResolutionMode
    {
        ConstantResolution,
        ConstantPixelSize,
    }
}



