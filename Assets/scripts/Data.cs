using UnityEngine;
using System.Collections;
using Firebase.Auth;
using Firebase;
using System.Threading.Tasks;

public class Data : MonoBehaviour {

  //  public IInputManager inputManager;
    public bool isArcadeMultiplayer;

	public bool DEBUG;
	[HideInInspector]
	public string testAreaName;

    public bool playOnlyBosses;
	public bool canContinue;
	public int totalCredits;
	public int credits;
	public bool voicesOn;
	public bool soundsFXOn;
	public bool madRollersSoundsOn;
    public bool musicOn;
    public bool switchPlayerInputs;
	public int timeToRespawn;
	public bool isReplay;
	public bool RESET;
    public int competitionID = 1;    
    public int scoreForArcade;
    public bool isAdmin;

    public int pixelSize = 1;

    public ObjectPool sceneObjectsPool;
    [HideInInspector]
    public Missions missions;
    [HideInInspector]
    public MultiplayerData multiplayerData;
    [HideInInspector]
    public Tracker tracker;
	[HideInInspector]
	public VideogamesData videogamesData;
	[HideInInspector]
	public HandWriting handWriting;
    public SocialAuth socialAuth;

    // public Rewired.UI.ControlMapper.ControlMapper controlMapper;

    static Data mInstance = null;

	[HideInInspector]
	public bool isEditor;

	public LoadingAsset loadingAsset;
    public AssetsBundleLoader assetsBundleLoader ;
    public FramesController framesController;
    public CurvedWorldManager curvedWorldManager;

    public bool singlePlayer;
    public bool isAndroid;
    public bool useRetroPixelPro = false;
    // Efecto de monitor CRT (scanlines, curvatura, etc.) sobre el Retro Pixel Pro de la cámara del juego.
    // Los parámetros se ajustan en los prefabs RetroPixel_Boyland / _Gallax / _Inferno.
    public bool useCRT = true;
    public bool useOptimizedSettings = true;

    public RewardedAdsManager ads;

    public PlayModes playMode;
    public enum PlayModes
    {
        STORYMODE,
        PARTYMODE,
        VERSUS,
        CONTINUEMODE,
        SURVIVAL
	//	GHOSTMODE
    }
    public ControlsType controlsType;
    public enum ControlsType
    {
        KEYBOARD,
        VIRTUAL_JOYSTICK,
        GYROSCOPE
    }
    public bool hasContinueOnce;
    public static string ServerAssetsUrl()
    {
        return UserData.Instance.URL_assetBundles + "AssetsBundles/Android/";
    }
    public static Data Instance
    {
        get
        {
            if (mInstance == null)
            {
                Debug.LogError("Algo llama a DATA antes de inicializarse");
            }
            return mInstance;
        }
    }
	void Awake () {

#if !UNITY_EDITOR
        // Capturar el stack trace de cada Debug.Log/print es caro en el dispositivo.
        // Los errores y excepciones lo siguen teniendo.
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
#endif

        if (RESET)
			PlayerPrefs.DeleteAll ();
#if UNITY_ANDROID || UNITY_IOS
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        isAndroid = true;
        isAdmin = false;
        controlsType = ControlsType.VIRTUAL_JOYSTICK;
        useOptimizedSettings = true;
        playMode = PlayModes.STORYMODE;
        isAndroid = true;
#elif UNITY_WEBGL
        useOptimizedSettings = true;
        playMode = PlayModes.STORYMODE;
        isAndroid = false;
#elif UNITY_STANDALONE
        Screen.fullScreen = true;
#endif

        // Preferencia del jugador para el efecto de TV retro (por defecto, el valor del prefab).
        useCRT = PlayerPrefs.GetInt("useCRT", useCRT ? 1 : 0) == 1;

        string _controlsType = PlayerPrefs.GetString("controlsType");
        if (_controlsType == "GYROSCOPE")
            controlsType = ControlsType.GYROSCOPE;
        else if (_controlsType == "VIRTUAL_JOYSTICK")
            controlsType = ControlsType.VIRTUAL_JOYSTICK;


        if (isAndroid)
        {
           // pixelSize = (int)((float)Screen.height * (0.003f));
            if (SystemInfo.graphicsShaderLevel >= 30)
                useRetroPixelPro = true;
            else
                useRetroPixelPro = false;
        }
        //  Cursor.visible = false;



        if (!mInstance)
            mInstance = this;
        else
        {
            Destroy(this.gameObject);
            return;
        }
		DontDestroyOnLoad(this);

        missions = GetComponent<Missions>();
        multiplayerData = GetComponent<MultiplayerData>();
        videogamesData = GetComponent<VideogamesData>();
        handWriting = GetComponent<HandWriting>();
        assetsBundleLoader = GetComponent<AssetsBundleLoader > ();
        framesController = GetComponent<FramesController>();
        socialAuth = GetComponent<SocialAuth>();
        ads = GetComponent<RewardedAdsManager>();

        if (LevelDataDebug.Instance) {
			playMode = PlayModes.STORYMODE;
			DEBUG = LevelDataDebug.Instance.isDebbug;
			this.isArcadeMultiplayer = LevelDataDebug.Instance.isArcadeMultiplayer;
            this.playOnlyBosses = LevelDataDebug.Instance.playOnlyBosses;   
            this.playMode = LevelDataDebug.Instance.playMode;
			this.testAreaName =  LevelDataDebug.Instance.testArea;
            if (Data.Instance.playMode == PlayModes.STORYMODE)
                multiplayerData.player1 = multiplayerData.player1_played = true;
		}

        tracker = GetComponent<Tracker>();
        tracker.Init();
        curvedWorldManager = GetComponent<CurvedWorldManager>();

	}
	void Start()
	{
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

#if UNITY_EDITOR
        isEditor = true;
#endif
		loadingAsset.SetOn (false);
        //GetComponent<PhotosManager>().LoadPhotos();
      //  inputManager = InputManager.instance;

    }
	public void setMission(int num)
	{
		missions.MissionActiveID = num;
		int idByVideogame = missions.GetActualMissionByVideogame ();
	}
    public void LoadLevel(string levelName)
    {
		Events.ForceFrameRate (1);
		float delay = 0.1f;
        Events.OnChangeScene(levelName);

        if (playMode == PlayModes.PARTYMODE && levelName == "Game")
        {
            loadingAsset.SetOn(true);
            return;
        }
		if (!isReplay && levelName == "Game") {
			loadingAsset.SetOn (true);
			return;
		}
		GetComponent<Fade> ().LoadLevel (levelName, 1f, Color.black);
	}
	public void LoadingReady()
	{
		loadingAsset.SetOn (false);
	}
	public void LoadLevelNotFading(string levelName)
	{
		Events.ForceFrameRate (1);
		GetComponent<Fade>().LoadSceneNotFading (levelName);
	}
    // Prende/apaga el efecto de TV retro, lo guarda y lo aplica en el momento a la cámara del juego.
    public void SetCRT(bool on)
    {
        useCRT = on;
        PlayerPrefs.SetInt("useCRT", on ? 1 : 0);
        Events.OnCRTChanged(on);
    }
    public void ToggleCRT()
    {
        SetCRT(!useCRT);
    }
	public void RefreshCredits()
	{
		credits = totalCredits;
	}
	public void LoseCredit()
	{
		if (playMode != PlayModes.PARTYMODE)
			return;
		credits--;
		if (credits < 1)
			credits = 0;
	}
	public void WinCredit()
	{
		credits++;
	}
    public void InitTutorial()
    {
        Data.Instance.multiplayerData.player1 = true;
        StartCoroutine(InitTutorialC());
    }
    IEnumerator InitTutorialC()
    {
        Data.Instance.missions.MissionActiveID = 0;
        Data.Instance.videogamesData.actualID = 0;

        Data.Instance.LoadLevel("Game");
        yield return new WaitForSeconds(3.5f); 
        
        MusicManager.Instance.stopAllSounds();

        Events.OnStartGameScene();
        MusicManager.Instance.ChangePitch(0.2f);

    }
   
}
