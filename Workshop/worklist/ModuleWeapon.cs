using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BDArmory.Bullets;
using BDArmory.Competition;
using BDArmory.Control;
using BDArmory.Damage;
using BDArmory.Extensions;
using BDArmory.FX;
using BDArmory.GameModes;
using BDArmory.ModIntegration;
using BDArmory.Radar;
using BDArmory.Settings;
using BDArmory.Targeting;
using BDArmory.UI;
using BDArmory.Utils;
using BDArmory.WeaponMounts;
using BDArmory.Weapons.Missiles;
using UnityEngine;
using UnityEngine.Rendering;

namespace BDArmory.Weapons;

public class ModuleWeapon : EngageableWeapon, IBDWeapon
{
	public enum WeaponTypes
	{
		Ballistic,
		Rocket,
		Laser
	}

	public enum WeaponStates
	{
		Enabled,
		Disabled,
		PoweringUp,
		PoweringDown,
		Locked,
		Standby,
		EnabledForSecondaryFiring
	}

	public enum APSTypes
	{
		Ballistic,
		Missile,
		Omni,
		None
	}

	private enum TargetAcquisitionType
	{
		None,
		Visual,
		Slaved,
		Radar,
		AutoProxy,
		GPS
	}

	public enum SimulationStage
	{
		Normal,
		Refining,
		Final
	}

	public static ObjectPool bulletPool;

	public static Dictionary<string, ObjectPool> rocketPool = new Dictionary<string, ObjectPool>();

	public static ObjectPool shellPool;

	public static ObjectPool beamConeFX;

	private Coroutine startupRoutine;

	private Coroutine shutdownRoutine;

	private Coroutine standbyRoutine;

	private Coroutine reloadRoutine;

	private Coroutine chargeRoutine;

	private bool finalFire;

	public int rippleIndex;

	public WeaponStates weaponState = WeaponStates.Disabled;

	private float fireAnimSpeed = 1f;

	public WeaponTypes eWeaponType;

	public PooledBullet.BulletFuzeTypes eFuzeType;

	public APSTypes eAPSType;

	public float heat;

	public bool isOverheated;

	private bool isRippleFiring;

	private bool wasFiring;

	private AudioClip reloadCompleteAudioClip;

	private AudioClip fireSound;

	private AudioClip overheatSound;

	private AudioClip chargeSound;

	private AudioSource audioSource;

	private AudioSource audioSource2;

	private AudioLowPassFilter lowpassFilter;

	private BDStagingAreaGauge gauge;

	private int AmmoID;

	private int ECID;

	public bool aiControlled;

	public bool autoFire;

	public string autoFireFailReason = "";

	public float autoFireLength;

	public float autoFireTimer;

	public float autofireShotCount;

	private bool aimAndFireIfPossible;

	private bool aimOnly;

	private float targetDistance = 8000f;

	private float origTargetDistance = 8000f;

	public float targetRadius = 35f;

	public Vector3 atprTargetPosition;

	public Vector3 targetPosition;

	public Vector3 targetVelocity;

	private readonly SmoothingV3 targetVelocitySmoothing = new SmoothingV3();

	public Vector3 targetAcceleration;

	private readonly SmoothingV3 targetAccelerationSmoothing = new SmoothingV3();

	private Vector3 smoothedPartVelocity;

	private readonly SmoothingV3 partVelocitySmoothing = new SmoothingV3();

	private Vector3 smoothedPartAcceleration;

	private readonly SmoothingV3 partAccelerationSmoothing = new SmoothingV3();

	private readonly SmoothingV3 smoothedRelativeFinalTarget = new SmoothingV3(0.5f);

	public int shotsFiredSinceAcquiringTarget;

	public float targetAcquisitionTime;

	public bool targetIsLandedOrSplashed;

	private float lastTimeToCPA = -1f;

	private float deltaTimeToCPA;

	private float bulletTimeToCPA;

	public Vector3 finalAimTarget;

	private Vector3 staleFinalAimTarget;

	private Vector3 staleTargetVelocity;

	private Vector3 staleTargetAcceleration;

	private Vector3 stalePartVelocity;

	private Vessel _visualTargetVessel;

	private Vessel _lastVisualTargetVessel;

	private Part _visualTargetPart;

	public PooledBullet tgtShell;

	public PooledRocket tgtRocket;

	private Vector3 closestTarget = Vector3.zero;

	private Vector3 tgtVelocity = Vector3.zero;

	private float penetrationDepth;

	private int targetID;

	private bool targetAcquired;

	public bool targetInVisualRange;

	public bool targetCOM = true;

	public bool targetCockpits;

	public bool targetEngines;

	public bool targetWeapons;

	public bool targetMass;

	public bool targetRandom;

	private RaycastHit[] laserHits = new RaycastHit[100];

	private Collider[] heatRayColliders = new Collider[100];

	private const int layerMask1 = 76185601;

	private const int layerMask2 = 67665921;

	private TargetAcquisitionType targetAcquisitionType;

	private TargetAcquisitionType lastTargetAcquisitionType;

	public float staleGoodTargetTime;

	public Vector3 offsetWeaponPosition = Vector3.zero;

	public Vector3 offsetWeaponDirection = Vector3.zero;

	public float maxAutoFireCosAngle = 0.9993908f;

	private Vector3 pointingAtPosition;

	private float pointingDistance = 500f;

	private Vector3 bulletPrediction;

	private Vector3 fixedLeadOffset = Vector3.zero;

	private float predictedFlightTime = 1f;

	private Vector3 trajectoryOffset = Vector3.zero;

	private List<BDAGaplessParticleEmitter> gaplessEmitters = new List<BDAGaplessParticleEmitter>();

	private List<List<KSPParticleEmitter>> muzzleFlashList;

	[KSPField]
	public int turretID;

	public ModuleTurret turret;

	public List<ModuleCustomTurret> customTurret = new List<ModuleCustomTurret>();

	public Transform customTurretRefTransform;

	public bool pointingAtSelf;

	private bool userFiring;

	private Vector3 laserPoint;

	public bool slaved;

	public bool GPSTarget;

	public bool radarTarget;

	private float customYaw;

	private float customMinPitch;

	private float customMaxPitch;

	public double ammoCount;

	public double ammoMaxCount;

	public string ammoLeft;

	public bool resourceSteal;

	public float strengthMutator = 1f;

	public bool instagib;

	private Vector3 debugTargetPosition;

	private Vector3 debugLastTargetPosition;

	private Vector3 debugRelVelAdj;

	private Vector3 debugAccAdj;

	private Vector3 debugGravAdj;

	private PooledBullet.SourceInfo sourceInfo;

	private PooledBullet.GraphicsInfo graphicsInfo;

	private PooledBullet.NukeInfo nukeInfo;

	[KSPField(isPersistant = true, guiActive = true, guiName = "#LOC_BDArmory_WeaponName", guiActiveEditor = true)]
	[UI_Label(/*Could not decode attribute arguments.*/)]
	public string WeaponDisplayName;

	public string WeaponName;

	[KSPField]
	public string fireTransformName = "fireTransform";

	public Transform[] fireTransforms;

	[KSPField]
	public string muzzleTransformName = "muzzleTransform";

	[KSPField]
	public string shellEjectTransformName = "shellEject";

	public Transform[] shellEjectTransforms;

	[KSPField]
	public float shellEjectDelay;

	[KSPField]
	public float shellEjectLifeTime = 2f;

	[KSPField]
	public Vector3 shellEjectVelocity = new Vector3(0f, 0f, 7f);

	[KSPField]
	public float shellEjectDeviation = 0.5f;

	[KSPField]
	public bool hasDeployAnim;

	[KSPField]
	public string deployAnimName = "deployAnim";

	private AnimationState deployState;

	[KSPField]
	public bool hasReloadAnim;

	[KSPField]
	public string reloadAnimName = "reloadAnim";

	private AnimationState reloadState;

	[KSPField]
	public bool hasChargeAnimation;

	[KSPField]
	public string chargeAnimName = "chargeAnim";

	private AnimationState chargeState;

	[KSPField]
	public bool hasChargeHoldAnimation;

	[KSPField]
	public string chargeHoldAnimName = "chargeHoldAnim";

	private AnimationState chargeHoldState;

	[KSPField]
	public bool hasFireAnimation;

	[KSPField]
	public string fireAnimName = "fireAnim";

	[KSPField]
	public float fireAnimOverrideSpeed = -1f;

	private AnimationState[] fireState = new AnimationState[0];

	[KSPField]
	public bool spinDownAnimation;

	private bool spinningDown;

	[KSPField(advancedTweakable = false, isPersistant = true, guiActive = false, guiActiveEditor = false, guiName = "#LOC_BDArmory_TurretID")]
	[UI_FloatRange(/*Could not decode attribute arguments.*/)]
	public float customTurretID;

	[KSPField(advancedTweakable = true, isPersistant = true, guiActive = false, guiActiveEditor = false, guiName = "#LOC_BDArmory_FiringPriority")]
	[UI_FloatRange(/*Could not decode attribute arguments.*/)]
	public float priority;

	[KSPField(isPersistant = true)]
	public bool BurstOverride;

	[KSPField(advancedTweakable = true, isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_FiringBurstCount")]
	[UI_FloatRange(/*Could not decode attribute arguments.*/)]
	public float fireBurstLength = 1f;

	[KSPField(isPersistant = true)]
	public bool FireAngleOverride;

	[KSPField(advancedTweakable = true, isPersistant = true, guiActive = false, guiActiveEditor = false, guiName = "#LOC_BDArmory_FiringAngle")]
	[UI_FloatRange(/*Could not decode attribute arguments.*/)]
	public float FiringTolerance = 1f;

	[KSPField]
	public float maxTargetingRange = 2000f;

	[KSPField]
	public float SpoolUpTime = -1f;

	private float spooltime;

	[KSPField(isPersistant = true, guiActive = false, guiActiveEditor = true, guiName = "Rate of Fire")]
	[UI_FloatRange(/*Could not decode attribute arguments.*/)]
	public float roundsPerMinute = 650f;

	public float baseRPM = 650f;

	[KSPField]
	public bool isChaingun;

	[KSPField]
	public float maxDeviation = 1f;

	public float baseDeviation = 1f;

	[KSPField]
	public float maxEffectiveDistance = 2500f;

	[KSPField]
	public float minSafeDistance;

	[KSPField]
	public float bulletMass = 0.388f;

	[KSPField]
	public float caliber = 30f;

	[KSPField]
	public float bulletDmgMult = 1f;

	[KSPField]
	public float bulletVelocity = 1030f;

	[KSPField]
	public float baseBulletVelocity = -1f;

	public int ProjectileCount = 1;

	[KSPField]
	public bool BeltFed = true;

	[KSPField]
	public int RoundsPerMag = 1;

	public int RoundsRemaining;

	public bool isReloading;

	[KSPField]
	public bool crewserved;

	public bool hasGunner = true;

	private KerbalSeat gunnerSeat;

	private bool gunnerSeatLookedFor;

	[KSPField]
	public float ReloadTime = 10f;

	public float ReloadTimer;

	public float ReloadAnimTime = 10f;

	public float AnimTimer;

	[KSPField]
	public bool BurstFire;

	[KSPField]
	public float ChargeTime = -1f;

	private bool isCharging;

	[KSPField]
	public bool ChargeEachShot = true;

	[KSPField]
	public bool postFireChargeAnim;

	private bool hasCharged;

	[KSPField]
	public float chargeHoldLength = 1f;

	[KSPField]
	public string bulletDragTypeName = "AnalyticEstimate";

	public PooledBullet.BulletDragTypes bulletDragType;

	private BulletInfo bulletInfo;

	private BulletInfo[] bulletInfoList;

	[KSPField]
	public string bulletType = "def";

	public string currentType = "def";

	public int currentTypeIndex;

	[KSPField]
	public string ammoName = "50CalAmmo";

	[KSPField]
	public float requestResourceAmount = 1f;

	private bool electricResource;

	[KSPField]
	public string secondaryAmmoName = "ElectricCharge";

	[KSPField]
	public float ECPerShot;

	[KSPField]
	public float secondaryAmmoPerShot;

	private bool secECResource;

	[KSPField]
	public float shellScale = 0.66f;

	[KSPField]
	public bool hasRecoil = true;

	[KSPField]
	public float recoilReduction = 1f;

	[KSPField]
	public bool onlyFireInRange = true;

	[KSPField]
	public bool bulletDrop = true;

	[KSPField]
	public string weaponType = "ballistic";

	[KSPField]
	public float laserDamage = 10000f;

	[KSPField]
	public float laserMaxDamage = -1f;

	public float baseLaserdamage;

	[KSPField]
	public float LaserGrowTime = -1f;

	[KSPField]
	public bool DynamicBeamColor;

	private bool dynamicFX;

	[KSPField]
	public float beamScrollRate = 0.5f;

	private float Offset;

	[KSPField]
	public float beamScalar = 0.01f;

	[KSPField]
	public bool pulseLaser;

	public bool pulseInConfig;

	[KSPField]
	public bool HEpulses;

	[KSPField]
	public bool HeatRay;

	[KSPField]
	public bool electroLaser;

	[KSPField]
	public bool conicAoE;

	[KSPField]
	public float beamFOV = 20f;

	[KSPField]
	public bool friendlyFire = true;

	private float beamDuration = 0.1f;

	private float beamScoreTime = 0.2f;

	private float BeamTracker;

	private float ScoreAccumulator;

	private bool grow = true;

	private LineRenderer[] laserRenderers;

	private GameObject[] beamCone;

	private Renderer[] r_cone;

	private static RaycastHit[] electrolaserHits;

	private static RaycastHit[] reverseELHits;

	private static RaycastHit[] orderedELHits;

	private LineRenderer trajectoryRenderer;

	private List<Vector3> trajectoryPoints;

	public string rocketModelPath;

	public float rocketMass = 1f;

	public float thrust = 1f;

	public float thrustTime = 1f;

	public float blastRadius = 1f;

	public bool choker;

	public bool descendingOrder = true;

	public float thrustDeviation = 0.1f;

	[KSPField]
	public bool rocketPod = true;

	[KSPField]
	public bool externalAmmo = true;

	private Transform[] rockets;

	private double rocketsMax;

	private RocketInfo rocketInfo;

	public float tntMass;

	public bool explosive;

	public bool beehive;

	public bool incendiary;

	public bool impulseWeapon;

	public bool graviticWeapon;

	[KSPField]
	public float Impulse;

	[KSPField]
	public float massAdjustment;

	[KSPField]
	public string projectileColor = "255, 130, 0, 255";

	private Color projectileColorC;

	private string[] endColorS;

	[KSPField]
	public bool fadeColor;

	[KSPField]
	public string startColor = "255, 160, 0, 200";

	private string[] startColorS;

	private Color startColorC;

	[KSPField]
	public float tracerStartWidth = 0.25f;

	[KSPField]
	public float tracerEndWidth = 0.2f;

	[KSPField]
	public float tracerMaxStartWidth = 0.5f;

	[KSPField]
	public float tracerMaxEndWidth = 0.5f;

	private float tracerBaseSWidth = 0.25f;

	private float tracerBaseEWidth = 0.2f;

	[KSPField]
	public float tracerLength;

	[KSPField]
	public float tracerDeltaFactor = 2.65f;

	[KSPField]
	public float nonTracerWidth = 0.01f;

	[KSPField]
	public int tracerInterval;

	[KSPField]
	public float tracerLuminance = 1.75f;

	[KSPField]
	public float bulletLuminance = 0.75f;

	[KSPField]
	public bool tracerOverrideWidth;

	private int tracerIntervalCounter;

	[KSPField]
	public string bulletTexturePath = "BDArmory/Textures/bullet";

	[KSPField]
	public string smokeTexturePath = "";

	[KSPField]
	public string laserTexturePath = "BDArmory/Textures/laser";

	[KSPField]
	public string laserModelPath = "BDArmory/Models/laser/laserCone";

	public List<string> laserTexList;

	[KSPField]
	public bool oneShotWorldParticles;

	[KSPField]
	public float maxHeat = 3600f;

	[KSPField]
	public float heatPerShot = 75f;

	[KSPField]
	public float heatLoss = 250f;

	public static string defaultExplModelPath = "BDArmory/Models/explosion/explosion";

	[KSPField]
	public string explModelPath = defaultExplModelPath;

	public static string defaultExplSoundPath = "BDArmory/Sounds/explode1";

	[KSPField]
	public string explSoundPath = defaultExplSoundPath;

	[KSPField]
	public float tanAngle = 0.0001f;

	private float microwaveDirectivity;

	[KSPField]
	public float aperture = 1f;

	[KSPField]
	public string fireSoundPath = "BDArmory/Parts/50CalTurret/sounds/shot";

	[KSPField]
	public string overheatSoundPath = "BDArmory/Parts/50CalTurret/sounds/turretOverheat";

	[KSPField]
	public string chargeSoundPath = "BDArmory/Parts/ABL/sounds/charge";

	[KSPField]
	public string rocketSoundPath = "BDArmory/Sounds/rocketLoop";

	[KSPField]
	public bool oneShotSound = true;

	[KSPField]
	public float soundRepeatTime = 1f;

	[KSPField]
	public string reloadAudioPath = string.Empty;

	private AudioClip reloadAudioClip;

	[KSPField]
	public string reloadCompletePath = string.Empty;

	[KSPField]
	public bool showReloadMeter;

	public bool proximityDetonation;

	[KSPField(isPersistant = true, guiActive = true, guiName = "#LOC_BDArmory_DefaultDetonationRange", guiActiveEditor = false)]
	public float defaultDetonationRange = 3500f;

	[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_ProximityFuzeRadius")]
	[UI_FloatSemiLogRange(/*Could not decode attribute arguments.*/)]
	public float detonationRange = -1f;

	[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_DetonateAtMinimumDistance")]
	[UI_Toggle(enabledText = "#LOC_BDArmory_Enabled", disabledText = "#LOC_BDArmory_Disabled")]
	public bool detonateAtMinimumDistance = true;

	[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_Ammo_Type")]
	[UI_FloatRange(/*Could not decode attribute arguments.*/)]
	public float AmmoTypeNum = 1f;

	[KSPField(isPersistant = true)]
	public bool advancedAmmoOption;

	[KSPField(advancedTweakable = true, isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_useBelt")]
	public bool useCustomBelt;

	[KSPField(isPersistant = true)]
	public string SelectedAmmoType;

	public List<string> ammoList;

	[KSPField(isPersistant = true)]
	public string ammoBelt = "def";

	public List<string> customAmmoBelt;

	private int[] customAmmoBeltIndexes;

	private int AmmoIntervalCounter;

	[KSPField(guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_Ammo_LoadedAmmo")]
	public string guiAmmoTypeString = StringUtils.Localize("#LOC_BDArmory_Ammo_Slug");

	[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_DeployableWeapon")]
	[UI_ChooseOption(options = new string[]
	{
		"0", "1", "2", "3", "4", "5", "6", "7", "8", "9",
		"10", "11", "12", "13", "14", "15", "16"
	}, display = new string[]
	{
		"Disabled", "AG1", "AG2", "AG3", "AG4", "AG5", "AG6", "AG7", "AG8", "AG9",
		"AG10", "Lights", "RCS", "SAS", "Brakes", "Abort", "Gear"
	})]
	public string deployWepGroup = "0";

	[KSPField(isPersistant = true)]
	public bool canHotSwap;

	[KSPField]
	public float autoProxyTrackRange;

	public bool atprAcquired;

	private int aptrTicker;

	public float timeFired;

	public float initialFireDelay;

	[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_Barrage")]
	public bool useRippleFire = true;

	public bool canRippleFire = true;

	[KSPField(isPersistant = true)]
	public bool useThisWeaponForAim;

	[KSPField(isPersistant = true)]
	public bool isAPS;

	[KSPField(isPersistant = true)]
	public bool dualModeAPS;

	[KSPField]
	public string APSType = "missile";

	private float delayTime = -1f;

	[KSPField]
	public float sightingAccuracy = 1f;

	private float malusSightingAccuracy = 0.01f;

	[KSPField]
	public float malusReductionPerShot = 0.1f;

	public float malusReduction = 1f;

	private int barrelIndex;

	private int animIndex;

	[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_CustomFireKey")]
	[UI_Label(/*Could not decode attribute arguments.*/)]
	public string customFireKey = "";

	private BDInputInfo CustomFireKey;

	private bool bindingKey;

	[KSPField(guiActive = true, guiActiveEditor = false, guiName = "#LOC_BDArmory_Status")]
	public string guiStatusString = "Disabled";

	private bool agHoldFiring;

	private float S6R5dynamicRecoil;

	public bool toggleDeployState = true;

	private HashSet<WeaponStates> enabledStates = new HashSet<WeaponStates>
	{
		WeaponStates.Enabled,
		WeaponStates.PoweringUp,
		WeaponStates.Locked
	};

	private HashSet<WeaponStates> disabledStates = new HashSet<WeaponStates>
	{
		WeaponStates.Disabled,
		WeaponStates.PoweringDown
	};

	private HashSet<WeaponStates> standbyStates = new HashSet<WeaponStates>
	{
		WeaponStates.Standby,
		WeaponStates.PoweringUp,
		WeaponStates.Locked
	};

	public Vector3 kinematicAimMalus;

	public Vector3 kinematicAimMalusDelta;

	public float targetCosAngle;

	public bool safeToFire;

	public string OriginalShortName { get; private set; }

	public int ResID_Ammo => AmmoID;

	public int ResID_SecAmmo => ECID;

	public float targetAdjustedMaxCosAngle
	{
		get
		{
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			Transform val;
			if (eWeaponType != WeaponTypes.Rocket || !rocketPod)
			{
				val = ((fireTransforms != null) ? fireTransforms[0] : null);
			}
			else
			{
				val = (((Object)(object)rockets[0] != (Object)null) ? rockets[0].parent : null);
			}
			if ((Object)(object)val == (Object)null)
			{
				return 1f;
			}
			float num = FiringTolerance * targetRadius;
			Vector3 val2 = finalAimTarget - val.position;
			float num2 = num / val2.magnitude + (float)Math.PI / 180f * maxDeviation / 2f;
			if (!VectorExtensions.IsZero(finalAimTarget))
			{
				return Mathf.Max(1f - 0.5f * num2 * num2, 0f);
			}
			return 1f;
		}
	}

	public Vessel visualTargetVessel
	{
		get
		{
			if ((Object)(object)_visualTargetVessel != (Object)null && !((Component)_visualTargetVessel).gameObject.activeInHierarchy)
			{
				_visualTargetVessel = null;
			}
			return _visualTargetVessel;
		}
		set
		{
			lastVisualTargetVessel = _visualTargetVessel;
			_visualTargetVessel = value;
		}
	}

	public Vessel lastVisualTargetVessel
	{
		get
		{
			if ((Object)(object)_lastVisualTargetVessel != (Object)null && !((Component)_lastVisualTargetVessel).gameObject.activeInHierarchy)
			{
				_lastVisualTargetVessel = null;
			}
			return _lastVisualTargetVessel;
		}
		set
		{
			_lastVisualTargetVessel = value;
		}
	}

	public Part visualTargetPart
	{
		get
		{
			if ((Object)(object)_visualTargetPart != (Object)null && !((Component)_visualTargetPart).gameObject.activeInHierarchy)
			{
				_visualTargetPart = null;
			}
			return _visualTargetPart;
		}
		set
		{
			_visualTargetPart = value;
		}
	}

	public Vector3? FiringSolutionVector
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			if (!VectorExtensions.IsZero(finalAimTarget))
			{
				Vector3 val = finalAimTarget - fireTransforms[0].position;
				return val.normalized;
			}
			return null;
		}
	}

	public bool recentlyFiring => timeSinceFired < 1f;

	public MissileFire WeaponManager
	{
		get
		{
			if ((Object)(object)field == (Object)null || !field.IsPrimaryWM || (Object)(object)((PartModule)field).vessel != (Object)(object)((PartModule)this).vessel)
			{
				field = ((Object.op_Implicit((Object)(object)((PartModule)this).vessel) && ((PartModule)this).vessel.loaded) ? ((PartModule)this).vessel.ActiveController().WM : null);
			}
			return field;
		}
	}

	public Transform turretBaseTransform
	{
		get
		{
			if (Object.op_Implicit((Object)(object)turret))
			{
				return turret.baseTransform;
			}
			return fireTransforms[0];
		}
	}

	public float maxPitch
	{
		get
		{
			if (!Object.op_Implicit((Object)(object)turret))
			{
				return customMaxPitch;
			}
			return turret.maxPitch;
		}
	}

	public float minPitch
	{
		get
		{
			if (!Object.op_Implicit((Object)(object)turret))
			{
				return customMinPitch;
			}
			return turret.minPitch;
		}
	}

	public float yawRange
	{
		get
		{
			if (!Object.op_Implicit((Object)(object)turret))
			{
				return customYaw;
			}
			return turret.yawRange;
		}
	}

	private int ammoTypeIndex => (int)AmmoTypeNum - 1;

	public float timeSinceFired => Time.time - timeFired;

	private float InitialFireDelay
	{
		get
		{
			MissileFire weaponManager = WeaponManager;
			if (!Object.op_Implicit((Object)(object)weaponManager) || !(weaponManager.barrageStagger > 0f))
			{
				return initialFireDelay;
			}
			return initialFireDelay * weaponManager.barrageStagger;
		}
	}

	private bool fireConditionCheck
	{
		get
		{
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			if ((((!userFiring && !agHoldFiring) || isAPS) && !autoFire) || (Object.op_Implicit((Object)(object)turret) && !turret.TargetInRange(finalAimTarget, float.MaxValue, 10f)))
			{
				if (BurstFire && RoundsRemaining > 0)
				{
					return RoundsRemaining < RoundsPerMag;
				}
				return false;
			}
			return true;
		}
	}

	public WeaponClasses GetWeaponClass()
	{
		if (eWeaponType == WeaponTypes.Ballistic)
		{
			return WeaponClasses.Gun;
		}
		if (eWeaponType == WeaponTypes.Rocket)
		{
			return WeaponClasses.Rocket;
		}
		return WeaponClasses.DefenseLaser;
	}

	public ModuleWeapon GetWeaponModule()
	{
		return this;
	}

	public Part GetPart()
	{
		return ((PartModule)this).part;
	}

	public string GetSubLabel()
	{
		ammoLeft = $"Ammo Left: {ammoCount:0}";
		int ammoID = AmmoID;
		using (List<ModuleWeapon>.Enumerator enumerator = VesselModuleRegistry.GetModules<ModuleWeapon>(((PartModule)this).vessel).GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				if (!((Object)(object)enumerator.Current == (Object)null) && !(enumerator.Current.GetShortName() != GetShortName()) && !(enumerator.Current.weaponChannel > weaponChannel) && enumerator.Current.AmmoID != AmmoID && enumerator.Current.AmmoID != ammoID)
				{
					GetAmmoCount(enumerator.Current.AmmoID, out var ammoC, out var _);
					ammoLeft += $"; {ammoC:0}";
					ammoID = enumerator.Current.AmmoID;
				}
			}
		}
		return ammoLeft;
	}

	public MissileBase.MissileType GetMissileType()
	{
		return MissileBase.MissileType.None;
	}

	public float GetEngageFOV()
	{
		return -1f;
	}

	public string GetPartName()
	{
		return WeaponName;
	}

	public float GetEngageRange()
	{
		return engageRangeMax;
	}

	[KSPEvent(advancedTweakable = true, guiActive = false, guiActiveEditor = true, guiName = "#LOC_BDArmory_simple", active = true)]
	public void ToggleAmmoConfig()
	{
		advancedAmmoOption = !advancedAmmoOption;
		if (advancedAmmoOption)
		{
			((PartModule)this).Events["ToggleAmmoConfig"].guiName = StringUtils.Localize("#LOC_BDArmory_advanced");
			((PartModule)this).Events["ConfigAmmo"].guiActive = true;
			((PartModule)this).Events["ConfigAmmo"].guiActiveEditor = true;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActiveEditor = false;
		}
		else
		{
			((PartModule)this).Events["ToggleAmmoConfig"].guiName = StringUtils.Localize("#LOC_BDArmory_simple");
			((PartModule)this).Events["ConfigAmmo"].guiActive = false;
			((PartModule)this).Events["ConfigAmmo"].guiActiveEditor = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = true;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActiveEditor = true;
			useCustomBelt = false;
		}
		foreach (Part symmetryCounterpart in ((PartModule)this).part.symmetryCounterparts)
		{
			if (!((Object)(object)symmetryCounterpart == (Object)null))
			{
				ModuleWeapon component = ((Component)symmetryCounterpart).GetComponent<ModuleWeapon>();
				component.advancedAmmoOption = advancedAmmoOption;
				((PartModule)component).Events["ToggleAmmoConfig"].guiName = ((PartModule)this).Events["ToggleAmmoConfig"].guiName;
				((PartModule)component).Events["ConfigAmmo"].guiActive = ((PartModule)this).Events["ConfigAmmo"].guiActive;
				((PartModule)component).Events["ConfigAmmo"].guiActiveEditor = ((PartModule)this).Events["ConfigAmmo"].guiActiveEditor;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)["AmmoTypeNum"].guiActive = ((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)["AmmoTypeNum"].guiActiveEditor = ((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActiveEditor;
				component.useCustomBelt = useCustomBelt;
			}
		}
	}

	[KSPEvent(advancedTweakable = true, guiActive = false, guiActiveEditor = false, guiName = "#LOC_BDArmory_Ammo_Setup")]
	public void ConfigAmmo()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		BDAmmoSelector.Instance.Open(this, new Vector2(Input.mousePosition.x, (float)Screen.height - Input.mousePosition.y));
	}

	[KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "#LOC_BDArmory_ToggleBarrage")]
	public void ToggleRipple()
	{
		using List<Part>.Enumerator enumerator = EditorLogic.fetch.ship.parts.GetEnumerator();
		while (enumerator.MoveNext())
		{
			if ((Object)(object)enumerator.Current == (Object)null || ((Object)enumerator.Current).name != ((Object)((PartModule)this).part).name)
			{
				continue;
			}
			using List<ModuleWeapon>.Enumerator enumerator2 = enumerator.Current.FindModulesImplementing<ModuleWeapon>().GetEnumerator();
			while (enumerator2.MoveNext())
			{
				if (!((Object)(object)enumerator2.Current == (Object)null))
				{
					enumerator2.Current.useRippleFire = !enumerator2.Current.useRippleFire;
				}
			}
		}
	}

	[KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "#LOC_BDArmory_AimOverrideFalse")]
	public void setAimOverride()
	{
		useThisWeaponForAim = !useThisWeaponForAim;
		if (!useThisWeaponForAim)
		{
			((PartModule)this).Events["setAimOverride"].guiName = StringUtils.Localize("#LOC_BDArmory_AimOverrideFalse");
			return;
		}
		((PartModule)this).Events["setAimOverride"].guiName = StringUtils.Localize("#LOC_BDArmory_AimOverrideTrue");
		using List<Part>.Enumerator enumerator = EditorLogic.fetch.ship.parts.GetEnumerator();
		while (enumerator.MoveNext())
		{
			if ((Object)(object)enumerator.Current == (Object)null)
			{
				continue;
			}
			using List<ModuleWeapon>.Enumerator enumerator2 = enumerator.Current.FindModulesImplementing<ModuleWeapon>().GetEnumerator();
			while (enumerator2.MoveNext())
			{
				if (!((Object)(object)enumerator2.Current == (Object)null) && !((Object)(object)enumerator2.Current == (Object)(object)this) && !(enumerator2.Current.GetShortName() != shortName) && enumerator2.Current.useThisWeaponForAim)
				{
					enumerator2.Current.useThisWeaponForAim = false;
					((PartModule)enumerator2.Current).Events["setAimOverride"].guiName = StringUtils.Localize("#LOC_BDArmory_AimOverrideFalse");
				}
			}
		}
	}

	private IEnumerator IncrementRippleIndex(float delay)
	{
		if (isRippleFiring)
		{
			delay = 0f;
		}
		if (delay > 0f)
		{
			yield return new WaitForSecondsFixed(delay);
		}
		MissileFire weaponManager = WeaponManager;
		if (!((Object)(object)weaponManager == (Object)null) && !((Object)(object)((PartModule)weaponManager).vessel != (Object)(object)((PartModule)this).vessel))
		{
			weaponManager.incrementRippleIndex(WeaponName);
		}
	}

	[KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_SetCustomFireKey")]
	private void SetCustomFireKey()
	{
		if (!bindingKey)
		{
			((MonoBehaviour)this).StartCoroutine(BindCustomFireKey());
		}
	}

	private IEnumerator BindCustomFireKey()
	{
		((PartModule)this).Events["SetCustomFireKey"].guiName = StringUtils.Localize("#LOC_BDArmory_InputSettings_recordedInput");
		bindingKey = true;
		int id = 0;
		BDKeyBinder.BindKey(id);
		while (bindingKey)
		{
			if (BDKeyBinder.IsRecordingID(id))
			{
				if (BDKeyBinder.current.AcquireInputString(out var _inputString))
				{
					if (_inputString == "escape")
					{
						SetCustomFireKey("");
					}
					else if (_inputString != "mouse 0")
					{
						SetCustomFireKey(_inputString);
					}
					bindingKey = false;
					break;
				}
				yield return null;
				continue;
			}
			bindingKey = false;
			break;
		}
		((PartModule)this).Events["SetCustomFireKey"].guiName = StringUtils.Localize("#LOC_BDArmory_SetCustomFireKey");
	}

	public void SetCustomFireKey(string key, bool applySym = true)
	{
		CustomFireKey = new BDInputInfo(key, "Custom Fire Key");
		customFireKey = CustomFireKey.inputString;
		if (!applySym)
		{
			return;
		}
		using List<Part>.Enumerator enumerator = ((PartModule)this).part.symmetryCounterparts.GetEnumerator();
		while (enumerator.MoveNext())
		{
			if (!((Object)(object)enumerator.Current == (Object)null))
			{
				enumerator.Current.FindModuleImplementing<ModuleWeapon>().SetCustomFireKey(key, applySym: false);
			}
		}
	}

	[KSPAction("Toggle Weapon")]
	public void AGToggle(KSPActionParam param)
	{
		Toggle();
	}

	[KSPEvent(guiActive = true, guiActiveEditor = false, guiName = "#LOC_BDArmory_Toggle")]
	public void Toggle()
	{
		if (weaponState == WeaponStates.Disabled || weaponState == WeaponStates.PoweringDown)
		{
			EnableWeapon();
		}
		else
		{
			DisableWeapon();
		}
	}

	[KSPAction("Fire (Toggle)")]
	public void AGFireToggle(KSPActionParam param)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		agHoldFiring = (int)param.type == 0;
	}

	[KSPAction("Fire (Hold)")]
	public void AGFireHold(KSPActionParam param)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		((MonoBehaviour)this).StartCoroutine(FireHoldRoutine(param.group));
	}

	private IEnumerator FireHoldRoutine(KSPActionGroup group)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		KeyBinding key = OtherUtils.AGEnumToKeybinding(group);
		if (key != null)
		{
			while (key.GetKey(false))
			{
				agHoldFiring = true;
				yield return null;
			}
			agHoldFiring = false;
		}
	}

	[KSPEvent(guiActive = true, guiName = "#LOC_BDArmory_Jettison", active = true, guiActiveEditor = false)]
	public void Jettison()
	{
		if (!Object.op_Implicit((Object)(object)turret) && eWeaponType == WeaponTypes.Rocket && (eWeaponType != WeaponTypes.Rocket || (rocketPod && (!rocketPod || !externalAmmo))))
		{
			((PartModule)this).part.decouple(0f);
			if ((Object)(object)WeaponManager != (Object)null)
			{
				WeaponManager.UpdateList();
			}
		}
	}

	[KSPAction("Jettison")]
	public void AGJettison(KSPActionParam param)
	{
		Jettison();
	}

	public override void OnAwake()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		((PartModule)this).OnAwake();
		((PartModule)this).part.stagingIconAlwaysShown = true;
		((PartModule)this).part.stackIconGrouping = (StackIconGrouping)1;
	}

	public void Start()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0694: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0613: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Unknown result type (might be due to invalid IL or missing references)
		//IL_1c97: Unknown result type (might be due to invalid IL or missing references)
		//IL_1ca1: Expected Obj, but got Unknown
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0421: Expected Obj, but got Unknown
		//IL_11e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_11f1: Expected Obj, but got Unknown
		//IL_11fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_1207: Expected Obj, but got Unknown
		//IL_0d44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d54: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d59: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d66: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d76: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d7b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e15: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e46: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e4b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e76: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e7b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e81: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e86: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e8c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e91: Unknown result type (might be due to invalid IL or missing references)
		//IL_1541: Unknown result type (might be due to invalid IL or missing references)
		//IL_156e: Unknown result type (might be due to invalid IL or missing references)
		//IL_1584: Unknown result type (might be due to invalid IL or missing references)
		//IL_1591: Unknown result type (might be due to invalid IL or missing references)
		//IL_1596: Unknown result type (might be due to invalid IL or missing references)
		//IL_15ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_15bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_15c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_15cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_15d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_15de: Unknown result type (might be due to invalid IL or missing references)
		//IL_10c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_112b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1142: Unknown result type (might be due to invalid IL or missing references)
		//IL_1148: Unknown result type (might be due to invalid IL or missing references)
		((PartModule)this).part.stagingIconAlwaysShown = true;
		((PartModule)this).part.stackIconGrouping = (StackIconGrouping)1;
		((PartModule)this).Events["HideUI"].active = false;
		((PartModule)this).Events["ShowUI"].active = true;
		ParseWeaponType(weaponType);
		if (dualModeAPS)
		{
			isAPS = true;
		}
		if (isAPS)
		{
			engageMissile = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["engageMissile"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["engageMissile"].guiActiveEditor = false;
			if (!dualModeAPS)
			{
				HideEngageOptions();
				((PartModule)this).Events["ShowUI"].active = false;
				((PartModule)this).Events["HideUI"].active = false;
				((PartModule)this).Events["Toggle"].active = false;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["priority"].guiActive = false;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["priority"].guiActiveEditor = false;
			}
			ParseAPSType(APSType);
		}
		InitializeEngagementRange(minSafeDistance, maxEffectiveDistance);
		if (string.IsNullOrEmpty(GetShortName()))
		{
			shortName = ((PartModule)this).part.partInfo.title;
		}
		OriginalShortName = shortName;
		WeaponDisplayName = shortName;
		WeaponName = ((PartModule)this).part.partInfo.name;
		using (IEnumerator<KSPParticleEmitter> enumerator = ((PartModule)this).part.FindModelComponents<KSPParticleEmitter>().AsEnumerable().GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				if (!((Object)(object)enumerator.Current == (Object)null))
				{
					enumerator.Current.emit = false;
					EffectBehaviour.AddParticleEmitter(enumerator.Current);
				}
			}
		}
		if (eWeaponType != WeaponTypes.Laser || (eWeaponType == WeaponTypes.Laser && pulseLaser))
		{
			try
			{
				baseRPM = float.Parse(ConfigNodeUtils.FindPartModuleConfigNodeValue(((PartModule)this).part.partInfo.partConfig, "ModuleWeapon", "roundsPerMinute", "fireTransformName", fireTransformName));
			}
			catch
			{
				baseRPM = 3000f;
				Debug.LogError((object)("[BDArmory.ModuleWeapon] " + shortName + " missing roundsPerMinute field in .cfg! Fix your .cfg!"));
			}
			if (eWeaponType != WeaponTypes.Rocket)
			{
				if (!isChaingun)
				{
					roundsPerMinute = baseRPM;
				}
				else if (roundsPerMinute > baseRPM)
				{
					roundsPerMinute = baseRPM;
				}
			}
		}
		else
		{
			baseRPM = 3000f;
		}
		if (roundsPerMinute >= 1500f || (eWeaponType == WeaponTypes.Laser && !pulseLaser))
		{
			((PartModule)this).Events["ToggleRipple"].guiActiveEditor = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["useRippleFire"].guiActiveEditor = false;
			useRippleFire = false;
			canRippleFire = false;
			if (HighLogic.LoadedSceneIsFlight)
			{
				using (((PartModule)this).vessel.parts.GetEnumerator())
				{
					using List<ModuleWeapon>.Enumerator enumerator2 = VesselModuleRegistry.GetModules<ModuleWeapon>(((PartModule)this).vessel).GetEnumerator();
					while (enumerator2.MoveNext())
					{
						if (!((Object)(object)enumerator2.Current == (Object)null) && !enumerator2.Current.isAPS && !(enumerator2.Current.GetShortName() != GetShortName()) && !(enumerator2.Current.roundsPerMinute >= 1500f) && (enumerator2.Current.eWeaponType != WeaponTypes.Laser || enumerator2.Current.pulseLaser))
						{
							enumerator2.Current.canRippleFire = false;
							enumerator2.Current.useRippleFire = false;
						}
					}
				}
			}
		}
		if (!isChaingun && eWeaponType != WeaponTypes.Rocket)
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["roundsPerMinute"].guiActiveEditor = false;
		}
		else
		{
			try
			{
				UI_FloatRange val = (UI_FloatRange)((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["roundsPerMinute"].uiControlEditor;
				if (isChaingun)
				{
					val.maxValue = baseRPM;
					val.minValue = baseRPM / 2f;
					((UI_Control)val).onFieldChanged = AccAdjust;
				}
			}
			catch (Exception ex)
			{
				Debug.LogError((object)("[BDArmory.DEBUG]: " + ex.Message + "\n" + ex.StackTrace));
			}
		}
		ammoList = BDAcTools.ParseNames(bulletType);
		if (ammoList.Count > 1)
		{
			if (advancedAmmoOption)
			{
				((PartModule)this).Events["ToggleAmmoConfig"].guiName = StringUtils.Localize("#LOC_BDArmory_advanced");
				((PartModule)this).Events["ConfigAmmo"].guiActive = true;
				((PartModule)this).Events["ConfigAmmo"].guiActiveEditor = true;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = false;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActiveEditor = false;
			}
			else
			{
				((PartModule)this).Events["ToggleAmmoConfig"].guiName = StringUtils.Localize("#LOC_BDArmory_simple");
				((PartModule)this).Events["ConfigAmmo"].guiActive = false;
				((PartModule)this).Events["ConfigAmmo"].guiActiveEditor = false;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActiveEditor = true;
				if (!canHotSwap)
				{
					((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = false;
				}
				else
				{
					((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = true;
				}
			}
			UI_FloatRange val2 = (UI_FloatRange)((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].uiControlEditor;
			val2.maxValue = ammoList.Count;
			((UI_Control)val2).onFieldChanged = SetupAmmo;
			UI_FloatRange val3 = (UI_FloatRange)((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].uiControlFlight;
			val3.maxValue = ammoList.Count;
			((UI_Control)val3).onFieldChanged = SetupAmmo;
		}
		else
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActiveEditor = false;
			((PartModule)this).Events["ToggleAmmoConfig"].guiActiveEditor = false;
		}
		((UI_Control)(UI_FloatRange)((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["FiringTolerance"].uiControlEditor).onFieldChanged = FAOCos;
		((UI_Control)(UI_FloatRange)((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["FiringTolerance"].uiControlFlight).onFieldChanged = FAOCos;
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["FiringTolerance"].guiActive = FireAngleOverride;
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["FiringTolerance"].guiActiveEditor = FireAngleOverride;
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["fireBurstLength"].guiActive = BurstOverride;
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["fireBurstLength"].guiActiveEditor = BurstOverride;
		if (BurstFire)
		{
			BeltFed = false;
		}
		if (eWeaponType == WeaponTypes.Ballistic)
		{
			rocketPod = false;
			bulletInfoList = new BulletInfo[ammoList.Count];
			for (int i = 0; i < ammoList.Count; i++)
			{
				bulletInfoList[i] = BulletInfo.bullets[ammoList[i]];
			}
		}
		if (eWeaponType == WeaponTypes.Rocket)
		{
			try
			{
				externalAmmo = bool.Parse(ConfigNodeUtils.FindPartModuleConfigNodeValue(((PartModule)this).part.partInfo.partConfig, "ModuleWeapon", "externalAmmo"));
			}
			catch
			{
				externalAmmo = false;
				Debug.LogError((object)("[BDArmory.ModuleWeapon] " + shortName + " missing externalAmmo field in .cfg! Fix your .cfg!"));
			}
			if (rocketPod && externalAmmo)
			{
				BeltFed = false;
				if (GetRocketResource() != null)
				{
					((PartModule)this).part.resourcePriorityOffset = 2;
				}
			}
			if (!rocketPod)
			{
				externalAmmo = true;
			}
			((PartModule)this).Events["ToggleAmmoConfig"].guiActiveEditor = false;
		}
		if (eWeaponType == WeaponTypes.Laser)
		{
			if (!pulseLaser)
			{
				roundsPerMinute = 3000f;
			}
			else
			{
				pulseInConfig = true;
			}
			if (HEpulses)
			{
				pulseLaser = true;
				HeatRay = false;
			}
			if (HeatRay)
			{
				HEpulses = false;
				electroLaser = false;
			}
			rocketPod = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["defaultDetonationRange"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["defaultDetonationRange"].guiActiveEditor = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonationRange"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonationRange"].guiActiveEditor = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["guiAmmoTypeString"].guiActiveEditor = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["guiAmmoTypeString"].guiActive = false;
			((PartModule)this).Events["ToggleAmmoConfig"].guiActiveEditor = false;
			tracerBaseSWidth = tracerStartWidth;
			tracerBaseEWidth = tracerEndWidth;
			laserTexList = BDAcTools.ParseNames(laserTexturePath);
			if (laserMaxDamage < 0f)
			{
				laserMaxDamage = laserDamage;
			}
			if (laserTexList.Count > 1)
			{
				dynamicFX = true;
			}
		}
		muzzleFlashList = new List<List<KSPParticleEmitter>>();
		List<string> list = BDAcTools.ParseNames(muzzleTransformName);
		for (int j = 0; j < list.Count; j++)
		{
			List<KSPParticleEmitter> list2 = new List<KSPParticleEmitter>();
			using (IEnumerator<Transform> enumerator3 = ((PartModule)this).part.FindModelTransforms(list[j]).AsEnumerable().GetEnumerator())
			{
				while (enumerator3.MoveNext())
				{
					if (!((Object)(object)enumerator3.Current == (Object)null))
					{
						KSPParticleEmitter component = ((Component)enumerator3.Current).GetComponent<KSPParticleEmitter>();
						if ((Object)(object)component == (Object)null)
						{
							Debug.LogError((object)"[BDArmory.ModuleWeapon] MuzzleFX transform missing KSPParticleEmitter component. Please fix your model");
							continue;
						}
						EffectBehaviour.AddParticleEmitter(component);
						list2.Add(component);
						component.emit = false;
					}
				}
			}
			muzzleFlashList.Add(list2);
		}
		if (HighLogic.LoadedSceneIsFlight)
		{
			if ((Object)(object)bulletPool == (Object)null)
			{
				SetupBulletPool();
			}
			if (eWeaponType == WeaponTypes.Ballistic)
			{
				if ((Object)(object)shellPool == (Object)null)
				{
					SetupShellPool();
				}
				if (useCustomBelt)
				{
					if (!string.IsNullOrEmpty(ammoBelt) && ammoBelt != "def")
					{
						if (ammoList.Count == 0)
						{
							Debug.LogError((object)("[BDArmory.ModuleWeapon]: Weapon " + WeaponName + " has no valid ammo types! Reverting to 'def'."));
							ammoList = new List<string> { "def" };
						}
						customAmmoBelt = BDAcTools.ParseNames(ammoBelt);
						customAmmoBeltIndexes = new int[customAmmoBelt.Count];
						int num = -1;
						for (int k = 0; k < customAmmoBelt.Count; k++)
						{
							num = ammoList.IndexOf(customAmmoBelt[k]);
							if (num < 0)
							{
								Debug.LogWarning((object)$"[BDArmory.ModuleWeapon] Invalid ammo type {customAmmoBelt[k]} at position {k} in ammo belt of {WeaponName} on {((PartModule)this).vessel.vesselName}! reverting to valid ammo type {ammoList[0]}");
								customAmmoBelt[k] = ammoList[0];
								customAmmoBeltIndexes[k] = 0;
							}
							else
							{
								customAmmoBeltIndexes[k] = num;
							}
						}
						baseBulletVelocity = bulletInfoList[customAmmoBeltIndexes[0]].bulletVelocity;
					}
					else
					{
						useCustomBelt = false;
					}
				}
			}
			if (eWeaponType == WeaponTypes.Rocket)
			{
				if (rocketPod)
				{
					MakeRocketArray();
					UpdateRocketScales();
				}
				else if ((Object)(object)shellPool == (Object)null)
				{
					SetupShellPool();
				}
			}
			fireTransforms = ((PartModule)this).part.FindModelTransforms(fireTransformName);
			if (fireTransforms.Length == 0)
			{
				Debug.LogError((object)("[BDArmory.ModuleWeapon] Weapon missing fireTransform [" + fireTransformName + "]! Please fix your model"));
			}
			shellEjectTransforms = ((PartModule)this).part.FindModelTransforms(shellEjectTransformName);
			if (shellEjectTransforms.Length != 0 && (Object)(object)shellPool == (Object)null)
			{
				SetupShellPool();
			}
			using (IEnumerator<KSPParticleEmitter> enumerator4 = ((PartModule)this).part.FindModelComponents<KSPParticleEmitter>().AsEnumerable().GetEnumerator())
			{
				while (enumerator4.MoveNext())
				{
					if (!((Object)(object)enumerator4.Current == (Object)null))
					{
						KSPParticleEmitter current = enumerator4.Current;
						current.maxSize *= ((PartModule)this).part.rescaleFactor;
						KSPParticleEmitter current2 = enumerator4.Current;
						current2.minSize *= ((PartModule)this).part.rescaleFactor;
						KSPParticleEmitter current3 = enumerator4.Current;
						current3.shape3D *= ((PartModule)this).part.rescaleFactor;
						KSPParticleEmitter current4 = enumerator4.Current;
						current4.shape2D *= ((PartModule)this).part.rescaleFactor;
						KSPParticleEmitter current5 = enumerator4.Current;
						current5.shape1D *= ((PartModule)this).part.rescaleFactor;
						if (enumerator4.Current.useWorldSpace && !oneShotWorldParticles)
						{
							BDAGaplessParticleEmitter bDAGaplessParticleEmitter = ((Component)enumerator4.Current).gameObject.AddComponent<BDAGaplessParticleEmitter>();
							bDAGaplessParticleEmitter.part = ((PartModule)this).part;
							gaplessEmitters.Add(bDAGaplessParticleEmitter);
						}
						else
						{
							EffectBehaviour.AddParticleEmitter(enumerator4.Current);
						}
					}
				}
			}
			projectileColorC = GUIUtils.ParseColor255(projectileColor);
			endColorS = projectileColor.Split(","[0]);
			startColorC = GUIUtils.ParseColor255(startColor);
			startColorS = startColor.Split(","[0]);
			targetPosition = Vector3.zero;
			pointingAtPosition = Vector3.zero;
			bulletPrediction = Vector3.zero;
			SetupAudio();
			if (eWeaponType == WeaponTypes.Laser || ChargeTime > 0f)
			{
				chargeSound = SoundUtils.GetAudioClip(chargeSoundPath);
			}
			gauge = (BDStagingAreaGauge)(object)((PartModule)this).part.AddModule("BDStagingAreaGauge", false);
			gauge.AmmoName = ammoName;
			PartResourceDefinition definition = PartResourceLibrary.Instance.GetDefinition(ammoName);
			if (definition != null)
			{
				AmmoID = definition.id;
				electricResource = PartResourceLibrary.Instance.GetDefinition(AmmoID).density == 0f;
			}
			else
			{
				Debug.LogError((object)("[BDArmory.ModuleWeapon]: Resource definition for " + ammoName + " not found!"));
			}
			PartResourceDefinition definition2 = PartResourceLibrary.Instance.GetDefinition(secondaryAmmoName);
			if (definition2 != null)
			{
				ECID = definition2.id;
				secECResource = PartResourceLibrary.Instance.GetDefinition(ECID).density == 0f;
			}
			else
			{
				Debug.LogError((object)("[BDArmory.ModuleWeapon]: Resource definition for " + secondaryAmmoName + " not found!"));
			}
			if (ECPerShot != 0f)
			{
				Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: Weapon part " + ((Object)((PartModule)this).part).name + " is using deprecated 'ecPerShot' attribute. Please update the config to use 'secondaryAmmoPerShot' instead."));
				secondaryAmmoPerShot = ECPerShot;
			}
			if (eWeaponType == WeaponTypes.Laser)
			{
				if (electrolaserHits == null)
				{
					electrolaserHits = new RaycastHit[100];
				}
				if (reverseELHits == null)
				{
					reverseELHits = new RaycastHit[100];
				}
				if (orderedELHits == null)
				{
					orderedELHits = new RaycastHit[100];
				}
				if (beamCone == null)
				{
					beamCone = new GameObject[fireTransforms.Length];
				}
				if (r_cone == null)
				{
					r_cone = new Renderer[fireTransforms.Length];
				}
				SetupLaserSpecifics();
				if (maxTargetingRange < maxEffectiveDistance)
				{
					maxEffectiveDistance = maxTargetingRange;
				}
				baseLaserdamage = laserDamage;
			}
			if (crewserved)
			{
				CheckCrewed();
			}
			if (ammoList.Count > 1)
			{
				((UI_FloatRange)((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].uiControlFlight).maxValue = ammoList.Count;
				if (!canHotSwap)
				{
					((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["AmmoTypeNum"].guiActive = false;
				}
			}
			baseDeviation = maxDeviation;
			MissileFire weaponManager = WeaponManager;
			sourceInfo = new PooledBullet.SourceInfo(((PartModule)this).vessel, Object.op_Implicit((Object)(object)weaponManager) ? weaponManager.teamString : null, ((PartModule)this).part, Vector3.zero);
			graphicsInfo = new PooledBullet.GraphicsInfo(bulletTexturePath, projectileColorC, startColorC, tracerStartWidth, tracerEndWidth, tracerLength, tracerLuminance, tracerDeltaFactor, smokeTexturePath, explModelPath, explSoundPath);
			nukeInfo = new PooledBullet.NukeInfo();
		}
		else if (HighLogic.LoadedSceneIsEditor)
		{
			fireTransforms = ((PartModule)this).part.FindModelTransforms(fireTransformName);
			if (fireTransforms.Length == 0)
			{
				Debug.LogError((object)("[BDArmory.ModuleWeapon] Weapon missing fireTransform [" + fireTransformName + "]! Please fix your model"));
			}
			WeaponNameWindow.OnActionGroupEditorOpened.Add((OnEvent)OnActionGroupEditorOpened);
			WeaponNameWindow.OnActionGroupEditorClosed.Add((OnEvent)OnActionGroupEditorClosed);
			if (useCustomBelt)
			{
				if (!string.IsNullOrEmpty(ammoBelt) && ammoBelt != "def")
				{
					customAmmoBelt = BDAcTools.ParseNames(ammoBelt);
					customAmmoBeltIndexes = new int[customAmmoBelt.Count];
					int num2 = -1;
					for (int l = 0; l < customAmmoBelt.Count; l++)
					{
						num2 = ammoList.IndexOf(customAmmoBelt[l]);
						if (num2 < 0)
						{
							Debug.LogWarning((object)$"[BDArmory.ModuleWeapon] Invalid ammo type {customAmmoBelt[l]} at position {l} in ammo belt of {WeaponName} on {((PartModule)this).vessel.vesselName}! reverting to valid ammo type {ammoList[0]}");
							customAmmoBelt[l] = ammoList[0];
							customAmmoBeltIndexes[l] = 0;
						}
						else
						{
							customAmmoBeltIndexes[l] = num2;
						}
					}
					baseBulletVelocity = BulletInfo.bullets[customAmmoBelt[0].ToString()].bulletVelocity;
				}
				else
				{
					useCustomBelt = false;
				}
			}
			GameEvents.onEditorPartPlaced.Add((OnEvent<Part>)OnEditorPartPlaced);
			FindTurretInParents(((PartModule)this).part);
		}
		malusSightingAccuracy = 10f * Mathf.Tan(sightingAccuracy / 1000f);
		using (List<ModuleTurret>.Enumerator enumerator5 = ((PartModule)this).part.FindModulesImplementing<ModuleTurret>().GetEnumerator())
		{
			while (enumerator5.MoveNext())
			{
				if (!((Object)(object)enumerator5.Current == (Object)null) && enumerator5.Current.turretID == turretID)
				{
					turret = enumerator5.Current;
					turret.SetReferenceTransform(fireTransforms[0]);
					turret.turretWeapon = this;
					break;
				}
			}
		}
		if (yawRange == 0f && maxPitch == minPitch)
		{
			turret = null;
		}
		if (!Object.op_Implicit((Object)(object)turret))
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["onlyFireInRange"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["onlyFireInRange"].guiActiveEditor = false;
		}
		if ((HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight) && (Object.op_Implicit((Object)(object)turret) || eWeaponType != WeaponTypes.Rocket || (eWeaponType == WeaponTypes.Rocket && (!rocketPod || (rocketPod && externalAmmo)))))
		{
			((PartModule)this).Events["Jettison"].guiActive = false;
			((PartModule)this).Actions["AGJettison"].active = false;
		}
		if (HighLogic.LoadedSceneIsFlight && customTurretID > 0f)
		{
			float num3 = 0f;
			float num4 = 0f;
			float num5 = 0f;
			if (!Object.op_Implicit((Object)(object)turret) || turret.yawRange / 2f + turret.maxPitch < 2f)
			{
				customTurretRefTransform = new GameObject().transform;
				customTurretRefTransform.SetParent(fireTransforms[0].parent);
				customTurretRefTransform.localPosition = Vector3.zero;
				customTurretRefTransform.rotation = Quaternion.FromToRotation(customTurretRefTransform.forward, fireTransforms[0].forward);
				customTurretRefTransform.RotateAround(customTurretRefTransform.position, ((Component)customTurretRefTransform).transform.forward, VectorUtils.Angle(Vector3d.op_Implicit(customTurretRefTransform.up), Vector3d.op_Implicit(fireTransforms[0].up)));
				fireTransforms[0].SetParent(customTurretRefTransform);
			}
			using (List<ModuleCustomTurret>.Enumerator enumerator6 = VesselModuleRegistry.GetModules<ModuleCustomTurret>(((PartModule)this).vessel).GetEnumerator())
			{
				while (enumerator6.MoveNext())
				{
					if ((Object)(object)enumerator6.Current == (Object)null || enumerator6.Current.isLocked || (int)enumerator6.Current.turretID != (int)customTurretID)
					{
						continue;
					}
					customTurret.Add(enumerator6.Current);
					enumerator6.Current.SetReferenceTransform(customTurretRefTransform);
					if (enumerator6.Current.fullRotation)
					{
						num3 = 360f;
					}
					else
					{
						float num6 = enumerator6.Current.maxYaw - enumerator6.Current.minYaw;
						if (num6 > num3)
						{
							num3 = num6;
						}
					}
					num4 += enumerator6.Current.minPitch;
					num5 += enumerator6.Current.maxPitch;
				}
			}
			customYaw = num3;
			customMinPitch = num4;
			customMaxPitch = num5;
			if (customTurret.Count == 0)
			{
				customTurretID = 0f;
			}
			if (customTurretID > 0f && num5 - num4 + num3 > 0f)
			{
				if (!Object.op_Implicit((Object)(object)turret))
				{
					turret = (ModuleTurret)(object)((PartModule)this).part.AddModule("ModuleTurret", false);
					turret.baseTransform = customTurretRefTransform;
					turret.pitchTransform = fireTransforms[0];
					turret.yawTransform = fireTransforms[0];
					turret.SetReferenceTransform(fireTransforms[0]);
					turret.turretWeapon = this;
				}
				turret.minPitch = (0f - BDArmorySettings.CUSTOM_TURRET_AIM_ASSIST) / 2f;
				turret.maxPitch = BDArmorySettings.CUSTOM_TURRET_AIM_ASSIST / 2f;
				turret.yawRange = BDArmorySettings.CUSTOM_TURRET_AIM_ASSIST;
				turret.pitchSpeedDPS = 50f;
				turret.yawSpeedDPS = 50f;
			}
		}
		if (hasDeployAnim)
		{
			deployState = GUIUtils.SetUpSingleAnimation(deployAnimName, ((PartModule)this).part);
			((PartModule)this).Events["ToggleDeploy"].guiActiveEditor = true;
			if ((TrackedReference)(object)deployState != (TrackedReference)null)
			{
				deployState.normalizedTime = 0f;
				deployState.speed = 0f;
				deployState.enabled = true;
				ReloadAnimTime = ReloadTime - deployState.length;
			}
			else
			{
				Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: " + OriginalShortName + " is missing deploy anim"));
				hasDeployAnim = false;
			}
		}
		if (hasReloadAnim)
		{
			reloadState = GUIUtils.SetUpSingleAnimation(reloadAnimName, ((PartModule)this).part);
			if ((TrackedReference)(object)reloadState != (TrackedReference)null)
			{
				reloadState.normalizedTime = 1f;
				reloadState.speed = 0f;
				reloadState.enabled = true;
			}
			else
			{
				Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: " + OriginalShortName + " is missing reload anim"));
				hasReloadAnim = false;
			}
		}
		if (hasChargeAnimation)
		{
			chargeState = GUIUtils.SetUpSingleAnimation(chargeAnimName, ((PartModule)this).part);
			if ((TrackedReference)(object)chargeState != (TrackedReference)null)
			{
				chargeState.normalizedTime = 0f;
				chargeState.speed = 0f;
				chargeState.enabled = true;
			}
			else
			{
				Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: " + OriginalShortName + " is missing charge anim"));
				hasChargeAnimation = false;
			}
			if (hasChargeHoldAnimation)
			{
				chargeHoldState = GUIUtils.SetUpSingleAnimation(chargeHoldAnimName, ((PartModule)this).part);
				if ((TrackedReference)(object)chargeHoldState != (TrackedReference)null)
				{
					chargeHoldState.normalizedTime = 0f;
					chargeHoldState.speed = 0f;
					chargeHoldState.enabled = true;
				}
			}
		}
		if (hasFireAnimation)
		{
			List<string> list3 = BDAcTools.ParseNames(fireAnimName);
			fireState = new AnimationState[list3.Count];
			for (int m = 0; m < list3.Count; m++)
			{
				try
				{
					fireState[m] = GUIUtils.SetUpSingleAnimation(list3[m].ToString(), ((PartModule)this).part);
					fireState[m].normalizedTime = 0f;
				}
				catch
				{
					Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: " + OriginalShortName + " is missing fire anim " + m));
				}
			}
		}
		if (eWeaponType != WeaponTypes.Laser)
		{
			SetupAmmo(null, null, updateSymmetric: false);
			if (eWeaponType == WeaponTypes.Rocket)
			{
				if (this.rocketInfo == null)
				{
					Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: Failed To load rocket : " + currentType));
				}
				else
				{
					if (BDArmorySettings.DEBUG_WEAPONS)
					{
						Debug.Log((object)("[BDArmory.ModuleWeapon]: AmmoType Loaded : " + currentType));
					}
					if (beehive)
					{
						string[] array = bulletInfo.subMunitionType.Split(';');
						string item = array[0];
						this.rocketInfo.subMunitionType.Split(';');
						string text = array[0];
						if (!BulletInfo.bulletNames.Contains(item) || !RocketInfo.rocketNames.Contains(text))
						{
							beehive = false;
							Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: Invalid submunition on : " + currentType));
						}
						else if (RocketInfo.rocketNames.Contains(text))
						{
							RocketInfo rocketInfo = RocketInfo.rockets[text];
							SetupRocketPool(rocketInfo.name, rocketInfo.rocketModelPath);
						}
					}
				}
			}
			else if (bulletInfo == null)
			{
				Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: Failed To load bullet : " + currentType));
				ParseBulletDragType();
			}
			else
			{
				if (BDArmorySettings.DEBUG_WEAPONS)
				{
					Debug.Log((object)("[BDArmory.ModuleWeapon]: BulletType Loaded : " + currentType));
				}
				if (beehive)
				{
					string item2 = bulletInfo.subMunitionType.Split(';')[0];
					if (!BulletInfo.bulletNames.Contains(item2))
					{
						beehive = false;
						Debug.LogWarning((object)("[BDArmory.ModuleWeapon]: Invalid submunition on : " + currentType));
					}
				}
			}
		}
		BDArmorySetup.OnVolumeChange += UpdateVolume;
		if (HighLogic.LoadedSceneIsFlight)
		{
			TimingManager.FixedUpdateAdd((TimingStage)5, (UpdateAction)AimAndFire);
		}
		CustomFireKey = new BDInputInfo(customFireKey, "Custom Fire");
		if (HighLogic.LoadedSceneIsFlight && isAPS)
		{
			((MonoBehaviour)this).StartCoroutine(EnableWeaponNextFrame());
		}
		if (BDArmorySettings.RUNWAY_PROJECT_ROUND == 59 && WeaponName == "bahaTurret")
		{
			maxEffectiveDistance = 1000f;
			InitializeEngagementRange(minSafeDistance, 1000f);
			engageRangeMax = 1000f;
		}
		if (BDArmorySettings.RUNWAY_PROJECT_ROUND == 60 && WeaponName == "bahaChemLaser" && (Object)(object)turret != (Object)null)
		{
			turret.minPitch = -0.1f;
			turret.maxPitch = 0.1f;
			turret.yawRange = 0.2f;
		}
		if (BDArmorySettings.RUNWAY_PROJECT_ROUND == 65 && HighLogic.LoadedSceneIsFlight)
		{
			using List<ModuleEngines>.Enumerator enumerator7 = VesselModuleRegistry.GetModuleEngines(((PartModule)this).vessel).GetEnumerator();
			while (enumerator7.MoveNext())
			{
				if (!((Object)(object)enumerator7.Current == (Object)null))
				{
					MultiModeEngine val4 = ((PartModule)enumerator7.Current).part.FindModuleImplementing<MultiModeEngine>();
					if (!Object.op_Implicit((Object)(object)val4) || !(enumerator7.Current.engineID == "Dry"))
					{
						float num7 = enumerator7.Current.maxThrust * (float)((!((Object)(object)val4 != (Object)null)) ? 1 : 2);
						S6R5dynamicRecoil += Mathf.Max(0f, num7 * (enumerator7.Current.thrustPercentage / 100f));
						Debug.Log((object)("[BDArmory.ModuleWeapon]: S6R5 DynamicRecoil set to : " + Mathf.CeilToInt(S6R5dynamicRecoil * 2f)));
					}
				}
			}
		}
		PAWRefresh();
	}

	private IEnumerator EnableWeaponNextFrame()
	{
		yield return (object)new WaitForFixedUpdate();
		EnableWeapon();
	}

	private void OnDestroy()
	{
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Expected Obj, but got Unknown
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Expected Obj, but got Unknown
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Expected Obj, but got Unknown
		if (muzzleFlashList != null)
		{
			foreach (List<KSPParticleEmitter> muzzleFlash in muzzleFlashList)
			{
				foreach (KSPParticleEmitter item in muzzleFlash)
				{
					if (Object.op_Implicit((Object)(object)item))
					{
						EffectBehaviour.RemoveParticleEmitter(item);
					}
				}
			}
		}
		foreach (KSPParticleEmitter item2 in ((PartModule)this).part.FindModelComponents<KSPParticleEmitter>())
		{
			if (Object.op_Implicit((Object)(object)item2))
			{
				EffectBehaviour.RemoveParticleEmitter(item2);
			}
		}
		if (laserRenderers != null)
		{
			for (int i = 0; i < laserRenderers.Length; i++)
			{
				((Renderer)laserRenderers[i]).enabled = false;
			}
		}
		if (beamCone != null)
		{
			for (int j = 0; j < beamCone.Length; j++)
			{
				if ((Object)(object)beamCone[j] != (Object)null)
				{
					beamCone[j].SetActive(false);
				}
			}
		}
		BDArmorySetup.OnVolumeChange -= UpdateVolume;
		WeaponNameWindow.OnActionGroupEditorOpened.Remove((OnEvent)OnActionGroupEditorOpened);
		WeaponNameWindow.OnActionGroupEditorClosed.Remove((OnEvent)OnActionGroupEditorClosed);
		GameEvents.onEditorPartPlaced.Remove((OnEvent<Part>)OnEditorPartPlaced);
		TimingManager.FixedUpdateRemove((TimingStage)5, (UpdateAction)AimAndFire);
	}

	public void PAWRefresh()
	{
		if (eFuzeType == PooledBullet.BulletFuzeTypes.Proximity || eFuzeType == PooledBullet.BulletFuzeTypes.Flak || eFuzeType == PooledBullet.BulletFuzeTypes.Timed || beehive)
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["defaultDetonationRange"].guiActive = true;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["defaultDetonationRange"].guiActiveEditor = true;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonationRange"].guiActive = true;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonationRange"].guiActiveEditor = true;
		}
		else
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["defaultDetonationRange"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["defaultDetonationRange"].guiActiveEditor = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonationRange"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonationRange"].guiActiveEditor = false;
		}
		if (eWeaponType == WeaponTypes.Rocket && proximityDetonation)
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonateAtMinimumDistance"].guiActive = true;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonateAtMinimumDistance"].guiActiveEditor = true;
		}
		else
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonateAtMinimumDistance"].guiActive = false;
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["detonateAtMinimumDistance"].guiActiveEditor = false;
		}
		if (useThisWeaponForAim)
		{
			((PartModule)this).Events["setAimOverride"].guiName = StringUtils.Localize("#LOC_BDArmory_AimOverrideTrue");
		}
		else
		{
			((PartModule)this).Events["setAimOverride"].guiName = StringUtils.Localize("#LOC_BDArmory_AimOverrideFalse");
		}
	}

	[KSPEvent(advancedTweakable = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_FireAngleOverride_Enable", active = true)]
	public void ToggleOverrideAngle()
	{
		FireAngleOverride = !FireAngleOverride;
		((PartModule)this).Events["ToggleOverrideAngle"].guiName = StringUtils.Localize(FireAngleOverride ? "#LOC_BDArmory_FireAngleOverride_Disable" : "#LOC_BDArmory_FireAngleOverride_Enable");
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["FiringTolerance"].guiActive = FireAngleOverride;
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["FiringTolerance"].guiActiveEditor = FireAngleOverride;
		foreach (Part symmetryCounterpart in ((PartModule)this).part.symmetryCounterparts)
		{
			if (!((Object)(object)symmetryCounterpart == (Object)null))
			{
				ModuleWeapon component = ((Component)symmetryCounterpart).GetComponent<ModuleWeapon>();
				component.FireAngleOverride = FireAngleOverride;
				((PartModule)component).Events["ToggleOverrideAngle"].guiName = StringUtils.Localize(FireAngleOverride ? "#LOC_BDArmory_BurstLengthOverride_Disable" : "#LOC_BDArmory_BurstLengthOverride_Enable");
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)["FiringTolerance"].guiActive = FireAngleOverride;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)["FiringTolerance"].guiActiveEditor = FireAngleOverride;
			}
		}
	}

	[KSPEvent(advancedTweakable = true, guiActive = true, guiActiveEditor = true, guiName = "#LOC_BDArmory_BurstLengthOverride_Enable", active = true)]
	public void ToggleBurstLengthOverride()
	{
		BurstOverride = !BurstOverride;
		((PartModule)this).Events["ToggleBurstLengthOverride"].guiName = StringUtils.Localize(BurstOverride ? "#LOC_BDArmory_BurstLengthOverride_Disable" : "#LOC_BDArmory_BurstLengthOverride_Enable");
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["fireBurstLength"].guiActive = BurstOverride;
		((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["fireBurstLength"].guiActiveEditor = BurstOverride;
		foreach (Part symmetryCounterpart in ((PartModule)this).part.symmetryCounterparts)
		{
			if (!((Object)(object)symmetryCounterpart == (Object)null))
			{
				ModuleWeapon component = ((Component)symmetryCounterpart).GetComponent<ModuleWeapon>();
				component.BurstOverride = BurstOverride;
				((PartModule)component).Events["ToggleBurstLengthOverride"].guiName = StringUtils.Localize(BurstOverride ? "#LOC_BDArmory_BurstLengthOverride_Disable" : "#LOC_BDArmory_BurstLengthOverride_Enable");
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)["fireBurstLength"].guiActive = BurstOverride;
				((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)["fireBurstLength"].guiActiveEditor = BurstOverride;
			}
		}
	}

	[KSPEvent(guiActive = false, guiActiveEditor = false, guiName = "#LOC_BDArmory_ToggleAnimation", active = true)]
	public void ToggleDeploy()
	{
		toggleDeployState = !toggleDeployState;
		((PartModule)this).Events["ToggleDeploy"].guiName = StringUtils.Localize(toggleDeployState ? "#autoLOC_6001339" : "#autoLOC_6001080");
		if ((TrackedReference)(object)deployState != (TrackedReference)null)
		{
			deployState.normalizedTime = ((!HighLogic.LoadedSceneIsFlight && toggleDeployState) ? 1 : 0);
		}
		foreach (Part symmetryCounterpart in ((PartModule)this).part.symmetryCounterparts)
		{
			if (!((Object)(object)symmetryCounterpart == (Object)null))
			{
				ModuleWeapon moduleWeapon = symmetryCounterpart.FindModuleImplementing<ModuleWeapon>();
				moduleWeapon.toggleDeployState = toggleDeployState;
				((PartModule)moduleWeapon).Events["ToggleDeploy"].guiName = StringUtils.Localize(toggleDeployState ? "#autoLOC_6001339" : "#autoLOC_6001080");
				if ((TrackedReference)(object)moduleWeapon.deployState != (TrackedReference)null)
				{
					moduleWeapon.deployState.normalizedTime = (toggleDeployState ? 1 : 0);
				}
			}
		}
	}

	public bool IsCurrentWMWeapon()
	{
		MissileFire weaponManager;
		if (!Object.op_Implicit((Object)(object)(weaponManager = WeaponManager)))
		{
			return false;
		}
		if (weaponManager.selectedWeapon == null)
		{
			return false;
		}
		return GetShortName() == weaponManager.selectedWeapon.GetShortName();
	}

	private void FAOCos(BaseField field, object obj)
	{
		maxAutoFireCosAngle = Mathf.Cos(FiringTolerance * ((float)Math.PI / 180f));
	}

	private void AccAdjust(BaseField field, object obj)
	{
		maxDeviation = baseDeviation + (baseDeviation / (baseRPM / roundsPerMinute) - baseDeviation);
		maxDeviation *= Mathf.Clamp(bulletInfo.projectileCount / 5, 1, 5);
	}

	public string WeaponStatusdebug()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		string text = "Weapon Type: ";
		string[] array = new string[17]
		{
			text,
			"-Lead Offset: ",
			((object)GetLeadOffset()/*cast due to constrained. prefix*/).ToString(),
			"; FinalAimTgt: ",
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null
		};
		Vector3 val = finalAimTarget;
		array[4] = ((object)val/*cast due to constrained. prefix*/).ToString();
		array[5] = "; tgt: ";
		array[6] = visualTargetVessel.GetName();
		array[7] = "; tgt Pos: ";
		val = targetPosition;
		array[8] = ((object)val/*cast due to constrained. prefix*/).ToString();
		array[9] = "; pointingAtSelf: ";
		array[10] = pointingAtSelf.ToString();
		array[11] = "; tgt CosAngle ";
		array[12] = targetCosAngle.ToString();
		array[13] = "; wpn CosAngle ";
		array[14] = targetAdjustedMaxCosAngle.ToString();
		array[15] = "; Wpn Autofire ";
		array[16] = autoFire.ToString();
		return string.Concat(array);
	}

	private void OnEditorPartPlaced(Part p)
	{
		if (Object.op_Implicit((Object)(object)(p = ((PartModule)this).part)))
		{
			FindTurretInParents(((PartModule)this).part);
		}
	}

	private void FindTurretInParents(Part p)
	{
		if ((Object)(object)p == (Object)null)
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["customTurretID"].guiActiveEditor = false;
		}
		else if ((Object)(object)p.FindModuleImplementing<ModuleCustomTurret>() != (Object)null)
		{
			((BaseFieldList<BaseField, KSPField>)(object)((PartModule)this).Fields)["customTurretID"].guiActiveEditor = true;
		}
		else
		{
			FindTurretInParents(p.parent);
		}
	}

	private void Update()
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || ((PartModule)this).vessel.packed || !((PartModule)this).vessel.IsControllable)
		{
			return;
		}
		if (Object.op_Implicit((Object)(object)lowpassFilter))
		{
			if (Object.op_Implicit((Object)(object)InternalCamera.Instance) && InternalCamera.Instance.isActive)
			{
				((Behaviour)lowpassFilter).enabled = true;
			}
			else
			{
				((Behaviour)lowpassFilter).enabled = false;
			}
		}
		bool flag = false;
		if ((((PartModule)this).vessel.isActiveVessel || BDArmorySettings.REMOTE_SHOOTING) && !MapView.MapIsEnabled && !aiControlled)
		{
			flag = BDInputUtils.GetKey(CustomFireKey);
			if (flag)
			{
				EnableWeapon(secondaryFiring: true);
			}
			else if (weaponState == WeaponStates.EnabledForSecondaryFiring)
			{
				StandbyWeapon();
			}
		}
		if ((weaponState == WeaponStates.Enabled || weaponState == WeaponStates.EnabledForSecondaryFiring) && ((int)TimeWarp.WarpMode != 0 || TimeWarp.CurrentRate == 1f))
		{
			userFiring = ((weaponState == WeaponStates.Enabled && BDInputUtils.GetKey(BDInputSettingsFields.WEAP_FIRE_KEY) && !GUIUtils.CheckMouseIsOnGui()) | flag) && (((PartModule)this).vessel.isActiveVessel || BDArmorySettings.REMOTE_SHOOTING) && !MapView.MapIsEnabled && !aiControlled;
			if (!fireConditionCheck)
			{
				if (spinDownAnimation)
				{
					spinningDown = true;
				}
				if (!oneShotSound && wasFiring)
				{
					audioSource.Stop();
					wasFiring = false;
					audioSource2.PlayOneShot(overheatSound);
				}
			}
		}
		else
		{
			if (!oneShotSound)
			{
				audioSource.Stop();
			}
			autoFire = false;
			autoFireFailReason = "Disabled";
		}
		if (spinningDown && spinDownAnimation && hasFireAnimation)
		{
			for (int i = 0; i < fireState.Length; i++)
			{
				if (fireState[i].normalizedTime > 1f)
				{
					fireState[i].normalizedTime = 0f;
				}
				fireState[i].speed = fireAnimSpeed;
				fireAnimSpeed = Mathf.Lerp(fireAnimSpeed, 0f, 0.04f);
			}
		}
		if (!((PartModule)this).vessel.isActiveVessel)
		{
			return;
		}
		gauge.UpdateAmmoMeter((float)(((ammoCount >= (double)requestResourceAmount) ? ammoCount : 0.0) / ammoMaxCount));
		if (showReloadMeter)
		{
			if (BDArmorySettings.RUNWAY_PROJECT && BDArmorySettings.RUNWAY_PROJECT_ROUND == 41)
			{
				gauge.UpdateReloadMeter(timeSinceFired * BDArmorySettings.FIRE_RATE_OVERRIDE / 60f);
			}
			else
			{
				gauge.UpdateReloadMeter(timeSinceFired * roundsPerMinute / (float)fireTransforms.Length / 60f);
			}
		}
		if (isReloading)
		{
			gauge.UpdateReloadMeter(ReloadTimer);
		}
		gauge.UpdateHeatMeter(heat / maxHeat);
	}

	private void FixedUpdate()
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		if (!HighLogic.LoadedSceneIsFlight || ((PartModule)this).vessel.packed)
		{
			return;
		}
		if (!((PartModule)this).vessel.IsControllable)
		{
			if (weaponState != WeaponStates.PoweringDown && weaponState != WeaponStates.Disabled)
			{
				if (BDArmorySettings.DEBUG_WEAPONS)
				{
					Debug.Log((object)("[BDArmory.ModuleWeapon]: Vessel " + ((PartModule)this).vessel.vesselName + " is uncontrollable, disabling weapon " + ((Object)((PartModule)this).part).name));
				}
				DisableWeapon();
			}
			return;
		}
		UpdateHeat();
		if (weaponState == WeaponStates.Standby && ((int)TimeWarp.WarpMode != 0 || TimeWarp.CurrentRate == 1f))
		{
			aimOnly = true;
		}
		if ((weaponState == WeaponStates.Enabled || weaponState == WeaponStates.EnabledForSecondaryFiring) && ((int)TimeWarp.WarpMode != 0 || TimeWarp.CurrentRate == 1f))
		{
			aimAndFireIfPossible = true;
		}
		else if (eWeaponType == WeaponTypes.Laser)
		{
			if (!conicAoE)
			{
				for (int i = 0; i < laserRenderers.Length; i++)
				{
					((Renderer)laserRenderers[i]).enabled = false;
				}
			}
			else if (beamCone != null)
			{
				for (int j = 0; j < beamCone.Length; j++)
				{
					beamCone[j].SetActive(false);
				}
			}
		}
		GetAmmoCount(AmmoID, out ammoCount, out ammoMaxCount);
		if (!BeltFed)
		{
			ReloadWeapon();
		}
		if (crewserved)
		{
			CheckCrewed();
		}
	}

	private void UpdateMenus(bool visible)
	{
		((PartModule)this).Events["HideUI"].active = visible;
		((PartModule)this).Events["ShowUI"].active = !visible;
	}

	private void OnActionGroupEditorOpened()
	{
		((PartModule)this).Events["HideUI"].active = false;
		((PartModule)this).Events["ShowUI"].active = false;
	}

	private void OnActionGroupEditorClosed()
	{
		((PartModule)this).Events["HideUI"].active = false;
		((PartModule)this).Events["ShowUI"].active = true;
	}

	[KSPEvent(guiActiveEditor = true, guiName = "#LOC_BDArmory_HideWeaponGroupUI", active = false)]
	public void HideUI()
	{
		WeaponGroupWindow.HideGUI();
		UpdateMenus(visible: false);
	}

	[KSPEvent(guiActiveEditor = true, guiName = "#LOC_BDArmory_SetWeaponGroupUI", active = false)]
	public void ShowUI()
	{
		WeaponGroupWindow.ShowGUI(this);
		UpdateMenus(visible: true);
	}

	private void OnGUI()
	{
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_037b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0380: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_038c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_03af: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03da: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_03de: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_042e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0431: Unknown result type (might be due to invalid IL or missing references)
		//IL_0436: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Unknown result type (might be due to invalid IL or missing references)
		//IL_043d: Unknown result type (might be due to invalid IL or missing references)
		//IL_043f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0447: Unknown result type (might be due to invalid IL or missing references)
		//IL_044c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0451: Unknown result type (might be due to invalid IL or missing references)
		//IL_045b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)trajectoryRenderer != (Object)null && (!BDArmorySettings.DEBUG_LINES || (weaponState != WeaponStates.Enabled && weaponState != WeaponStates.EnabledForSecondaryFiring && weaponState != WeaponStates.Standby)))
		{
			((Renderer)trajectoryRenderer).enabled = false;
		}
		if (HighLogic.LoadedSceneIsFlight && (weaponState == WeaponStates.Enabled || weaponState == WeaponStates.EnabledForSecondaryFiring) && Object.op_Implicit((Object)(object)((PartModule)this).vessel) && !((PartModule)this).vessel.packed && ((PartModule)this).vessel.isActiveVessel && BDArmorySettings.DRAW_AIMERS && (MouseAimFlight.IsMouseAimActive || !aiControlled) && !MapView.MapIsEnabled && !pointingAtSelf && !isAPS)
		{
			float num = 30f;
			Vector3 val;
			if (BDArmorySettings.AIM_ASSIST)
			{
				if (targetAcquired && (GPSTarget || slaved || MouseAimFlight.IsMouseAimActive || (yawRange < 1f && maxPitch - minPitch < 1f)) && (BDArmorySettings.AIM_ASSIST_MODE || !Object.op_Implicit((Object)(object)turret)))
				{
					if (BDArmorySettings.AIM_ASSIST_MODE)
					{
						val = pointingAtPosition + fixedLeadOffset / targetDistance * pointingDistance;
					}
					else
					{
						Vector3 position = ((Component)this).transform.position;
						Vector3 val2 = finalAimTarget - ((Component)this).transform.position;
						val = position + val2.normalized * pointingDistance;
					}
					if (!slaved && !GPSTarget)
					{
						GUIUtils.DrawLineBetweenWorldPositions(pointingAtPosition, val, 2f, new Color(0f, 1f, 0f, 0.6f));
					}
					GUIUtils.DrawTextureOnWorldPos(pointingAtPosition, (Texture)(object)BDArmorySetup.Instance.greenDotTexture, new Vector2(6f, 6f), 0f);
				}
				else
				{
					val = bulletPrediction;
				}
				if (atprAcquired)
				{
					GUIUtils.DrawTextureOnWorldPos(atprTargetPosition, (Texture)(object)BDArmorySetup.Instance.openGreenSquare, new Vector2(20f, 20f), 0f);
				}
			}
			else
			{
				val = pointingAtPosition;
			}
			Texture2D texture = ((!(VectorUtils.Angle(Vector3d.op_Implicit(pointingAtPosition - ((Component)this).transform.position), Vector3d.op_Implicit(finalAimTarget - ((Component)this).transform.position)) < 1f)) ? BDArmorySetup.Instance.greenPointCircleTexture : BDArmorySetup.Instance.greenSpikedPointCircleTexture);
			GUIUtils.DrawTextureOnWorldPos(val, (Texture)(object)texture, new Vector2(num, num), 0f);
			if (BDArmorySettings.DEBUG_LINES && targetAcquired)
			{
				GUIUtils.DrawLineBetweenWorldPositions(fireTransforms[0].position, targetPosition, 2f, Color.blue);
			}
		}
		if (HighLogic.LoadedSceneIsEditor && BDArmorySetup.showWeaponAlignment && (!isAPS || dualModeAPS))
		{
			DrawAlignmentIndicator();
		}
		if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DEBUG_WEAPONS && (weaponState == WeaponStates.Enabled || weaponState == WeaponStates.EnabledForSecondaryFiring) && Object.op_Implicit((Object)(object)((PartModule)this).vessel) && !((PartModule)this).vessel.packed && !MapView.MapIsEnabled)
		{
			GUIUtils.MarkPosition(debugTargetPosition, ((Component)this).transform, Color.grey);
			Vector3 val3 = debugTargetPosition;
			GUIUtils.DrawLineBetweenWorldPositions(val3, val3 + debugRelVelAdj, 2f, Color.green);
			val3 += debugRelVelAdj;
			GUIUtils.DrawLineBetweenWorldPositions(val3, val3 + debugAccAdj, 2f, Color.magenta);
			val3 += debugAccAdj;
			GUIUtils.DrawLineBetweenWorldPositions(val3, val3 + debugGravAdj, 2f, Color.yellow);
			GUIUtils.MarkPosition(finalAimTarget, ((Component)this).transform, Color.cyan, 4f);
			if (targetInVisualRange && BDArmorySettings.AIMING_VISUAL_MALUS > 0f)
			{
				val3 += debugGravAdj;
				GUIUtils.DrawLineBetweenWorldPositions(val3, val3 + BDArmorySettings.AIMING_VISUAL_MALUS * kinematicAimMalus, 2f, Color.black);
			}
		}
	}

	private void Fire()
	{
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_030d: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Unknown result type (might be due to invalid IL or missing references)
		if (BDArmorySetup.GameIsPaused)
		{
			if (audioSource.isPlaying)
			{
				audioSource.Stop();
			}
			return;
		}
		float timeGap = GetTimeGap();
		if (timeSinceFired > timeGap && !isOverheated && !isReloading && !pointingAtSelf && (aiControlled || !GUIUtils.CheckMouseIsOnGui()) && WMgrAuthorized())
		{
			bool flag = false;
			if (!useRippleFire || barrelIndex == 0)
			{
				CheckLoadedAmmo();
			}
			for (float num = Mathf.Min(timeSinceFired - timeGap, TimeWarp.fixedDeltaTime); num > 0.0001f; num -= timeGap)
			{
				for (int i = 0; i < fireTransforms.Length; i++)
				{
					if (useRippleFire && fireState.Length != 1 && (!useRippleFire || i != barrelIndex))
					{
						continue;
					}
					if (CanFire(requestResourceAmount))
					{
						Transform val = fireTransforms[i];
						spinningDown = false;
						if (hasRecoil)
						{
							if (BDArmorySettings.RUNWAY_PROJECT_ROUND == 65)
							{
								((PartModule)this).part.rb.AddForceAtPosition(-val.forward * (S6R5dynamicRecoil * 2f / (roundsPerMinute / 60f)), val.position, (ForceMode)1);
							}
							else
							{
								((PartModule)this).part.rb.AddForceAtPosition(-val.forward * (bulletVelocity * (bulletMass * (float)ProjectileCount) / 1000f) * 1.4f * BDArmorySettings.RECOIL_FACTOR * recoilReduction, val.position, (ForceMode)1);
							}
						}
						if (!flag)
						{
							WeaponFX();
							flag = true;
						}
						sourceInfo.vessel = ((PartModule)this).vessel;
						sourceInfo.team = WeaponManager.teamString;
						sourceInfo.position = val.position;
						graphicsInfo.projectileColor = projectileColorC;
						graphicsInfo.startColor = startColorC;
						if (i == 0)
						{
							tracerIntervalCounter++;
						}
						if (tracerIntervalCounter > tracerInterval)
						{
							if (i == fireTransforms.Length - 1)
							{
								tracerIntervalCounter = 0;
							}
							graphicsInfo.tracerStartWidth = tracerStartWidth;
							graphicsInfo.tracerEndWidth = tracerEndWidth;
							graphicsInfo.tracerLength = tracerLength;
							graphicsInfo.tracerLuminance = tracerLuminance;
							graphicsInfo.smokeTexturePath = smokeTexturePath;
						}
						else
						{
							graphicsInfo.tracerStartWidth = nonTracerWidth;
							graphicsInfo.tracerEndWidth = nonTracerWidth;
							graphicsInfo.tracerLuminance = bulletLuminance;
							graphicsInfo.smokeTexturePath = "";
							if (!string.IsNullOrEmpty(smokeTexturePath))
							{
								graphicsInfo.projectileColor = Color.grey;
								graphicsInfo.startColor = Color.grey;
								graphicsInfo.tracerLength = 0f;
								graphicsInfo.tracerLuminance = -1f;
								graphicsInfo.projectileColor.a *= 0.5f;
							}
							graphicsInfo.startColor.a *= 0.5f;
							graphicsInfo.projectileColor.a *= 0.5f;
						}
						Vessel tgtVessel = null;
						float guidance = 0f;
						if ((Object)(object)visualTargetVessel != (Object)null && (targetAcquisitionType == TargetAcquisitionType.Radar || targetAcquisitionType == TargetAcquisitionType.Slaved))
						{
							tgtVessel = visualTargetVessel;
							guidance = bulletInfo.guidanceDPS;
						}
						float num2 = strengthMutator;
						if (instagib)
						{
							num2 = -1f;
						}
						timeFired = Time.time - num;
						MissileFire weaponManager = WeaponManager;
						if (isRippleFiring && Object.op_Implicit((Object)(object)weaponManager) && weaponManager.barrageStagger > 0f)
						{
							float num3 = Random.Range(0f - weaponManager.barrageStagger, weaponManager.barrageStagger);
							timeFired += num3;
						}
						PooledBullet.FireBullet(bulletInfo, ProjectileCount, sourceInfo, graphicsInfo, nukeInfo, bulletDrop, (isAPS && delayTime > -1f) ? (delayTime - Time.time) : (Mathf.Max(maxTargetingRange, defaultDetonationRange) / bulletVelocity * 1.1f), num, detonationRange, bulletTimeToCPA, isAPS, isAPS ? tgtRocket : null, isAPS ? tgtShell : null, resourceSteal, instagib ? (-1f) : num2, bulletDmgMult, addSourcePartVel: true, 0f, 0f, val.forward, isSubP: false, maxDeviation, tgtVessel, guidance, registerShot: true);
						heat += heatPerShot;
						RoundsRemaining++;
						if (BurstOverride)
						{
							autofireShotCount++;
						}
						if (isAPS && ((Object)(object)tgtShell != (Object)null || (Object)(object)tgtRocket != (Object)null))
						{
							((MonoBehaviour)this).StartCoroutine(KillIncomingProjectile(tgtShell, tgtRocket));
						}
					}
					else
					{
						spinningDown = true;
						if (!oneShotSound && wasFiring)
						{
							audioSource.Stop();
							wasFiring = false;
							audioSource2.PlayOneShot(overheatSound);
						}
					}
				}
			}
			if (fireState.Length > 1)
			{
				barrelIndex++;
				animIndex++;
				if ((!BurstFire || (BurstFire && RoundsRemaining >= RoundsPerMag)) && barrelIndex + 1 > fireTransforms.Length)
				{
					((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
					isRippleFiring = true;
					if (barrelIndex >= fireTransforms.Length)
					{
						barrelIndex = 0;
					}
				}
				if (animIndex >= fireState.Length)
				{
					animIndex = 0;
				}
			}
			else if (!BurstFire || (BurstFire && RoundsRemaining >= RoundsPerMag))
			{
				((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
				isRippleFiring = true;
			}
		}
		else
		{
			spinningDown = true;
		}
	}

	public bool CanFireSoon()
	{
		float timeGap = GetTimeGap();
		MissileFire weaponManager = WeaponManager;
		if ((Object)(object)weaponManager == (Object)null)
		{
			return false;
		}
		if (timeGap <= weaponManager.targetScanInterval)
		{
			return true;
		}
		return timeSinceFired >= timeGap - weaponManager.targetScanInterval;
	}

	private bool FireLaser()
	{
		float ammoPerShot = ((!pulseLaser) ? (requestResourceAmount * TimeWarp.fixedDeltaTime) : requestResourceAmount);
		float timeGap = GetTimeGap();
		beamDuration = Math.Min(timeGap * 0.8f, 0.1f);
		if (timeSinceFired > timeGap && !isOverheated && !pointingAtSelf && (aiControlled || !GUIUtils.CheckMouseIsOnGui()) && WMgrAuthorized())
		{
			if (CanFire(ammoPerShot))
			{
				string name = ((PartModule)this).vessel.GetName();
				if (pulseLaser)
				{
					for (float num = Mathf.Min(timeSinceFired - timeGap, TimeWarp.fixedDeltaTime); num > 0.0001f; num -= timeGap)
					{
						timeFired = Time.time - num;
						BDACompetitionMode.Instance.Scores.RegisterShot(name);
						if (!conicAoE)
						{
							LaserBeam(name);
						}
						else
						{
							MicrowaveBeam(name);
						}
					}
					heat += heatPerShot;
					if (fireState.Length > 1)
					{
						barrelIndex++;
						animIndex++;
						if ((!BurstFire || (BurstFire && RoundsRemaining >= RoundsPerMag)) && barrelIndex + 1 > fireTransforms.Length)
						{
							((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
							isRippleFiring = true;
							if (barrelIndex >= fireTransforms.Length)
							{
								barrelIndex = 0;
							}
						}
						if (animIndex >= fireState.Length)
						{
							animIndex = 0;
						}
					}
					else if (!BurstFire || (BurstFire && RoundsRemaining >= RoundsPerMag))
					{
						((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
						isRippleFiring = true;
					}
				}
				else
				{
					if (!conicAoE)
					{
						LaserBeam(name);
					}
					else
					{
						MicrowaveBeam(name);
					}
					heat += heatPerShot * TimeWarp.CurrentRate;
					BeamTracker += 0.02f;
					if (BeamTracker > beamScoreTime)
					{
						BDACompetitionMode.Instance.Scores.RegisterShot(name);
					}
					timeFired = Time.time;
				}
				if (!BeltFed)
				{
					RoundsRemaining++;
				}
				if (BurstOverride)
				{
					autofireShotCount++;
				}
				return true;
			}
			return false;
		}
		return false;
	}

	private void LaserBeam(string vesselname)
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f93: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f98: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eb1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eb9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ebf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ec4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ec9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ece: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ed7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ef3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ef8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f26: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f2c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f51: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f57: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e84: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e8e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e93: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e98: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e9d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ea2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e53: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e63: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e68: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e6d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e72: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e77: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e33: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e41: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e46: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d63: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0393: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d7c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0daa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0db0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dd5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ddb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0998: Unknown result type (might be due to invalid IL or missing references)
		//IL_09cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_09fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a01: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d0a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d0f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d13: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d35: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_043a: Unknown result type (might be due to invalid IL or missing references)
		//IL_043f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c6c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c72: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c78: Unknown result type (might be due to invalid IL or missing references)
		//IL_097b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0981: Unknown result type (might be due to invalid IL or missing references)
		//IL_0987: Unknown result type (might be due to invalid IL or missing references)
		//IL_0472: Unknown result type (might be due to invalid IL or missing references)
		//IL_047e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0483: Unknown result type (might be due to invalid IL or missing references)
		//IL_0488: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a71: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a76: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a7b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a7f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a8b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a91: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0538: Unknown result type (might be due to invalid IL or missing references)
		//IL_0541: Unknown result type (might be due to invalid IL or missing references)
		//IL_0546: Unknown result type (might be due to invalid IL or missing references)
		//IL_054b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0552: Unknown result type (might be due to invalid IL or missing references)
		//IL_0557: Unknown result type (might be due to invalid IL or missing references)
		//IL_055c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0561: Unknown result type (might be due to invalid IL or missing references)
		//IL_0518: Unknown result type (might be due to invalid IL or missing references)
		//IL_0581: Unknown result type (might be due to invalid IL or missing references)
		//IL_05df: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0661: Unknown result type (might be due to invalid IL or missing references)
		//IL_0666: Unknown result type (might be due to invalid IL or missing references)
		if (BDArmorySetup.GameIsPaused)
		{
			if (audioSource.isPlaying)
			{
				audioSource.Stop();
			}
			return;
		}
		WeaponFX();
		for (int i = 0; i < fireTransforms.Length; i++)
		{
			if (!useRippleFire || !pulseLaser || fireState.Length == 1 || (useRippleFire && i == barrelIndex))
			{
				float num = 0f;
				float num2 = laserDamage;
				Transform val = fireTransforms[i];
				LineRenderer val2 = laserRenderers[i];
				Vector3 val3 = val.forward;
				_ = Vector3.zero;
				Vector3 val4 = val.forward;
				if (pulseLaser)
				{
					val3 = VectorUtils.GaussianDirectionDeviation(val.forward, maxDeviation / 2f);
					val4 = val3.normalized;
				}
				Ray val5 = new Ray(val.position, val3);
				val2.useWorldSpace = false;
				val2.SetPosition(0, Vector3.zero);
				float magnitude;
				Vector3 val6;
				if (!isAPS)
				{
					magnitude = maxTargetingRange;
				}
				else if (!((Object)(object)tgtShell != (Object)null))
				{
					if (!((Object)(object)tgtRocket != (Object)null))
					{
						magnitude = maxTargetingRange;
					}
					else
					{
						val6 = tgtRocket.currentPosition - val.position;
						magnitude = val6.magnitude;
					}
				}
				else
				{
					val6 = tgtShell.currentPosition - val.position;
					magnitude = val6.magnitude;
				}
				float num3 = magnitude;
				int num4 = Physics.RaycastNonAlloc(val5, laserHits, num3, 76185601);
				if (num4 == laserHits.Length)
				{
					laserHits = Physics.RaycastAll(val5, num3, 76185601);
					num4 = laserHits.Length;
				}
				if (num4 > 0)
				{
					using IEnumerator<RaycastHit> enumerator = (from x in laserHits.Take(num4)
						orderby x.distance
						select x).GetEnumerator();
					Vector3 val7 = Vector3.zero;
					if (enumerator.MoveNext())
					{
						RaycastHit current = enumerator.Current;
						Part componentInParent = ((Component)current.collider).gameObject.GetComponentInParent<Part>();
						if ((Object)(object)componentInParent != (Object)null)
						{
							val7 = Vector3d.op_Implicit(componentInParent.vessel.Velocity() - BDKrakensbane.FrameVelocityV3f);
						}
					}
					RaycastHit val8 = enumerator.Current;
					val2.useWorldSpace = true;
					laserPoint = val8.point + TimeWarp.fixedDeltaTime * val7;
					val2.SetPosition(0, val.position + ((PartModule)this).part.rb.velocity * Time.fixedDeltaTime);
					val2.SetPosition(1, laserPoint);
					KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val8.collider).gameObject);
					Part val9 = (Object.op_Implicit((Object)(object)componentUpwards) ? ((PartModule)componentUpwards).part : ((Component)val8.collider).gameObject.GetComponentInParent<Part>());
					float distance = val8.distance;
					num2 = ((laserDamage > 0f) ? LaserDamage(laserDamage, tanAngle, aperture, distance, val.position, val8.point) : laserDamage);
					if (Object.op_Implicit((Object)(object)val9) && Object.op_Implicit((Object)(object)val9.vessel) && (Object)(object)val9.vessel != (Object)(object)((PartModule)this).vessel)
					{
						if (instagib)
						{
							val9.AddInstagibDamage();
							Vector3 point = val8.point;
							string soundPath = explSoundPath;
							string vesselName = ((PartModule)this).vessel.vesselName;
							Part val10 = val9;
							val6 = default;
							Vector3 direction = val6;
							Part hitpart = val10;
							val6 = default;
							ExplosionFx.CreateExplosion(point, 1f, "BDArmory/Models/explosion/explosion", soundPath, ExplosionSourceType.Bullet, 0f, null, vesselName, null, null, direction, 100f, isfx: false, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, hitpart, 1f, -1f, val6);
						}
						else if (electroLaser || HeatRay)
						{
							if (electroLaser)
							{
								if (!VesselModuleRegistry.IgnoredVesselTypes.Contains(val9.vessel.vesselType))
								{
									float num5 = laserDamage * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * (BDArmorySettings.DMG_MULTIPLIER / 100f);
									float num6 = float.PositiveInfinity;
									Vector3 val11 = Vector3.zero;
									float num7 = float.PositiveInfinity;
									foreach (ModuleCommand moduleCommand in VesselModuleRegistry.GetModuleCommands(val9.vessel))
									{
										val6 = ((Component)((PartModule)moduleCommand).part).transform.position - ((Component)val9).transform.position;
										float sqrMagnitude = val6.sqrMagnitude;
										if (sqrMagnitude < num6)
										{
											val11 = ((Component)((PartModule)moduleCommand).part).transform.position - ((Component)val9).transform.position;
											num6 = sqrMagnitude;
										}
									}
									num7 = val11.magnitude;
									Ray val12 = new Ray(((Component)val9).transform.position, val11);
									int num8 = Physics.RaycastNonAlloc(val12, electrolaserHits, num7, 67108865);
									if (num8 == electrolaserHits.Length)
									{
										electrolaserHits = Physics.RaycastAll(val12, num7, 67108865);
										num8 = electrolaserHits.Length;
									}
									Ray val13 = new Ray(val12.origin + num7 * val12.direction, -val12.direction);
									int num9 = Physics.RaycastNonAlloc(val13, reverseELHits, num7, 67108865);
									if (num9 == reverseELHits.Length)
									{
										reverseELHits = Physics.RaycastAll(val13, num7, 67108865);
										num9 = reverseELHits.Length;
									}
									for (int num10 = 0; num10 < num9; num10++)
									{
										reverseELHits[num10].distance = num7 - reverseELHits[num10].distance;
										reverseELHits[num10].normal = -reverseELHits[num10].normal;
									}
									int num11 = num8 + num9;
									if (orderedELHits.Length < num11)
									{
										Array.Resize(ref orderedELHits, num11);
									}
									Array.Copy(electrolaserHits, orderedELHits, num8);
									Array.Copy(reverseELHits, 0, orderedELHits, num8, num9);
									Array.Sort(reverseELHits, 0, num11, RaycastHitComparer.raycastHitComparer);
									bool flag = false;
									for (int num12 = 0; num12 < num11; num12++)
									{
										val8 = orderedELHits[num12];
										Part componentInParent2 = ((Component)val8.collider).GetComponentInParent<Part>();
										if ((Object)(object)componentInParent2 == (Object)null || ProjectileUtils.IsIgnoredPart(componentInParent2) || (Object)(object)componentInParent2.vessel != (Object)(object)val9.vessel)
										{
											continue;
										}
										HitpointTracker hitpointTracker = componentInParent2.FindModuleImplementing<HitpointTracker>();
										if (!((Object)(object)hitpointTracker != (Object)null) || !((Object)(object)componentInParent2.Rigidbody != (Object)null))
										{
											continue;
										}
										if (hitpointTracker.Diffusivity > 15f)
										{
											flag = !(hitpointTracker.HullMassAdjust < 0f);
											continue;
										}
										if (hitpointTracker.HullMassAdjust >= 0f)
										{
											if (!flag)
											{
												num5 -= 2f * hitpointTracker.Armor;
												flag = true;
											}
											continue;
										}
										if (!flag)
										{
											num5 -= 2f * hitpointTracker.Armor;
										}
										if (!(num5 > 100f))
										{
											break;
										}
										num5 /= 4f;
										flag = true;
									}
									if (num5 > 0f)
									{
										ModuleDrainEC moduleDrainEC = val9.vessel.rootPart.FindModuleImplementing<ModuleDrainEC>();
										if ((Object)(object)moduleDrainEC == (Object)null)
										{
											moduleDrainEC = (ModuleDrainEC)(object)val9.vessel.rootPart.AddModule("ModuleDrainEC", false);
										}
										moduleDrainEC.softEMP = true;
										moduleDrainEC.incomingDamage = num5;
										num = num5;
										if (BDArmorySettings.DEBUG_WEAPONS)
										{
											Debug.Log((object)$"[BDArmory.ModuleWeapon]: {val9.vessel.GetName()} receiving {laserDamage * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * (BDArmorySettings.DMG_MULTIPLIER / 100f)} EMP damage, passing through {num11} parts; EMP buildup applied: {num5}");
										}
									}
								}
								else
								{
									val9.skinTemperature += (double)(num2 * (pulseLaser ? 1f : (TimeWarp.fixedDeltaTime * (BDArmorySettings.DMG_MULTIPLIER / 100f))));
									if (BDArmorySettings.DEBUG_WEAPONS)
									{
										Debug.Log((object)$"[BDArmory.ModuleWeapon]: Heatray Applying {num} heat to {((Object)val9).name}");
									}
								}
							}
						}
						else
						{
							HitpointTracker component = ((Component)val9).GetComponent<HitpointTracker>();
							if (laserDamage > 0f)
							{
								if ((Object)(object)component != (Object)null)
								{
									num = num2 * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * Mathf.Clamp(1f - BDAMath.Sqrt(component.Diffusivity * (component.Density / 1000f)) * component.Armor / num2, 0.005f, 1f);
								}
								else
								{
									num = num2;
									if (!pulseLaser)
									{
										num = num2 * TimeWarp.fixedDeltaTime;
									}
								}
								val9.ReduceArmor(num);
								val9.AddDamage(num);
								if (BDArmorySettings.DEBUG_WEAPONS)
								{
									Debug.Log((object)$"[BDArmory.ModuleWeapon]: Damage Applied to {((Object)val9).name} on {val9.vessel.GetName()}: {num}");
								}
								if (pulseLaser)
								{
									float num13 = caliber;
									float penetrationFactor = 1f + num / num2;
									bool hEpulses = HEpulses;
									string name = ((PartModule)this).part.vessel.GetName();
									RaycastHit hitLoc = val8;
									val6 = default;
									BattleDamageHandler.CheckDamageFX(val9, num13, penetrationFactor, hEpulses, incendiary: false, name, hitLoc, firsthit: false, cockpitPen: false, val6);
								}
							}
							if (HEpulses)
							{
								Vector3 point2 = val8.point;
								float tntMassEquivalent = laserDamage / 10000f;
								string text = explModelPath;
								string soundPath2 = explSoundPath;
								string vesselName2 = ((PartModule)this).vessel.vesselName;
								Part val10 = val9;
								val6 = default;
								Vector3 direction2 = val6;
								Part hitpart2 = val10;
								val6 = default;
								ExplosionFx.CreateExplosion(point2, tntMassEquivalent, text, soundPath2, ExplosionSourceType.Bullet, 1f, null, vesselName2, null, null, direction2, 100f, isfx: false, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, hitpart2, 1f, -1f, val6);
							}
							if (Impulse != 0f)
							{
								if (!pulseLaser)
								{
									Impulse *= TimeWarp.fixedDeltaTime;
								}
								if ((Object)(object)val9.rb != (Object)null && val9.rb.mass > 0f)
								{
									Rigidbody rb = val9.rb;
									val6 = ((Component)val9).transform.position - val.position;
									rb.AddForceAtPosition(val6.normalized * Impulse, laserPoint, (ForceMode)1);
									if (BDArmorySettings.DEBUG_WEAPONS)
									{
										Debug.Log((object)$"[BDArmory.ModuleWeapon]: Impulse of {Impulse} Applied to {val9.vessel.GetName()}");
									}
									num += Impulse / 100f;
								}
							}
							if (graviticWeapon && (Object)(object)val9.rb != (Object)null && val9.rb.mass > 0f)
							{
								float num14 = BDArmorySettings.WEAPON_FX_DURATION;
								if (!pulseLaser)
								{
									num14 = BDArmorySettings.WEAPON_FX_DURATION * TimeWarp.fixedDeltaTime;
								}
								ModuleMassAdjust moduleMassAdjust = val9.FindModuleImplementing<ModuleMassAdjust>();
								if ((Object)(object)moduleMassAdjust == (Object)null)
								{
									moduleMassAdjust = (ModuleMassAdjust)(object)val9.AddModule("ModuleMassAdjust", false);
								}
								moduleMassAdjust.massMod += massAdjustment * TimeWarp.fixedDeltaTime;
								moduleMassAdjust.duration += num14;
								if (BDArmorySettings.DEBUG_WEAPONS)
								{
									Debug.Log((object)$"[BDArmory.ModuleWeapon]: Gravitic Buildup Applied to {val9.vessel.GetName()}: {massAdjustment}t added");
								}
								num += massAdjustment * 100f;
							}
						}
						string name2 = val9.vessel.GetName();
						if (BDACompetitionMode.Instance.Scores.RegisterBulletDamage(vesselname, name2, Mathf.Abs(num)))
						{
							if (pulseLaser || (!pulseLaser && ScoreAccumulator > beamScoreTime))
							{
								ScoreAccumulator = 0f;
								BDACompetitionMode.Instance.Scores.RegisterBulletHit(vesselname, name2, WeaponName, distance);
								if (!pulseLaser && laserDamage > 0f)
								{
									float num15 = caliber;
									float penetrationFactor2 = 1f + num / num2;
									bool hEpulses2 = HEpulses;
									string name3 = ((PartModule)this).part.vessel.GetName();
									RaycastHit hitLoc2 = val8;
									val6 = default;
									BattleDamageHandler.CheckDamageFX(val9, num15, penetrationFactor2, hEpulses2, incendiary: false, name3, hitLoc2, firsthit: false, cockpitPen: false, val6);
								}
								if (ProjectileUtils.isReportingWeapon(((PartModule)this).part) && BDACompetitionMode.Instance.competitionIsActive)
								{
									string message = $"{name2} hit by {vesselname}'s {OriginalShortName} at {distance:F3}m!";
									BDACompetitionMode.Instance.competitionStatus.Add(message);
								}
							}
							else
							{
								ScoreAccumulator += TimeWarp.fixedDeltaTime;
							}
						}
						if (timeSinceFired > 0f && BDArmorySettings.BULLET_HITS)
						{
							Vector3 point3 = val8.point;
							RaycastHit hit = val8;
							Vector3 normal = val8.normal;
							string name4 = WeaponManager.Team.Name;
							val6 = default;
							BulletHitFX.CreateBulletHit(val9, point3, hit, normal, ricochet: false, 10f, 0f, name4, val6);
						}
						goto IL_0f64;
					}
					if (electroLaser || HeatRay)
					{
						continue;
					}
					if (!BDArmorySettings.PAINTBALL_MODE)
					{
						ProjectileUtils.CheckBuildingHit(val8, num2, pulseLaser);
					}
					if (HEpulses)
					{
						Vector3 point4 = val8.point;
						float tntMassEquivalent2 = num2 / 10000f;
						string text2 = explModelPath;
						string soundPath3 = explSoundPath;
						string vesselName3 = ((PartModule)this).vessel.vesselName;
						val6 = default;
						Vector3 direction3 = val6;
						val6 = default;
						ExplosionFx.CreateExplosion(point4, tntMassEquivalent2, text2, soundPath3, ExplosionSourceType.Bullet, 1f, null, vesselName3, null, null, direction3, 100f, isfx: false, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, null, 1f, -1f, val6);
					}
					goto IL_0f64;
				}
				if (isAPS && !pulseLaser)
				{
					laserPoint = ((Component)val2).transform.InverseTransformPoint(((Object)(object)tgtShell != (Object)null) ? (tgtShell.currentPosition - TimeWarp.fixedDeltaTime * BDKrakensbane.FrameVelocityV3f) : (((Object)(object)tgtRocket != (Object)null) ? (tgtRocket.currentPosition + TimeWarp.fixedDeltaTime * (tgtRocket.currentVelocity - BDKrakensbane.FrameVelocityV3f)) : (val4 * maxTargetingRange + val.position)));
				}
				else
				{
					laserPoint = ((Component)val2).transform.InverseTransformPoint(val4 * maxTargetingRange + val.position);
				}
				val2.SetPosition(1, laserPoint);
				if (HEpulses)
				{
					Vector3 position = val.position + val3 * num3;
					float tntMassEquivalent3 = num2 / 10000f;
					string text3 = explModelPath;
					string soundPath4 = explSoundPath;
					string vesselName4 = ((PartModule)this).vessel.vesselName;
					val6 = default;
					Vector3 direction4 = val6;
					val6 = default;
					ExplosionFx.CreateExplosion(position, tntMassEquivalent3, text3, soundPath4, ExplosionSourceType.Bullet, 1f, null, vesselName4, null, null, direction4, 100f, isfx: false, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, null, 1f, -1f, val6);
				}
			}
			goto IL_0f64;
			IL_0f64:
			if (BDArmorySettings.DISCO_MODE)
			{
				projectileColorC = Color.HSVToRGB(Mathf.Lerp(tracerEndWidth, (float)(grow ? 1 : 0), 0.35f), 1f, 1f);
				tracerStartWidth = Mathf.Lerp(tracerStartWidth, grow ? 1f : 0.05f, 0.35f);
				tracerEndWidth = Mathf.Lerp(tracerEndWidth, grow ? 1f : 0.05f, 0.35f);
				if (grow && (double)tracerStartWidth > 0.95)
				{
					grow = false;
				}
				if (!grow && tracerStartWidth < 0.06f)
				{
					grow = true;
				}
				UpdateLaserSpecifics(newColor: true, dynamicFX, newWidth: true, newOffset: false);
			}
		}
	}

	private float LaserDamage(float laserDamage, float tanAngle, float aperture, float distance, Vector3 firingPoint, Vector3 hitPoint)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		bool num = (FlightGlobals.currentMainBody.ocean && FlightGlobals.getAltitudeAtPos(firingPoint) < 0f) || (FlightGlobals.currentMainBody.ocean && FlightGlobals.getAltitudeAtPos(hitPoint) < 0f);
		float num2 = (float)FlightGlobals.getAtmDensity(FlightGlobals.getStaticPressure(Vector3d.op_Implicit(firingPoint)), FlightGlobals.getExternalTemperature(Vector3d.op_Implicit(firingPoint), (CelestialBody)null), (CelestialBody)null);
		float num3 = (float)FlightGlobals.getAtmDensity(FlightGlobals.getStaticPressure(Vector3d.op_Implicit(hitPoint)), FlightGlobals.getExternalTemperature(Vector3d.op_Implicit(hitPoint), (CelestialBody)null), (CelestialBody)null);
		float num4 = (num2 + num3) / 2f;
		float num5 = (num ? BDArmorySettings.LASER_WATER_GAMMA : BDArmorySettings.LASER_ATM_GAMMA);
		float num6 = (num ? 1f : Mathf.Max(0f, num4 / 1.225f));
		float num7 = Mathf.Exp((0f - num5) * distance * num6);
		float num8 = 1f + 2f * distance * tanAngle / aperture;
		return laserDamage * num7 / (num8 * num8);
	}

	private void MicrowaveBeam(string vesselname)
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_053e: Unknown result type (might be due to invalid IL or missing references)
		//IL_054a: Unknown result type (might be due to invalid IL or missing references)
		//IL_055c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0561: Unknown result type (might be due to invalid IL or missing references)
		//IL_0566: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0610: Unknown result type (might be due to invalid IL or missing references)
		//IL_0616: Unknown result type (might be due to invalid IL or missing references)
		//IL_063c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0642: Unknown result type (might be due to invalid IL or missing references)
		//IL_0739: Unknown result type (might be due to invalid IL or missing references)
		//IL_076b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0771: Unknown result type (might be due to invalid IL or missing references)
		//IL_0797: Unknown result type (might be due to invalid IL or missing references)
		//IL_079d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0870: Unknown result type (might be due to invalid IL or missing references)
		//IL_0882: Unknown result type (might be due to invalid IL or missing references)
		//IL_0887: Unknown result type (might be due to invalid IL or missing references)
		//IL_088c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0890: Unknown result type (might be due to invalid IL or missing references)
		//IL_089c: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a3: Unknown result type (might be due to invalid IL or missing references)
		if (BDArmorySetup.GameIsPaused)
		{
			if (audioSource.isPlaying)
			{
				audioSource.Stop();
			}
			return;
		}
		WeaponFX();
		float num = 0f;
		float num2 = laserDamage;
		float num3 = engageRangeMax / 1000f;
		float num4 = Mathf.Tan(beamFOV * ((float)Math.PI / 180f)) * num3;
		Vector3 localScale = new Vector3(num4, num4, num3);
		for (int i = 0; i < fireTransforms.Length; i++)
		{
			if (!useRippleFire || !pulseLaser || fireState.Length == 1 || (useRippleFire && i == barrelIndex))
			{
				beamCone[i].SetActive(true);
				beamCone[i].transform.position = fireTransforms[i].position;
				beamCone[i].transform.localScale = localScale;
				beamCone[i].transform.rotation = fireTransforms[i].rotation;
			}
		}
		using List<Vessel>.Enumerator enumerator = BDATargetManager.LoadedVessels.GetEnumerator();
		RaycastHit val4 = default;
		while (enumerator.MoveNext())
		{
			if ((Object)(object)enumerator.Current == (Object)null || !enumerator.Current.loaded || VesselModuleRegistry.IgnoredVesselTypes.Contains(enumerator.Current.vesselType) || Vector3.Angle(enumerator.Current.CoM - ((Component)fireTransforms[0]).transform.position, fireTransforms[0].forward) > beamFOV / 2f || enumerator.Current.IsUnderwater())
			{
				continue;
			}
			if (!friendlyFire)
			{
				MissileFire module = VesselModuleRegistry.GetModule<MissileFire>(enumerator.Current);
				if ((Object)(object)module == (Object)null || module.Team == WeaponManager.Team)
				{
					continue;
				}
			}
			if ((!enumerator.Current.Splashed && ((PartModule)this).vessel.IsUnderwater()) || (Object)(object)enumerator.Current == (Object)(object)((PartModule)this).vessel)
			{
				continue;
			}
			Vector3 val = enumerator.Current.CoM - ((Component)fireTransforms[0]).transform.position;
			float magnitude = val.magnitude;
			if (magnitude > maxTargetingRange)
			{
				continue;
			}
			num2 = MicrowaveDamage(laserDamage, microwaveDirectivity, magnitude);
			if (electroLaser)
			{
				float num5 = num2 * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * (BDArmorySettings.DMG_MULTIPLIER / 100f);
				Vector3 val2 = Vector3.zero;
				float num6 = 0f;
				foreach (ModuleCommand moduleCommand in VesselModuleRegistry.GetModuleCommands(enumerator.Current))
				{
					val2 = ((Component)((PartModule)moduleCommand).part).transform.position - ((Component)fireTransforms[barrelIndex]).transform.position;
					float magnitude2 = val2.magnitude;
					Ray val3 = new Ray(fireTransforms[barrelIndex].position, val2);
					int num7 = Physics.RaycastNonAlloc(val3, electrolaserHits, magnitude2, 67108865);
					if (num7 == electrolaserHits.Length)
					{
						electrolaserHits = Physics.RaycastAll(val3, magnitude2, 67108865);
						num7 = electrolaserHits.Length;
					}
					float num8 = 0f;
					for (int j = 0; j < num7; j++)
					{
						Part componentInParent = ((Component)electrolaserHits[j].collider).GetComponentInParent<Part>();
						if ((Object)(object)componentInParent == (Object)null || ProjectileUtils.IsIgnoredPart(componentInParent))
						{
							continue;
						}
						HitpointTracker hitpointTracker = componentInParent.FindModuleImplementing<HitpointTracker>();
						if ((Object)(object)hitpointTracker != (Object)null && (Object)(object)componentInParent.Rigidbody != (Object)null)
						{
							if (hitpointTracker.Diffusivity > 15f)
							{
								num8 += hitpointTracker.Armor;
							}
							if (hitpointTracker.HullMassAdjust >= 0f)
							{
								num8 += componentInParent.mass * 4f;
							}
						}
					}
					if (num6 < num8)
					{
						num6 = num8;
					}
				}
				num5 -= num6;
				if (num5 > 0f)
				{
					ModuleDrainEC moduleDrainEC = enumerator.Current.rootPart.FindModuleImplementing<ModuleDrainEC>();
					if ((Object)(object)moduleDrainEC == (Object)null)
					{
						moduleDrainEC = (ModuleDrainEC)(object)enumerator.Current.rootPart.AddModule("ModuleDrainEC", false);
					}
					moduleDrainEC.softEMP = true;
					moduleDrainEC.incomingDamage = num5;
					num = num5;
					Debug.Log((object)$"[BDArmory.ModuleWeapon]: {enumerator.Current.GetName()} receiving {num5} EMP damage; EMP buildup applied: {num2 * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * (BDArmorySettings.DMG_MULTIPLIER / 100f)}; reduction from armor: {num6}");
				}
			}
			else
			{
				using List<Part>.Enumerator enumerator3 = enumerator.Current.Parts.GetEnumerator();
				while (enumerator3.MoveNext())
				{
					if ((Object)(object)enumerator3.Current == (Object)null || ProjectileUtils.IsIgnoredPart(enumerator3.Current) || !Physics.Raycast(new Ray(fireTransforms[barrelIndex].position, enumerator3.Current.CenterOfDisplacement - fireTransforms[barrelIndex].position), ref val4, maxTargetingRange, 67665921))
					{
						continue;
					}
					Part val5 = ((Component)val4.collider).gameObject.GetComponentInParent<Part>();
					KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val4.collider).gameObject);
					if ((Object)(object)componentUpwards != (Object)null)
					{
						val5 = ((PartModule)componentUpwards).part;
					}
					if (!((Object)(object)val5 != (Object)null))
					{
						continue;
					}
					if (instagib)
					{
						val5.AddInstagibDamage();
						Vector3 position = ((Component)val5).transform.position;
						string soundPath = explSoundPath;
						string vesselName = ((PartModule)this).vessel.vesselName;
						Part val6 = val5;
						val = default;
						Vector3 direction = val;
						Part hitpart = val6;
						val = default;
						ExplosionFx.CreateExplosion(position, 1f, "BDArmory/Models/explosion/explosion", soundPath, ExplosionSourceType.Bullet, 0f, null, vesselName, null, null, direction, 100f, isfx: false, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, hitpart, 1f, -1f, val);
					}
					else
					{
						if (!((Object)(object)val5 == (Object)(object)enumerator3.Current))
						{
							continue;
						}
						HitpointTracker component = ((Component)val5).GetComponent<HitpointTracker>();
						if (laserDamage > 0f)
						{
							if ((Object)(object)component != (Object)null)
							{
								num = num2 * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * Mathf.Clamp(1f - BDAMath.Sqrt(component.Diffusivity * (component.Density / 1000f)) * component.Armor / num2, 0.005f, 1f);
							}
							else
							{
								num = num2;
								if (!pulseLaser)
								{
									num = num2 * TimeWarp.fixedDeltaTime;
								}
							}
							val5.ReduceArmor(num);
							val5.AddDamage(num);
							if (BDArmorySettings.DEBUG_WEAPONS)
							{
								Debug.Log((object)$"[BDArmory.ModuleWeapon]: Damage Applied to {((Object)val5).name} on {val5.vessel.GetName()}: {num}");
							}
						}
						if (HEpulses)
						{
							Vector3 point = val4.point;
							float tntMassEquivalent = num2 / 10000f;
							string text = explModelPath;
							string soundPath2 = explSoundPath;
							string vesselName2 = ((PartModule)this).vessel.vesselName;
							Part val6 = val5;
							val = default;
							Vector3 direction2 = val;
							Part hitpart2 = val6;
							val = default;
							ExplosionFx.CreateExplosion(point, tntMassEquivalent, text, soundPath2, ExplosionSourceType.Bullet, 1f, null, vesselName2, null, null, direction2, 100f, isfx: false, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, hitpart2, 1f, -1f, val);
						}
						if (HeatRay)
						{
							float num9 = num2 * (pulseLaser ? 1f : TimeWarp.fixedDeltaTime) * (BDArmorySettings.DMG_MULTIPLIER / 100f);
							Part val7 = val5;
							val7.skinTemperature += (double)num9;
							if (BDArmorySettings.DEBUG_WEAPONS)
							{
								Debug.Log((object)$"[BDArmory.ModuleWeapon]: Heatray Applying {num9} heat to {((Object)val5).name}");
							}
							num += num9;
						}
						if (Impulse != 0f)
						{
							if (!pulseLaser)
							{
								Impulse *= TimeWarp.fixedDeltaTime;
							}
							if ((Object)(object)val5.rb != (Object)null && val5.rb.mass > 0f)
							{
								Rigidbody rb = val5.rb;
								val = ((Component)val5).transform.position - fireTransforms[barrelIndex].position;
								rb.AddForceAtPosition(val.normalized * Impulse, val5.CenterOfDisplacement, (ForceMode)1);
								if (BDArmorySettings.DEBUG_WEAPONS)
								{
									Debug.Log((object)$"[BDArmory.ModuleWeapon]: Impulse of {Impulse} Applied to {val5.vessel.GetName()}");
								}
								num += Impulse / 100f;
							}
						}
						if (graviticWeapon && (Object)(object)val5.rb != (Object)null && val5.rb.mass > 0f)
						{
							float num10 = BDArmorySettings.WEAPON_FX_DURATION;
							if (!pulseLaser)
							{
								num10 = BDArmorySettings.WEAPON_FX_DURATION * TimeWarp.fixedDeltaTime;
							}
							ModuleMassAdjust moduleMassAdjust = val5.FindModuleImplementing<ModuleMassAdjust>();
							if ((Object)(object)moduleMassAdjust == (Object)null)
							{
								moduleMassAdjust = (ModuleMassAdjust)(object)val5.AddModule("ModuleMassAdjust", false);
							}
							moduleMassAdjust.massMod += massAdjustment * TimeWarp.fixedDeltaTime;
							moduleMassAdjust.duration += num10;
							if (BDArmorySettings.DEBUG_WEAPONS)
							{
								Debug.Log((object)$"[BDArmory.ModuleWeapon]: Gravitic Buildup Applied to {val5.vessel.GetName()}: {massAdjustment}t added");
							}
							num += massAdjustment * 100f;
						}
					}
				}
			}
			string name = enumerator.Current.GetName();
			if (!BDACompetitionMode.Instance.Scores.RegisterBulletDamage(vesselname, name, Mathf.Abs(num)))
			{
				continue;
			}
			if (pulseLaser || (!pulseLaser && ScoreAccumulator > beamScoreTime))
			{
				ScoreAccumulator = 0f;
				BDACompetitionMode.Instance.Scores.RegisterBulletHit(vesselname, name, WeaponName, magnitude);
				if (ProjectileUtils.isReportingWeapon(((PartModule)this).part) && BDACompetitionMode.Instance.competitionIsActive)
				{
					string message = $"{name} hit by {vesselname}'s {OriginalShortName} at {magnitude:F3}m!";
					BDACompetitionMode.Instance.competitionStatus.Add(message);
				}
			}
			else
			{
				ScoreAccumulator += TimeWarp.fixedDeltaTime;
			}
		}
	}

	private float MicrowaveDamage(float baseDamage, float directivity, float distance)
	{
		return baseDamage / (1f + (float)Math.PI * 4f / directivity * distance * distance);
	}

	public void SetupLaserSpecifics()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Expected Obj, but got Unknown
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Expected Obj, but got Unknown
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		if (HighLogic.LoadedSceneIsFlight)
		{
			audioSource.clip = fireSound;
		}
		Color val = GUIUtils.ParseColor255(projectileColor);
		val.a /= 2f;
		microwaveDirectivity = 2f / (1f - Mathf.Cos(Mathf.Atan(tanAngle)));
		if (conicAoE)
		{
			GameObject model = GameDatabase.Instance.GetModel(laserModelPath);
			model.SetActive(false);
			beamConeFX = ObjectPool.CreateObjectPool(model, 10, canGrow: true, destroyOnLoad: true);
			if ((Object)(object)beamConeFX != (Object)null)
			{
				for (int i = 0; i < fireTransforms.Length; i++)
				{
					Transform val2 = fireTransforms[i];
					beamCone[i] = beamConeFX.GetPooledObject();
					beamCone[i].transform.SetPositionAndRotation(val2.position, val2.rotation);
					beamCone[i].transform.localScale = Vector3.zero;
					r_cone[i] = beamCone[i].GetComponentInChildren<Renderer>();
					r_cone[i].material = new Material(Shader.Find("KSP/Particles/Additive"));
					r_cone[i].material.SetColor("_TintColor", val);
					r_cone[i].material.mainTexture = (Texture)(object)GameDatabase.Instance.GetTexture("BDArmory/Models/laser/laserTex", false);
				}
			}
			return;
		}
		if (laserRenderers == null)
		{
			laserRenderers = new LineRenderer[fireTransforms.Length];
		}
		for (int j = 0; j < fireTransforms.Length; j++)
		{
			Transform val3 = fireTransforms[j];
			laserRenderers[j] = GameObjectExtension.AddOrGetComponent<LineRenderer>(((Component)val3).gameObject);
			((Renderer)laserRenderers[j]).material = new Material(Shader.Find("KSP/Particles/Alpha Blended"));
			((Renderer)laserRenderers[j]).material.SetColor("_TintColor", val);
			((Renderer)laserRenderers[j]).material.mainTexture = (Texture)(object)GameDatabase.Instance.GetTexture(laserTexList[0], false);
			((Renderer)laserRenderers[j]).material.SetTextureScale("_MainTex", new Vector2(0.01f, 1f));
			laserRenderers[j].textureMode = (LineTextureMode)1;
			((Renderer)laserRenderers[j]).shadowCastingMode = (ShadowCastingMode)0;
			((Renderer)laserRenderers[j]).receiveShadows = false;
			laserRenderers[j].startWidth = tracerStartWidth;
			laserRenderers[j].endWidth = tracerEndWidth;
			laserRenderers[j].positionCount = 2;
			laserRenderers[j].SetPosition(0, Vector3.zero);
			laserRenderers[j].SetPosition(1, Vector3.zero);
			laserRenderers[j].useWorldSpace = false;
			((Renderer)laserRenderers[j]).enabled = false;
		}
	}

	public void UpdateLaserSpecifics(bool newColor, bool newTex, bool newWidth, bool newOffset)
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		if (conicAoE)
		{
			if (r_cone == null)
			{
				return;
			}
			for (int i = 0; i < fireTransforms.Length; i++)
			{
				if (newColor)
				{
					r_cone[i].material.SetColor("_TintColor", projectileColorC);
				}
			}
		}
		else
		{
			if (laserRenderers == null)
			{
				return;
			}
			for (int j = 0; j < fireTransforms.Length; j++)
			{
				if (newColor)
				{
					((Renderer)laserRenderers[j]).material.SetColor("_TintColor", projectileColorC);
				}
				if (newTex)
				{
					((Renderer)laserRenderers[j]).material.mainTexture = (Texture)(object)GameDatabase.Instance.GetTexture(laserTexList[Random.Range(0, laserTexList.Count - 1)], false);
					((Renderer)laserRenderers[j]).material.SetTextureScale("_MainTex", new Vector2(beamScalar, 1f));
				}
				if (newWidth)
				{
					laserRenderers[j].startWidth = tracerStartWidth;
					laserRenderers[j].endWidth = tracerEndWidth;
				}
				if (newOffset)
				{
					Offset += beamScrollRate;
					((Renderer)laserRenderers[j]).material.SetTextureOffset("_MainTex", new Vector2(Offset, 0f));
				}
			}
		}
	}

	public void FireRocket()
	{
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		//IL_052c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0547: Unknown result type (might be due to invalid IL or missing references)
		//IL_054c: Unknown result type (might be due to invalid IL or missing references)
		float timeGap = GetTimeGap();
		if (!(timeSinceFired > timeGap) || isReloading || pointingAtSelf || (!aiControlled && GUIUtils.CheckMouseIsOnGui()) || !WMgrAuthorized())
		{
			return;
		}
		bool flag = false;
		MissileFire weaponManager = WeaponManager;
		double num3 = default;
		double num4 = default;
		for (float num = Mathf.Min(timeSinceFired - timeGap, TimeWarp.fixedDeltaTime); num > 0.0001f; num -= timeGap)
		{
			int num2;
			if (BDArmorySettings.INFINITE_AMMO)
			{
				num2 = 1;
			}
			else if (!externalAmmo)
			{
				num2 = (int)GetRocketResource().amount;
			}
			else
			{
				((PartModule)this).vessel.GetConnectedResourceTotals(AmmoID, ref num3, ref num4, true);
				num2 = (rocketPod ? Mathf.Clamp(RoundsPerMag - RoundsRemaining, 0, Mathf.Clamp((int)num3, 0, RoundsPerMag)) : ((int)num3));
			}
			if (num2 >= 1)
			{
				if (rocketPod)
				{
					for (int i = 0; i < ProjectileCount; i++)
					{
						Transform val = rockets[num2 - 1];
						GameObject pooledObject = rocketPool[SelectedAmmoType].GetPooledObject();
						pooledObject.transform.position = val.position;
						pooledObject.transform.rotation = val.parent.rotation;
						pooledObject.transform.localScale = ((PartModule)this).part.rescaleFactor * Vector3.one;
						PooledRocket component = pooledObject.GetComponent<PooledRocket>();
						component.explModelPath = explModelPath;
						component.explSoundPath = explSoundPath;
						component.spawnTransform = val;
						component.caliber = rocketInfo.caliber;
						component.apMod = rocketInfo.apMod;
						component.rocketMass = rocketMass;
						component.blastRadius = blastRadius;
						component.thrust = thrust;
						component.thrustTime = thrustTime;
						component.lifeTime = rocketInfo.lifeTime;
						component.flak = proximityDetonation;
						component.detonateAtMinimumDistance = detonateAtMinimumDistance;
						component.detonationRange = detonationRange;
						component.timeToDetonation = predictedFlightTime;
						component.tntMass = rocketInfo.tntMass;
						component.shaped = rocketInfo.shaped;
						component.concussion = rocketInfo.impulse;
						component.gravitic = rocketInfo.gravitic;
						component.EMP = electroLaser;
						component.nuclear = rocketInfo.nuclear;
						component.beehive = beehive;
						if (beehive)
						{
							component.subMunitionType = rocketInfo.subMunitionType;
						}
						component.choker = choker;
						component.impulse = Impulse;
						component.massMod = massAdjustment;
						component.incendiary = incendiary;
						component.randomThrustDeviation = thrustDeviation;
						component.bulletDmgMult = bulletDmgMult;
						component.sourceVessel = ((PartModule)this).vessel;
						component.sourceWeapon = ((PartModule)this).part;
						pooledObject.transform.SetParent(val.parent);
						component.rocketName = GetShortName() + " rocket";
						component.team = weaponManager.Team.Name;
						component.parentRB = ((PartModule)this).part.rb;
						component.rocket = RocketInfo.rockets[currentType];
						component.rocketSoundPath = rocketSoundPath;
						component.thief = resourceSteal;
						component.dmgMult = strengthMutator;
						if (instagib)
						{
							component.dmgMult = -1f;
						}
						if (isAPS)
						{
							component.isAPSprojectile = true;
							component.tgtShell = tgtShell;
							component.tgtRocket = tgtRocket;
							if (delayTime > 0f)
							{
								component.lifeTime = delayTime;
							}
						}
						component.isSubProjectile = false;
						pooledObject.SetActive(true);
					}
					if (!BDArmorySettings.INFINITE_AMMO)
					{
						if (externalAmmo)
						{
							((PartModule)this).part.RequestResource(ammoName.GetHashCode(), (double)requestResourceAmount, (ResourceFlowMode)((!BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3));
						}
						else
						{
							PartResource rocketResource = GetRocketResource();
							rocketResource.amount--;
						}
					}
					if (!BeltFed)
					{
						RoundsRemaining++;
					}
					if (BurstOverride)
					{
						autofireShotCount++;
					}
					UpdateRocketScales();
				}
				else if (!isOverheated)
				{
					for (int j = 0; j < fireTransforms.Length; j++)
					{
						if (useRippleFire && fireState.Length != 1 && (!useRippleFire || j != barrelIndex))
						{
							continue;
						}
						for (int k = 0; k < ProjectileCount; k++)
						{
							Transform val2 = fireTransforms[j];
							GameObject pooledObject2 = rocketPool[SelectedAmmoType].GetPooledObject();
							pooledObject2.transform.position = val2.position;
							pooledObject2.transform.rotation = val2.parent.rotation;
							pooledObject2.transform.localScale = ((PartModule)this).part.rescaleFactor * Vector3.one;
							PooledRocket component2 = pooledObject2.GetComponent<PooledRocket>();
							component2.explModelPath = explModelPath;
							component2.explSoundPath = explSoundPath;
							component2.spawnTransform = val2;
							component2.caliber = rocketInfo.caliber;
							component2.apMod = rocketInfo.apMod;
							component2.rocketMass = rocketMass;
							component2.blastRadius = blastRadius;
							component2.thrust = thrust;
							component2.thrustTime = thrustTime;
							component2.lifeTime = rocketInfo.lifeTime;
							component2.flak = proximityDetonation;
							component2.detonateAtMinimumDistance = detonateAtMinimumDistance;
							component2.detonationRange = detonationRange;
							component2.timeToDetonation = predictedFlightTime;
							component2.tntMass = rocketInfo.tntMass;
							component2.shaped = rocketInfo.shaped;
							component2.concussion = impulseWeapon;
							component2.gravitic = graviticWeapon;
							component2.EMP = electroLaser;
							component2.nuclear = rocketInfo.nuclear;
							component2.beehive = beehive;
							if (beehive)
							{
								component2.subMunitionType = rocketInfo.subMunitionType;
							}
							component2.choker = choker;
							component2.impulse = Impulse;
							component2.massMod = massAdjustment;
							component2.incendiary = incendiary;
							component2.randomThrustDeviation = thrustDeviation;
							component2.bulletDmgMult = bulletDmgMult;
							component2.sourceVessel = ((PartModule)this).vessel;
							component2.sourceWeapon = ((PartModule)this).part;
							pooledObject2.transform.SetParent(val2);
							component2.parentRB = ((PartModule)this).part.rb;
							component2.rocket = RocketInfo.rockets[currentType];
							component2.rocketName = GetShortName() + " rocket";
							component2.team = weaponManager.Team.Name;
							component2.rocketSoundPath = rocketSoundPath;
							component2.thief = resourceSteal;
							component2.dmgMult = strengthMutator;
							if (instagib)
							{
								component2.dmgMult = -1f;
							}
							if (isAPS)
							{
								component2.isAPSprojectile = true;
								component2.tgtShell = tgtShell;
								component2.tgtRocket = tgtRocket;
								if (delayTime > 0f)
								{
									component2.lifeTime = delayTime;
								}
							}
							component2.isSubProjectile = false;
							pooledObject2.SetActive(true);
						}
						if (!BDArmorySettings.INFINITE_AMMO)
						{
							((PartModule)this).part.RequestResource(ammoName.GetHashCode(), (double)requestResourceAmount, (ResourceFlowMode)((!BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3));
						}
						heat += heatPerShot;
						if (!BeltFed)
						{
							RoundsRemaining++;
						}
						if (BurstOverride)
						{
							autofireShotCount++;
						}
					}
				}
				if (!flag)
				{
					WeaponFX();
					flag = true;
				}
				timeFired = Time.time - num;
			}
		}
		if (fireState.Length > 1)
		{
			barrelIndex++;
			animIndex++;
			if ((!BurstFire || (BurstFire && RoundsRemaining >= RoundsPerMag)) && barrelIndex + 1 > fireTransforms.Length)
			{
				((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
				isRippleFiring = true;
				if (barrelIndex >= fireTransforms.Length)
				{
					barrelIndex = 0;
				}
			}
			if (animIndex >= fireState.Length)
			{
				animIndex = 0;
			}
		}
		else if (!BurstFire || (BurstFire && RoundsRemaining >= RoundsPerMag))
		{
			((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
			isRippleFiring = true;
		}
		if (isAPS && ((Object)(object)tgtShell != (Object)null || (Object)(object)tgtRocket != (Object)null))
		{
			((MonoBehaviour)this).StartCoroutine(KillIncomingProjectile(tgtShell, tgtRocket));
		}
	}

	private void MakeRocketArray()
	{
		Transform val = ((PartModule)this).part.FindModelTransform("rockets");
		int childCount = val.childCount;
		rockets = new Transform[childCount];
		if (rocketPod)
		{
			RoundsPerMag = childCount;
		}
		for (int i = 0; i < childCount; i++)
		{
			int num = int.Parse(((Object)val.GetChild(i)).name.Substring(7)) - 1;
			rockets[num] = val.GetChild(i);
		}
		if (!descendingOrder)
		{
			Array.Reverse(rockets);
		}
	}

	private void UpdateRocketScales()
	{
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		double num = 0.0;
		if (!externalAmmo)
		{
			PartResource rocketResource = GetRocketResource();
			if (rocketResource != null)
			{
				num = rocketResource.amount;
				rocketsMax = rocketResource.maxAmount;
			}
			else
			{
				num = 0.0;
				rocketsMax = 0.0;
			}
		}
		else
		{
			num = RoundsPerMag - RoundsRemaining;
			rocketsMax = Mathf.Min((float)RoundsPerMag, (float)ammoCount);
		}
		double num2 = Math.Floor(num);
		for (int i = 0; (double)i < rocketsMax; i++)
		{
			if ((double)i < num2)
			{
				rockets[i].localScale = Vector3.one;
			}
			else
			{
				rockets[i].localScale = Vector3.zero;
			}
		}
	}

	public PartResource GetRocketResource()
	{
		using (IEnumerator<PartResource> enumerator = ((PartModule)this).part.Resources.GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current != null && enumerator.Current.resourceName == ammoName)
				{
					return enumerator.Current;
				}
			}
		}
		return null;
	}

	private float GetTimeGap()
	{
		if (eWeaponType == WeaponTypes.Laser && !pulseLaser)
		{
			return 0f;
		}
		float num = 60f / roundsPerMinute * TimeWarp.CurrentRate;
		if (BDArmorySettings.RUNWAY_PROJECT && BDArmorySettings.RUNWAY_PROJECT_ROUND == 41)
		{
			num = 60f / BDArmorySettings.FIRE_RATE_OVERRIDE * TimeWarp.CurrentRate;
		}
		switch (eWeaponType)
		{
		case WeaponTypes.Ballistic:
			if (!useRippleFire || fireState.Length <= 1)
			{
				num *= (float)fireTransforms.Length;
			}
			break;
		case WeaponTypes.Rocket:
			if (!rocketPod)
			{
				num *= (float)fireTransforms.Length;
			}
			if (useRippleFire && fireState.Length > 1)
			{
				num /= (float)fireTransforms.Length;
			}
			break;
		case WeaponTypes.Laser:
			if (!useRippleFire || fireState.Length <= 1)
			{
				num *= (float)fireTransforms.Length;
			}
			break;
		}
		return num;
	}

	private void GetAmmoCount(int resourceID, out double ammoC, out double ammoM)
	{
		if (externalAmmo)
		{
			((PartModule)this).part.GetConnectedResourceTotals(resourceID, (ResourceFlowMode)((!BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3), ref ammoC, ref ammoM, true);
		}
		else
		{
			((PartModule)this).part.GetConnectedResourceTotals(resourceID, (ResourceFlowMode)0, ref ammoC, ref ammoM, true);
		}
	}

	private bool CanFire(float AmmoPerShot)
	{
		if (!hasGunner)
		{
			ScreenMessages.PostScreenMessage(StringUtils.Localize("#autoLOC_211097"), 5f, (ScreenMessageStyle)0);
			return false;
		}
		if (BDArmorySettings.INFINITE_AMMO)
		{
			return true;
		}
		bool flag = false;
		if (secondaryAmmoPerShot != 0f && (!secECResource || !CheatOptions.InfiniteElectricity))
		{
			double num = default;
			double num2 = default;
			((PartModule)this).vessel.GetConnectedResourceTotals(ECID, ref num, ref num2, true);
			if (!(num > (double)(secondaryAmmoPerShot * (secECResource ? 0.95f : 1f))))
			{
				if (((PartModule)this).part.vessel.isActiveVessel)
				{
					ScreenMessages.PostScreenMessage(((PartModule)this).part.partInfo.title + " " + StringUtils.Localize("#autoLOC_244332") + " " + PartResourceLibrary.Instance.GetDefinition(secondaryAmmoName).displayName, 5f, (ScreenMessageStyle)0);
				}
				return false;
			}
			flag = true;
			if (requestResourceAmount == 0f)
			{
				((PartModule)this).part.RequestResource(ECID, (double)secondaryAmmoPerShot, (ResourceFlowMode)((secECResource || !BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3));
				return true;
			}
		}
		if (electricResource && CheatOptions.InfiniteElectricity)
		{
			if (flag)
			{
				((PartModule)this).part.RequestResource(ECID, (double)secondaryAmmoPerShot, (ResourceFlowMode)((secECResource || !BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3));
			}
			return true;
		}
		GetAmmoCount(AmmoID, out var ammoC, out var _);
		ammoCount = ammoC;
		if (ammoCount >= (double)(AmmoPerShot * 0.995f))
		{
			if (flag)
			{
				((PartModule)this).part.RequestResource(ECID, (double)secondaryAmmoPerShot, (ResourceFlowMode)((secECResource || !BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3));
			}
			if (((PartModule)this).part.RequestResource(ammoName.GetHashCode(), (double)AmmoPerShot, (ResourceFlowMode)((electricResource || !BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : (externalAmmo ? ((!BDArmorySettings.WEAPONS_RESPECT_CROSSFEED) ? 1 : 3) : 0))) > 0.0)
			{
				return true;
			}
		}
		((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(useRippleFire ? (InitialFireDelay * TimeWarp.CurrentRate) : 0f));
		isRippleFiring = true;
		return false;
	}

	private void PlayFireAnim()
	{
		if (hasCharged)
		{
			if (hasChargeHoldAnimation)
			{
				chargeHoldState.enabled = false;
			}
			else if (hasChargeAnimation)
			{
				chargeState.enabled = false;
			}
		}
		for (int i = 0; i < fireState.Length; i++)
		{
			if ((!useRippleFire && fireTransforms.Length > 1) || i == animIndex)
			{
				float num = roundsPerMinute * fireState[i].length / 60f;
				if (BDArmorySettings.RUNWAY_PROJECT && BDArmorySettings.RUNWAY_PROJECT_ROUND == 41)
				{
					num = BDArmorySettings.FIRE_RATE_OVERRIDE * fireState[i].length / 60f;
				}
				float num2 = 1f;
				if (roundsPerMinute > 500f)
				{
					num2 = 0.02f / Time.deltaTime;
				}
				fireAnimSpeed = ((fireAnimOverrideSpeed > 0f) ? fireAnimOverrideSpeed : Mathf.Clamp(num, 1f * num2, 20f * num2));
				fireState[i].enabled = true;
				if (num == fireAnimSpeed || fireState[i].normalizedTime > 1f)
				{
					fireState[i].normalizedTime = 0f;
				}
				fireState[i].speed = fireAnimSpeed;
				fireState[i].normalizedTime = Mathf.Repeat(fireState[i].normalizedTime, 1f);
			}
		}
	}

	private void WeaponFX()
	{
		if (ChargeTime > 0f && !hasCharged)
		{
			audioSource.Stop();
		}
		if (oneShotSound)
		{
			audioSource.Stop();
			audioSource.PlayOneShot(fireSound);
		}
		else
		{
			wasFiring = true;
			if (!audioSource.isPlaying)
			{
				if (audioSource2.isPlaying)
				{
					audioSource2.Stop();
				}
				audioSource.clip = fireSound;
				audioSource.loop = soundRepeatTime == 0f;
				audioSource.time = 0f;
				audioSource.Play();
			}
			else if (audioSource.time >= fireSound.length)
			{
				audioSource.time = soundRepeatTime;
			}
		}
		if (hasFireAnimation)
		{
			PlayFireAnim();
		}
		for (int i = 0; i < muzzleFlashList.Count; i++)
		{
			if (!useRippleFire || fireState.Length == 1 || (useRippleFire && i == barrelIndex))
			{
				using List<KSPParticleEmitter>.Enumerator enumerator = muzzleFlashList[i].GetEnumerator();
				while (enumerator.MoveNext())
				{
					if (!((Object)(object)enumerator.Current == (Object)null) && (!enumerator.Current.useWorldSpace || oneShotWorldParticles))
					{
						if (enumerator.Current.maxEnergy < 0.5f)
						{
							float num = Mathf.Clamp(Time.deltaTime * 2f, 0.02f, 0.499f);
							enumerator.Current.maxEnergy = num;
							enumerator.Current.minEnergy = num / 3f;
						}
						enumerator.Current.Emit();
					}
				}
			}
			using List<BDAGaplessParticleEmitter>.Enumerator enumerator2 = gaplessEmitters.GetEnumerator();
			while (enumerator2.MoveNext())
			{
				if (!((Object)(object)enumerator2.Current == (Object)null))
				{
					enumerator2.Current.EmitParticles();
				}
			}
		}
		if (!BDArmorySettings.EJECT_SHELLS)
		{
			return;
		}
		for (int j = 0; j < shellEjectTransforms.Length; j++)
		{
			if (!useRippleFire || fireState.Length == 1 || (useRippleFire && j == barrelIndex))
			{
				((MonoBehaviour)this).StartCoroutine(EjectShell(shellEjectDelay, j));
			}
		}
	}

	private IEnumerator EjectShell(float delay, int ejectTransformIndex)
	{
		if (delay > 0f)
		{
			yield return new WaitForSecondsFixed(delay);
		}
		if (!((Object)(object)((PartModule)this).part == (Object)null) && !((Object)(object)((PartModule)this).part.rb == (Object)null))
		{
			GameObject pooledObject = shellPool.GetPooledObject();
			pooledObject.transform.position = shellEjectTransforms[ejectTransformIndex].position;
			pooledObject.transform.rotation = shellEjectTransforms[ejectTransformIndex].rotation;
			pooledObject.transform.localScale = Vector3.one * shellScale;
			ShellCasing component = pooledObject.GetComponent<ShellCasing>();
			component.initialV = ((PartModule)this).part.rb.velocity;
			component.configV = shellEjectVelocity;
			component.configD = shellEjectDeviation;
			component.lifeTime = shellEjectLifeTime;
			pooledObject.SetActive(true);
		}
	}

	private void CheckLoadedAmmo()
	{
		if (useCustomBelt && customAmmoBelt.Count >= 1)
		{
			if (AmmoIntervalCounter == 0 || (AmmoIntervalCounter > 0 && customAmmoBeltIndexes[AmmoIntervalCounter] != customAmmoBeltIndexes[AmmoIntervalCounter - 1]))
			{
				SetupAmmo(null, null, updateSymmetric: false);
			}
			AmmoIntervalCounter++;
			if (AmmoIntervalCounter == customAmmoBelt.Count)
			{
				AmmoIntervalCounter = 0;
			}
		}
	}

	private bool WMgrAuthorized()
	{
		if (((PartModule)this).vessel.isActiveVessel)
		{
			MissileFire weaponManager = WeaponManager;
			if ((Object)(object)weaponManager != (Object)null && weaponManager.hasSingleFired)
			{
				return false;
			}
			return true;
		}
		return true;
	}

	private void CheckWeaponSafety()
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		pointingAtSelf = false;
		pointingDistance = Mathf.Min(targetAcquired ? targetDistance : maxTargetingRange, 500f);
		RaycastHit val2 = default;
		for (int i = 0; i < fireTransforms.Length; i++)
		{
			Ray val = new Ray(fireTransforms[i].position, fireTransforms[i].forward);
			if (Physics.Raycast(val, ref val2, pointingDistance, 76185601))
			{
				KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val2.collider).gameObject);
				Part val3 = (Object.op_Implicit((Object)(object)componentUpwards) ? ((PartModule)componentUpwards).part : ((Component)val2.collider).gameObject.GetComponentInParent<Part>());
				if (Object.op_Implicit((Object)(object)val3) && Object.op_Implicit((Object)(object)val3.vessel) && (Object)(object)val3.vessel == (Object)(object)((PartModule)this).vessel)
				{
					pointingAtSelf = true;
					break;
				}
			}
			pointingAtPosition = fireTransforms[i].position + val.direction * pointingDistance;
		}
	}

	public void EnableWeapon(bool secondaryFiring = false)
	{
		if (!enabledStates.Contains(weaponState) && (!secondaryFiring || weaponState != WeaponStates.EnabledForSecondaryFiring))
		{
			StopShutdownStartupRoutines();
			startupRoutine = ((MonoBehaviour)this).StartCoroutine(StartupRoutine(calledByReload: false, secondaryFiring));
		}
	}

	public void DisableWeapon()
	{
		if (dualModeAPS)
		{
			isAPS = true;
		}
		if (isAPS && (Object)(object)WeaponManager != (Object)null && (ammoCount > 0.0 || BDArmorySettings.INFINITE_AMMO))
		{
			aiControlled = true;
		}
		else if (shutdownRoutine == null && !disabledStates.Contains(weaponState))
		{
			StopShutdownStartupRoutines();
			if (((Behaviour)((PartModule)this).part).isActiveAndEnabled)
			{
				shutdownRoutine = ((MonoBehaviour)this).StartCoroutine(ShutdownRoutine());
			}
		}
	}

	public void ReturnWeapon()
	{
		if (disabledStates.Contains(weaponState))
		{
			StopShutdownStartupRoutines();
			if (((Behaviour)((PartModule)this).part).isActiveAndEnabled)
			{
				shutdownRoutine = ((MonoBehaviour)this).StartCoroutine(ShutdownRoutine());
			}
		}
	}

	public void StandbyWeapon()
	{
		if (dualModeAPS)
		{
			isAPS = true;
		}
		if (isAPS && (ammoCount > 0.0 || BDArmorySettings.INFINITE_AMMO))
		{
			EnableWeapon();
			aiControlled = true;
		}
		else if (!standbyStates.Contains(weaponState))
		{
			if (disabledStates.Contains(weaponState))
			{
				StopShutdownStartupRoutines();
				standbyRoutine = ((MonoBehaviour)this).StartCoroutine(StandbyRoutine());
			}
			else
			{
				weaponState = WeaponStates.Standby;
				UpdateGUIWeaponState();
				BDArmorySetup.Instance.UpdateCursorState();
			}
		}
	}

	public void ParseWeaponType(string type)
	{
		type = type.ToLower();
		switch (type)
		{
		case "ballistic":
			eWeaponType = WeaponTypes.Ballistic;
			break;
		case "rocket":
			eWeaponType = WeaponTypes.Rocket;
			break;
		case "laser":
			eWeaponType = WeaponTypes.Laser;
			break;
		case "cannon":
			eWeaponType = WeaponTypes.Ballistic;
			break;
		}
	}

	private void UpdateVolume()
	{
		if (Object.op_Implicit((Object)(object)audioSource))
		{
			audioSource.volume = BDArmorySettings.BDARMORY_WEAPONS_VOLUME;
		}
		if (Object.op_Implicit((Object)(object)audioSource2))
		{
			audioSource2.volume = BDArmorySettings.BDARMORY_WEAPONS_VOLUME;
		}
		if (Object.op_Implicit((Object)(object)lowpassFilter))
		{
			lowpassFilter.cutoffFrequency = BDArmorySettings.IVA_LOWPASS_FREQ;
		}
	}

	private void SetupAudio()
	{
		fireSound = SoundUtils.GetAudioClip(fireSoundPath);
		overheatSound = SoundUtils.GetAudioClip(overheatSoundPath);
		if (!Object.op_Implicit((Object)(object)audioSource))
		{
			audioSource = ((Component)this).gameObject.AddComponent<AudioSource>();
			audioSource.bypassListenerEffects = true;
			audioSource.minDistance = 0.3f;
			audioSource.maxDistance = Mathf.Clamp(100f * caliber / 2f, 1000f, 10000f);
			audioSource.priority = 10;
			audioSource.dopplerLevel = 0f;
			audioSource.spatialBlend = 1f;
		}
		if (!Object.op_Implicit((Object)(object)audioSource2))
		{
			audioSource2 = ((Component)this).gameObject.AddComponent<AudioSource>();
			audioSource2.bypassListenerEffects = true;
			audioSource2.minDistance = 0.3f;
			audioSource2.maxDistance = 1000f;
			audioSource2.dopplerLevel = 0f;
			audioSource2.priority = 10;
			audioSource2.spatialBlend = 1f;
		}
		if (reloadAudioPath != string.Empty)
		{
			reloadAudioClip = SoundUtils.GetAudioClip(reloadAudioPath);
		}
		if (reloadCompletePath != string.Empty)
		{
			reloadCompleteAudioClip = SoundUtils.GetAudioClip(reloadCompletePath);
		}
		if (!Object.op_Implicit((Object)(object)lowpassFilter) && ((Component)this).gameObject.GetComponents<AudioLowPassFilter>().Length == 0)
		{
			lowpassFilter = ((Component)this).gameObject.AddComponent<AudioLowPassFilter>();
			lowpassFilter.cutoffFrequency = BDArmorySettings.IVA_LOWPASS_FREQ;
			lowpassFilter.lowpassResonanceQ = 1f;
		}
		UpdateVolume();
	}

	private void Aim()
	{
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0851: Unknown result type (might be due to invalid IL or missing references)
		//IL_0856: Unknown result type (might be due to invalid IL or missing references)
		//IL_07df: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_090f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0914: Unknown result type (might be due to invalid IL or missing references)
		//IL_0918: Unknown result type (might be due to invalid IL or missing references)
		//IL_091d: Unknown result type (might be due to invalid IL or missing references)
		//IL_087f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0885: Unknown result type (might be due to invalid IL or missing references)
		//IL_088b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0895: Unknown result type (might be due to invalid IL or missing references)
		//IL_089a: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_08bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_08c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0821: Unknown result type (might be due to invalid IL or missing references)
		//IL_0827: Unknown result type (might be due to invalid IL or missing references)
		//IL_082c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0832: Unknown result type (might be due to invalid IL or missing references)
		//IL_0841: Unknown result type (might be due to invalid IL or missing references)
		//IL_0846: Unknown result type (might be due to invalid IL or missing references)
		//IL_084b: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_08dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0405: Unknown result type (might be due to invalid IL or missing references)
		//IL_040a: Unknown result type (might be due to invalid IL or missing references)
		//IL_040f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0903: Unknown result type (might be due to invalid IL or missing references)
		//IL_0908: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0275: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e2d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e33: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e39: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e4a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e4f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e54: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e57: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e5c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fda: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fdc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fdd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fe2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fe8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fe9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0480: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_0490: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Unknown result type (might be due to invalid IL or missing references)
		//IL_0497: Unknown result type (might be due to invalid IL or missing references)
		//IL_0442: Unknown result type (might be due to invalid IL or missing references)
		//IL_0453: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_0475: Unknown result type (might be due to invalid IL or missing references)
		//IL_0477: Unknown result type (might be due to invalid IL or missing references)
		//IL_047c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ff0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ff5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ffc: Unknown result type (might be due to invalid IL or missing references)
		//IL_1001: Unknown result type (might be due to invalid IL or missing references)
		//IL_1006: Unknown result type (might be due to invalid IL or missing references)
		//IL_100b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1012: Unknown result type (might be due to invalid IL or missing references)
		//IL_1017: Unknown result type (might be due to invalid IL or missing references)
		//IL_101e: Unknown result type (might be due to invalid IL or missing references)
		//IL_1023: Unknown result type (might be due to invalid IL or missing references)
		//IL_1028: Unknown result type (might be due to invalid IL or missing references)
		//IL_102d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ee1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ee7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f05: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f0b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f24: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f29: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f36: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f40: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f45: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f51: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f56: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f68: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f6d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f72: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f77: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f7c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f83: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f88: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f92: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f94: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f96: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f97: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fa2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fa5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0faa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0faf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fb6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fbb: Unknown result type (might be due to invalid IL or missing references)
		//IL_10f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_09eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04be: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_07af: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a01: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a03: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a08: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a0d: Unknown result type (might be due to invalid IL or missing references)
		//IL_09fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_076e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0775: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Unknown result type (might be due to invalid IL or missing references)
		//IL_077f: Unknown result type (might be due to invalid IL or missing references)
		//IL_1170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a12: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a14: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a1c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a1e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a27: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a30: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a32: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a37: Unknown result type (might be due to invalid IL or missing references)
		//IL_078d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0794: Unknown result type (might be due to invalid IL or missing references)
		//IL_079b: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a58: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a64: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a67: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a78: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a7a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a7f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a84: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a89: Unknown result type (might be due to invalid IL or missing references)
		//IL_072a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0731: Unknown result type (might be due to invalid IL or missing references)
		//IL_0738: Unknown result type (might be due to invalid IL or missing references)
		//IL_073d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0742: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ab5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0acb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0acd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0acf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ade: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ac4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06db: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0702: Unknown result type (might be due to invalid IL or missing references)
		//IL_0707: Unknown result type (might be due to invalid IL or missing references)
		//IL_070c: Unknown result type (might be due to invalid IL or missing references)
		//IL_056c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0571: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0af9: Unknown result type (might be due to invalid IL or missing references)
		//IL_062d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0634: Unknown result type (might be due to invalid IL or missing references)
		//IL_0644: Unknown result type (might be due to invalid IL or missing references)
		//IL_064b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0655: Unknown result type (might be due to invalid IL or missing references)
		//IL_065a: Unknown result type (might be due to invalid IL or missing references)
		//IL_065f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0670: Unknown result type (might be due to invalid IL or missing references)
		//IL_0675: Unknown result type (might be due to invalid IL or missing references)
		//IL_0686: Unknown result type (might be due to invalid IL or missing references)
		//IL_068b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0690: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c7e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c89: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c8b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c90: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c95: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c98: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c9a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c9e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0caa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cb0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cb6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ce3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ce8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ceb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cf0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cf9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cfb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cfd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d04: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d09: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d0b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d12: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d14: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d16: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d24: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d29: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d2e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d33: Unknown result type (might be due to invalid IL or missing references)
		//IL_054a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0551: Unknown result type (might be due to invalid IL or missing references)
		//IL_0558: Unknown result type (might be due to invalid IL or missing references)
		//IL_055d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0562: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b28: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b2d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b38: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b3a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b3f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b46: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b4b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b4d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b58: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b5a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b64: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d86: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d8f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d94: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d56: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d64: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b75: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b77: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b79: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b83: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b88: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b92: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b6e: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0daf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0db0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b97: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b9a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b9f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ba1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ba6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ba9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bb0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bb5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bb8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bbd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bbf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bc4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bc6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bc8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bca: Unknown result type (might be due to invalid IL or missing references)
		//IL_0be3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0be9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bf6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bfb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c0e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c15: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c17: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c19: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c1b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c29: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c2e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c33: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c38: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c39: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c42: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c47: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c4c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c50: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c65: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c67: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dd2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dd7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dde: Unknown result type (might be due to invalid IL or missing references)
		//IL_0de3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0df2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0df7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dfc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e01: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e13: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e18: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e1d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e25: Unknown result type (might be due to invalid IL or missing references)
		MissileFire weaponManager = WeaponManager;
		if (aiControlled && !slaved && !GPSTarget)
		{
			if (BDArmorySettings.RUNWAY_PROJECT && BDArmorySettings.RUNWAY_PROJECT_ROUND == 41)
			{
				if (!targetAcquired && (!Object.op_Implicit((Object)(object)weaponManager) || Time.time - staleGoodTargetTime > Mathf.Max(60f / BDArmorySettings.FIRE_RATE_OVERRIDE, weaponManager.targetScanInterval)))
				{
					autoFire = false;
					return;
				}
			}
			else if (!targetAcquired && (!Object.op_Implicit((Object)(object)weaponManager) || Time.time - staleGoodTargetTime > Mathf.Max(60f / roundsPerMinute, weaponManager.targetScanInterval)))
			{
				autoFire = false;
				autoFireFailReason = "Stale target expired";
				return;
			}
		}
		Vector3 val = targetPosition;
		bool flag = false;
		bool flag2 = false;
		float num = 0f;
		if (Object.op_Implicit((Object)(object)weaponManager) && weaponManager.guardMode && (Object)(object)lastVisualTargetVessel != (Object)null)
		{
			if (weaponManager.staleTarget.ContainsKey(lastVisualTargetVessel))
			{
				flag2 = weaponManager.staleTarget[lastVisualTargetVessel];
			}
			if (weaponManager.detectedTargetTimeout.ContainsKey(lastVisualTargetVessel))
			{
				num = weaponManager.detectedTargetTimeout[lastVisualTargetVessel];
			}
		}
		if (aiControlled && !slaved && (Object)(object)weaponManager != (Object)null && (!targetAcquired || (flag2 && num > 0f)))
		{
			if (flag2 && staleGoodTargetTime > 0f && staleGoodTargetTime <= weaponManager.detectedTargetTimeout[lastVisualTargetVessel])
			{
				if (BDKrakensbane.IsActive)
				{
					staleFinalAimTarget = Vector3d.op_Implicit(staleFinalAimTarget - BDKrakensbane.FloatingOriginOffsetNonKrakensbane);
					if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DEBUG_WEAPONS)
					{
						debugLastTargetPosition = Vector3d.op_Implicit(debugLastTargetPosition - BDKrakensbane.FloatingOriginOffsetNonKrakensbane);
					}
				}
				float num2 = Time.time - staleGoodTargetTime;
				finalAimTarget = AIUtils.PredictPosition(staleFinalAimTarget, staleTargetVelocity - BDKrakensbane.FrameVelocityV3f, staleTargetAcceleration, num2 / (1f + num2 / 30f));
				WeaponTypes weaponTypes = eWeaponType;
				if ((uint)weaponTypes <= 1u)
				{
					finalAimTarget += lastTimeToCPA * (stalePartVelocity - BDKrakensbane.FrameVelocityV3f - smoothedPartVelocity);
				}
				fixedLeadOffset = targetPosition - finalAimTarget;
				if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DEBUG_WEAPONS)
				{
					debugTargetPosition = AIUtils.PredictPosition(debugLastTargetPosition, targetVelocity, targetAcceleration, Time.time - staleGoodTargetTime);
				}
			}
			if (!targetAcquired)
			{
				if (Object.op_Implicit((Object)(object)turret))
				{
					turret.ReturnTurret();
				}
				for (int i = 0; i < customTurret.Count; i++)
				{
					if (!((Object)(object)customTurret[i] == (Object)null) && !((Object)(object)((PartModule)customTurret[i]).vessel != (Object)(object)((PartModule)this).vessel) && !customTurret[i].isLocked)
					{
						customTurret[i].ReturnTurret();
					}
				}
			}
		}
		else
		{
			Transform val2 = fireTransforms[0];
			if (eWeaponType == WeaponTypes.Rocket && rocketPod)
			{
				val2 = rockets[0].parent;
			}
			Vector3 val5;
			if (!slaved && !GPSTarget && !aiControlled && !isAPS && (((PartModule)this).vessel.isActiveVessel || BDArmorySettings.REMOTE_SHOOTING))
			{
				flag = true;
				bool flag3 = targetAcquired;
				if (!targetAcquired)
				{
					smoothedPartVelocity = ((PartModule)this).part.rb.velocity;
					smoothedPartAcceleration = Vector3d.op_Implicit(((PartModule)this).vessel.acceleration_immediate);
				}
				if (yawRange > 0f || maxPitch > minPitch)
				{
					FlightCamera fetch = FlightCamera.fetch;
					Ray val4;
					if (!MouseAimFlight.IsMouseAimActive)
					{
						Vector3 val3 = new Vector3(Input.mousePosition.x / (float)Screen.width, Input.mousePosition.y / (float)Screen.height, 0f);
						val4 = fetch.mainCamera.ViewportPointToRay(val3);
					}
					else
					{
						Vector3 getMouseAimTarget = MouseAimFlight.GetMouseAimTarget;
						val4 = new Ray(((Component)fetch).transform.position, getMouseAimTarget);
					}
					float magnitude;
					if (!targetAcquired)
					{
						magnitude = maxTargetingRange;
					}
					else
					{
						val5 = targetPosition - val4.origin;
						magnitude = val5.magnitude;
					}
					float num3 = magnitude;
					RaycastHit val6 = default;
					if (Physics.Raycast(val4, ref val6, maxTargetingRange, 76185601))
					{
						KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val6.collider).gameObject);
						Part val7 = (Object.op_Implicit((Object)(object)componentUpwards) ? ((PartModule)componentUpwards).part : ((Component)val6.collider).gameObject.GetComponentInParent<Part>());
						if ((Object)(object)val7 != (Object)null && (Object)(object)val7.vessel != (Object)null && (Object)(object)val7.vessel == (Object)(object)((PartModule)this).vessel)
						{
							targetPosition = val4.origin + val4.direction * num3;
						}
						else
						{
							targetPosition = val6.point;
						}
						if ((Object)(object)val7 != (Object)null && (Object)(object)val7.rb != (Object)null && (Object)(object)val7.vessel != (Object)null)
						{
							flag3 = true;
							targetVelocity = val7.rb.velocity;
							targetAcceleration = Vector3d.op_Implicit(val7.vessel.acceleration_immediate);
							targetIsLandedOrSplashed = val7.vessel.LandedOrSplashed;
						}
					}
					else if ((Object)(object)visualTargetVessel != (Object)null && visualTargetVessel.loaded)
					{
						flag3 = true;
						if (!targetCOM && (Object)(object)visualTargetPart != (Object)null)
						{
							targetPosition = val4.origin + val4.direction * Vector3.Distance(((Component)visualTargetPart).transform.position, val4.origin);
							targetVelocity = visualTargetPart.rb.velocity;
							targetAcceleration = Vector3d.op_Implicit(visualTargetPart.vessel.acceleration);
							targetIsLandedOrSplashed = visualTargetPart.vessel.LandedOrSplashed;
						}
						else
						{
							targetPosition = val4.origin + val4.direction * Vector3.Distance(((Component)visualTargetVessel).transform.position, val4.origin);
							targetVelocity = visualTargetVessel.rb_velocity;
							targetAcceleration = Vector3d.op_Implicit(visualTargetVessel.acceleration);
							targetIsLandedOrSplashed = visualTargetVessel.LandedOrSplashed;
						}
					}
					else
					{
						targetPosition = val4.origin + val4.direction * num3;
					}
				}
				else if (!targetAcquired && ((Object)(object)weaponManager == (Object)null || !flag2))
				{
					float magnitude2;
					if (!targetAcquired)
					{
						magnitude2 = maxTargetingRange;
					}
					else
					{
						val5 = targetPosition - val2.position;
						magnitude2 = val5.magnitude;
					}
					float num4 = magnitude2;
					targetPosition = val2.position + val2.forward * num4;
				}
				if (!flag3)
				{
					targetVelocity = -BDKrakensbane.FrameVelocityV3f;
					targetAcceleration = Vector3.zero;
					targetIsLandedOrSplashed = true;
				}
				val = targetPosition;
			}
			if (BDArmorySettings.BULLET_WATER_DRAG && FlightGlobals.getAltitudeAtPos(targetPosition) < 0f && FlightGlobals.getAltitudeAtPos(targetPosition) + targetRadius > 0f && (caliber < 75f || eWeaponType == WeaponTypes.Laser))
			{
				targetPosition += VectorUtils.GetUpDirection(targetPosition) * Mathf.Abs(FlightGlobals.getAltitudeAtPos(targetPosition));
			}
			Vector3 val8 = targetPosition;
			bool flag4 = targetIsLandedOrSplashed || targetAcceleration.sqrMagnitude == 0f;
			if (!flag)
			{
				targetPosition = AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, Time.fixedDeltaTime);
				targetVelocity += Time.fixedDeltaTime * targetAcceleration;
				targetVelocity += 0.5f * Time.fixedDeltaTime * (flag4 ? targetAcceleration : (targetAcceleration - Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(targetPosition)))));
			}
			Vector3 val9 = val2.position;
			targetDistance = Vector3.Distance(targetPosition, val9);
			origTargetDistance = targetDistance;
			RunTrajectorySimulation();
			if (BDArmorySettings.AIM_ASSIST || aiControlled)
			{
				switch (eWeaponType)
				{
				case WeaponTypes.Ballistic:
				{
					float timeGap = GetTimeGap();
					float num5 = ((timeSinceFired - timeGap >= TimeWarp.fixedDeltaTime) ? TimeWarp.fixedDeltaTime : (TimeWarp.fixedDeltaTime - (TimeWarp.fixedDeltaTime + timeGap - timeSinceFired) % TimeWarp.fixedDeltaTime));
					if (num5 < 0.0001f)
					{
						num5 = TimeWarp.fixedDeltaTime;
					}
					val9 = AIUtils.PredictPosition(fireTransforms[0].position, smoothedPartVelocity, smoothedPartAcceleration, Time.fixedDeltaTime);
					val5 = smoothedRelativeFinalTarget.At(Time.fixedDeltaTime);
					Vector3 normalized = val5.normalized;
					Vector3 val10 = (bulletDrop ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(val9))) : Vector3.zero);
					Vector3 val11 = AIUtils.PredictPosition(val9, baseBulletVelocity * normalized, val10, num5);
					Vector3 val12 = num5 * val10;
					Vector3 relPosition;
					Vector3 relVelocity;
					float num6;
					if (lastTimeToCPA >= 0f)
					{
						num6 = lastTimeToCPA + deltaTimeToCPA;
					}
					else
					{
						relPosition = targetPosition - val11;
						relVelocity = targetVelocity - (smoothedPartVelocity + baseBulletVelocity * normalized);
						num6 = BDAMath.Sqrt(relPosition.sqrMagnitude / relVelocity.sqrMagnitude);
					}
					Vector3 val13 = AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, num6);
					val10 = (bulletDrop ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit((val11 + val13) / 2f))) : Vector3.zero);
					bool flag5 = Vector3.Dot(normalized, fireTransforms[0].forward) < 0.985f;
					bool flag6 = num6 * val10.magnitude < 100f;
					Vector3 val15;
					Vector3 val16;
					if (flag5 | flag6)
					{
						int num7 = 0;
						Vector3 val14;
						do
						{
							val14 = normalized;
							val15 = smoothedPartVelocity + baseBulletVelocity * normalized + val12;
							val11 = val9 + num5 * baseBulletVelocity * normalized;
							val10 = (bulletDrop ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit((val11 + val13) / 2f))) : Vector3.zero);
							relPosition = targetPosition - val11;
							relVelocity = targetVelocity - val15;
							Vector3 relAcceleration = targetAcceleration - val10;
							num6 = AIUtils.TimeToCPA(relPosition, relVelocity, relAcceleration, maxTargetingRange / val15.magnitude);
							val13 = AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, num6);
							val16 = -0.5f * (num6 + num5) * (num6 + num5) * val10;
							val = val13 + val16 - (num6 + Time.fixedDeltaTime) * smoothedPartVelocity;
							val5 = val - fireTransforms[0].position;
							normalized = val5.normalized;
						}
						while (++num7 < 10 && Vector3.Dot(val14, normalized) < 0.9998f);
					}
					else
					{
						val15 = smoothedPartVelocity + baseBulletVelocity * normalized;
						(Vector3, Vector3, float) tuple = BallisticTrajectoryClosestApproachSimulation(val11, val15 + val12, bulletDrop, targetPosition, targetVelocity, targetAcceleration, flag4, BDArmorySettings.BALLISTIC_TRAJECTORY_SIMULATION_MULTIPLIER * Time.fixedDeltaTime, maxTargetingRange / val15.magnitude);
						Vector3 item = tuple.Item1;
						Vector3 item2 = tuple.Item2;
						num6 = tuple.Item3;
						val16 = AIUtils.PredictPosition(val11, val15, Vector3.zero, num6) - item;
						val = item2 + val16 - (num6 + Time.fixedDeltaTime) * smoothedPartVelocity;
					}
					if (lastTimeToCPA >= 0f)
					{
						deltaTimeToCPA = num6 - lastTimeToCPA;
						smoothedRelativeFinalTarget.Update(val - fireTransforms[0].position);
					}
					else
					{
						deltaTimeToCPA = 0f;
						smoothedRelativeFinalTarget.Reset(val - fireTransforms[0].position);
					}
					lastTimeToCPA = num6;
					bulletTimeToCPA = num6;
					targetDistance = Vector3.Distance(val, val9);
					if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DEBUG_WEAPONS)
					{
						debugTargetPosition = targetPosition;
						debugLastTargetPosition = debugTargetPosition;
						debugRelVelAdj = num6 * (targetVelocity - smoothedPartVelocity);
						debugAccAdj = 0.5f * num6 * num6 * targetAcceleration;
						debugGravAdj = val16;
					}
					break;
				}
				case WeaponTypes.Rocket:
					val = AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, predictedFlightTime) + trajectoryOffset;
					targetDistance = Mathf.Clamp(Vector3.Distance(targetPosition, val9), 0f, maxTargetingRange);
					break;
				}
			}
			if (targetInVisualRange && BDArmorySettings.AIMING_VISUAL_MALUS > 0f)
			{
				malusReduction = (1f + Mathf.Min(malusReductionPerShot * (float)shotsFiredSinceAcquiringTarget, 99f)) * (1f + Mathf.Min(Time.time - targetAcquisitionTime, 9f));
				float num8 = malusSightingAccuracy * targetDistance * ((smoothedPartVelocity - targetVelocity).OneNorm() + 1f) / malusReduction + (smoothedPartAcceleration - targetAcceleration).OneNorm();
				kinematicAimMalusDelta = 0.99f * kinematicAimMalusDelta + 0.01f * num8 * Random.insideUnitSphere;
				kinematicAimMalus = 0.9f * kinematicAimMalus + 0.1f / malusReduction * kinematicAimMalusDelta;
				val += BDArmorySettings.AIMING_VISUAL_MALUS * kinematicAimMalus;
				fixedLeadOffset = val8 - val;
				finalAimTarget = val8 - fixedLeadOffset;
				targetDistance = Mathf.Clamp(Vector3.Distance(targetPosition, val9), 0f, maxTargetingRange);
			}
			else
			{
				fixedLeadOffset = val8 - val;
				finalAimTarget = val;
			}
			staleFinalAimTarget = finalAimTarget;
			staleTargetVelocity = targetVelocity + BDKrakensbane.FrameVelocityV3f;
			staleTargetAcceleration = targetAcceleration;
			stalePartVelocity = smoothedPartVelocity + BDKrakensbane.FrameVelocityV3f;
			staleGoodTargetTime = Time.time;
			if (eFuzeType == PooledBullet.BulletFuzeTypes.Timed || eFuzeType == PooledBullet.BulletFuzeTypes.Flak)
			{
				if (targetAcquired)
				{
					defaultDetonationRange = targetDistance;
				}
				else
				{
					defaultDetonationRange = maxEffectiveDistance;
				}
			}
		}
		if (slaved && !targetAcquired)
		{
			return;
		}
		if (Object.op_Implicit((Object)(object)turret))
		{
			if (customTurret.Count > 0 && customTurret[0].isLocked && turret.Yaw <= BDArmorySettings.CUSTOM_TURRET_AIM_ASSIST)
			{
				return;
			}
			bool smoothRotation = turret.smoothRotation;
			if (aiControlled || slaved)
			{
				turret.smoothRotation = false;
			}
			turret.AimToTarget(finalAimTarget, pitch: true, yaw: true, IsCurrentWMWeapon());
			turret.smoothRotation = smoothRotation;
		}
		for (int j = 0; j < customTurret.Count; j++)
		{
			if (!((Object)(object)customTurret[j] == (Object)null) && !((Object)(object)((PartModule)customTurret[j]).vessel != (Object)(object)((PartModule)this).vessel) && !customTurret[j].isLocked)
			{
				customTurret[j].AimToTarget(finalAimTarget);
			}
		}
	}

	public void RunTrajectorySimulation()
	{
		//IL_07f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0805: Unknown result type (might be due to invalid IL or missing references)
		//IL_080c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0812: Unknown result type (might be due to invalid IL or missing references)
		//IL_081a: Unknown result type (might be due to invalid IL or missing references)
		//IL_081f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0824: Unknown result type (might be due to invalid IL or missing references)
		//IL_0829: Unknown result type (might be due to invalid IL or missing references)
		//IL_082b: Unknown result type (might be due to invalid IL or missing references)
		//IL_082d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0832: Unknown result type (might be due to invalid IL or missing references)
		//IL_0834: Unknown result type (might be due to invalid IL or missing references)
		//IL_0836: Unknown result type (might be due to invalid IL or missing references)
		//IL_083c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0841: Unknown result type (might be due to invalid IL or missing references)
		//IL_0843: Unknown result type (might be due to invalid IL or missing references)
		//IL_0896: Unknown result type (might be due to invalid IL or missing references)
		//IL_0898: Unknown result type (might be due to invalid IL or missing references)
		//IL_089a: Unknown result type (might be due to invalid IL or missing references)
		//IL_089e: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_08aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0872: Unknown result type (might be due to invalid IL or missing references)
		//IL_0874: Unknown result type (might be due to invalid IL or missing references)
		//IL_0876: Unknown result type (might be due to invalid IL or missing references)
		//IL_087a: Unknown result type (might be due to invalid IL or missing references)
		//IL_087f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0863: Unknown result type (might be due to invalid IL or missing references)
		//IL_0865: Unknown result type (might be due to invalid IL or missing references)
		//IL_0886: Unknown result type (might be due to invalid IL or missing references)
		//IL_0888: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a12: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a1b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a20: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a25: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a66: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a68: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a33: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a48: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a54: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a59: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a63: Unknown result type (might be due to invalid IL or missing references)
		//IL_0902: Unknown result type (might be due to invalid IL or missing references)
		//IL_0470: Unknown result type (might be due to invalid IL or missing references)
		//IL_0472: Unknown result type (might be due to invalid IL or missing references)
		//IL_0477: Unknown result type (might be due to invalid IL or missing references)
		//IL_047c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0481: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0988: Unknown result type (might be due to invalid IL or missing references)
		//IL_0994: Unknown result type (might be due to invalid IL or missing references)
		//IL_0999: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_035d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_0369: Unknown result type (might be due to invalid IL or missing references)
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0371: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		//IL_0379: Unknown result type (might be due to invalid IL or missing references)
		//IL_037b: Unknown result type (might be due to invalid IL or missing references)
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_04aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_048d: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_049e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_09bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_053c: Unknown result type (might be due to invalid IL or missing references)
		//IL_053e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0541: Unknown result type (might be due to invalid IL or missing references)
		//IL_0546: Unknown result type (might be due to invalid IL or missing references)
		//IL_054d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0552: Unknown result type (might be due to invalid IL or missing references)
		//IL_0554: Unknown result type (might be due to invalid IL or missing references)
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_0558: Unknown result type (might be due to invalid IL or missing references)
		//IL_055d: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_050a: Unknown result type (might be due to invalid IL or missing references)
		//IL_050c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0511: Unknown result type (might be due to invalid IL or missing references)
		//IL_0516: Unknown result type (might be due to invalid IL or missing references)
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_044d: Unknown result type (might be due to invalid IL or missing references)
		//IL_044f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0454: Unknown result type (might be due to invalid IL or missing references)
		//IL_0459: Unknown result type (might be due to invalid IL or missing references)
		//IL_06dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_056d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0573: Unknown result type (might be due to invalid IL or missing references)
		//IL_0579: Unknown result type (might be due to invalid IL or missing references)
		//IL_0580: Unknown result type (might be due to invalid IL or missing references)
		//IL_058c: Unknown result type (might be due to invalid IL or missing references)
		//IL_058e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0594: Unknown result type (might be due to invalid IL or missing references)
		//IL_0599: Unknown result type (might be due to invalid IL or missing references)
		//IL_059b: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09da: Unknown result type (might be due to invalid IL or missing references)
		//IL_09df: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0315: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0331: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_070e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0710: Unknown result type (might be due to invalid IL or missing references)
		//IL_0661: Unknown result type (might be due to invalid IL or missing references)
		//IL_0663: Unknown result type (might be due to invalid IL or missing references)
		//IL_0665: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0635: Unknown result type (might be due to invalid IL or missing references)
		//IL_063e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0658: Unknown result type (might be due to invalid IL or missing references)
		//IL_065a: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Unknown result type (might be due to invalid IL or missing references)
		//IL_077f: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cb: Unknown result type (might be due to invalid IL or missing references)
		if ((eWeaponType != WeaponTypes.Rocket || ((!BDArmorySettings.AIM_ASSIST || !BDArmorySettings.DRAW_AIMERS || !((PartModule)this).vessel.isActiveVessel) && !aiControlled)) && (!BDArmorySettings.AIM_ASSIST || !BDArmorySettings.DRAW_AIMERS || (!BDArmorySettings.DEBUG_LINES && (!Object.op_Implicit((Object)(object)((PartModule)this).vessel) || !((PartModule)this).vessel.isActiveVessel || aiControlled || MapView.MapIsEnabled || pointingAtSelf || eWeaponType == WeaponTypes.Rocket))))
		{
			return;
		}
		Transform val = fireTransforms[0];
		if (eWeaponType == WeaponTypes.Rocket && rocketPod)
		{
			val = rockets[0].parent;
		}
		Vector3 val7;
		if ((eWeaponType == WeaponTypes.Laser || (eWeaponType == WeaponTypes.Ballistic && !bulletDrop)) && BDArmorySettings.AIM_ASSIST && BDArmorySettings.DRAW_AIMERS)
		{
			Ray val2 = new Ray(val.position, val.forward);
			RaycastHit val3 = default;
			if (Physics.Raycast(val2, ref val3, maxTargetingRange, 76185601))
			{
				bulletPrediction = val3.point;
			}
			else
			{
				bulletPrediction = val2.GetPoint(maxTargetingRange);
			}
			pointingAtPosition = val2.GetPoint(maxTargetingRange);
		}
		else if (eWeaponType == WeaponTypes.Ballistic && BDArmorySettings.AIM_ASSIST && BDArmorySettings.DRAW_AIMERS)
		{
			float timeGap = GetTimeGap();
			float num = ((timeSinceFired - timeGap >= TimeWarp.fixedDeltaTime) ? TimeWarp.fixedDeltaTime : (TimeWarp.fixedDeltaTime - (TimeWarp.fixedDeltaTime + timeGap - timeSinceFired) % TimeWarp.fixedDeltaTime));
			if (num < 0.0001f)
			{
				num = TimeWarp.fixedDeltaTime;
			}
			Vector3 val4 = AIUtils.PredictPosition(val.position, ((PartModule)this).part.rb.velocity, Vector3d.op_Implicit(((PartModule)this).vessel.acceleration_immediate), Time.fixedDeltaTime);
			Vector3 val5 = (bulletDrop ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(val4))) : Vector3.zero);
			Vector3 position = AIUtils.PredictPosition(val4, baseBulletVelocity * val.forward, val5, num);
			Ray val6 = new Ray(val4, position - val4);
			val7 = position - val4;
			RaycastHit val8 = default;
			if (Physics.Raycast(val6, ref val8, val7.magnitude, 76185601))
			{
				bulletPrediction = val8.point;
				return;
			}
			Vector3 val9 = ((PartModule)this).part.rb.velocity + BDKrakensbane.FrameVelocityV3f + baseBulletVelocity * val.forward + num * val5;
			float timeStep = Mathf.Clamp(Mathf.Min(maxTargetingRange, Mathf.Max(targetDistance, origTargetDistance)) / val9.magnitude / 2f, Time.fixedDeltaTime, Time.fixedDeltaTime * BDArmorySettings.BALLISTIC_TRAJECTORY_SIMULATION_MULTIPLIER);
			Vector3 velocity = val9;
			float num2 = maxTargetingRange / baseBulletVelocity;
			val7 = targetPosition - position;
			BallisticTrajectorySimulation(ref position, velocity, num2 / Vector3.Dot(val7.normalized, val.forward), timeStep, 0f, FlightGlobals.getAltitudeAtPos(targetPosition) < 0f);
			bulletPrediction = position;
		}
		else
		{
			if (eWeaponType != WeaponTypes.Rocket)
			{
				return;
			}
			float num3 = 0f;
			float lifeTime = rocketInfo.lifeTime;
			Vector3 position2 = val.position;
			Vector3 val10 = smoothedPartVelocity;
			Vector3 val11 = position2;
			Vector3 val12 = val.forward;
			Quaternion val13 = val.rotation;
			Vector3 val14 = Quaternion.Inverse(val13) * val12;
			Vector3 val15 = val11;
			bool flag = false;
			float num4 = Mathf.Clamp01(2.5f * (float)FlightGlobals.getAtmDensity(((PartModule)this).vessel.staticPressurekPa, ((PartModule)this).vessel.externalTemperature, ((PartModule)this).vessel.mainBody));
			MissileFire weaponManager = WeaponManager;
			bool flag2 = Object.op_Implicit((Object)(object)turret) && Object.op_Implicit((Object)(object)weaponManager) && (weaponManager.slavingTurrets || weaponManager.guardMode);
			bool flag3 = ((PartModule)this).vessel.InOrbit();
			if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DRAW_AIMERS)
			{
				if (trajectoryPoints == null)
				{
					trajectoryPoints = new List<Vector3>();
				}
				trajectoryPoints.Clear();
				trajectoryPoints.Add(val11);
			}
			float fixedDeltaTime = Time.fixedDeltaTime;
			val11 += fixedDeltaTime * val10;
			num3 += fixedDeltaTime;
			RaycastHit val19 = default;
			RaycastHit val20 = default;
			while (true)
			{
				Vector3 val16 = (FlightGlobals.RefFrameIsRotating ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(val11))) : Vector3.zero);
				if (num3 <= thrustTime)
				{
					val16 += thrust / rocketMass * val12;
				}
				Vector3 val17 = val10 + BDKrakensbane.FrameVelocityV3f;
				if (BDArmorySettings.BULLET_WATER_DRAG && FlightGlobals.getAltitudeAtPos(val11) < 0f)
				{
					val16 += (0f - 0.5f * val17.sqrMagnitude * 0.5f * ((float)Math.PI * caliber * caliber * 0.25f / 1000000f)) / rocketMass * val12;
				}
				if (num4 > 0f)
				{
					float num5 = num4 * 0.5f * 0.012f * val17.sqrMagnitude * fixedDeltaTime;
					val13 = Quaternion.RotateTowards(val13, Quaternion.LookRotation(val17, val.up), num5);
					val12 = val13 * val14;
				}
				float num7;
				if (num3 > thrustTime)
				{
					Vector3 val18 = AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, num3);
					float num6 = lifeTime - num3;
					num7 = AIUtils.TimeToCPA(val18 - val11, targetVelocity - val10, targetAcceleration - val16, num6);
					val15 = AIUtils.PredictPosition(val11, val10, val16, num7);
					if (!flag)
					{
						bulletPrediction = val15;
					}
					if (BDArmorySettings.AIM_ASSIST && BDArmorySettings.DRAW_AIMERS && !flag)
					{
						if (FlightGlobals.RefFrameIsRotating)
						{
							val7 = val15 - val11;
							fixedDeltaTime = Mathf.Clamp(Mathf.Min(val7.magnitude / val10.magnitude, num6) / 8f, Time.fixedDeltaTime, Time.fixedDeltaTime * BDArmorySettings.BALLISTIC_TRAJECTORY_SIMULATION_MULTIPLIER);
							BallisticTrajectorySimulation(ref val11, val10, num6, fixedDeltaTime, num3, FlightGlobals.getAltitudeAtPos(targetPosition) < 0f, SimulationStage.Normal, resetTrajectoryPoints: false);
							bulletPrediction = val11;
						}
						else if (Physics.Raycast(new Ray(val11, val10), ref val19, val10.magnitude * num6, 76185601) && (Object)(object)val19.collider != (Object)null && (Object)(object)((Component)val19.collider).gameObject != (Object)null && (Object)(object)((Component)val19.collider).gameObject.GetComponentInParent<Part>() != (Object)(object)((PartModule)this).part)
						{
							bulletPrediction = val19.point;
						}
					}
					num3 += num7;
					break;
				}
				val10 += fixedDeltaTime * val16;
				if (!flag3 && !flag && !aiControlled && !flag2 && Physics.Raycast(val11, val10, ref val20, fixedDeltaTime * val10.magnitude, 76185601) && (Object)(object)val20.collider != (Object)null && (Object)(object)((Component)val20.collider).gameObject != (Object)null && (Object)(object)((Component)val20.collider).gameObject.GetComponentInParent<Part>() != (Object)(object)((PartModule)this).part)
				{
					bulletPrediction = val20.point;
					flag = true;
					try
					{
						Part val21 = ((Component)val20.collider).gameObject.GetComponentInParent<Part>();
						KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val20.collider).gameObject);
						if ((Object)(object)componentUpwards != (Object)null)
						{
							val21 = ((PartModule)componentUpwards).part;
						}
						if ((Object)(object)val21 == (Object)null)
						{
							autoFire = false;
							autoFireFailReason = "Null target";
						}
					}
					catch (NullReferenceException ex)
					{
						Debug.Log((object)("[BDArmory.ModuleWeapon]:NullReferenceException for Ballistic Hit: " + ex.Message));
					}
				}
				Vector3 val22 = AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, num3);
				num7 = AIUtils.TimeToCPA(relVelocity: targetVelocity + num3 * targetAcceleration - val10, relPosition: val22 - val11, relAcceleration: targetAcceleration - val16, maxTime: fixedDeltaTime);
				if (num7 < 0f)
				{
					if (!flag)
					{
						bulletPrediction = val15;
					}
					break;
				}
				if (num7 < fixedDeltaTime)
				{
					val15 = AIUtils.PredictPosition(val11, val10, val16, num7);
					if (!flag)
					{
						bulletPrediction = val15;
					}
					num3 += num7;
					break;
				}
				val15 = val11;
				val11 += fixedDeltaTime * val10;
				num3 += fixedDeltaTime;
				if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DRAW_AIMERS && !flag)
				{
					trajectoryPoints.Add(val11);
				}
				if (num3 > lifeTime)
				{
					if (!flag)
					{
						bulletPrediction = val11;
					}
					break;
				}
			}
			if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DRAW_AIMERS)
			{
				trajectoryPoints.Add(bulletPrediction);
				trajectoryRenderer = ((Component)this).gameObject.GetComponent<LineRenderer>();
				if ((Object)(object)trajectoryRenderer == (Object)null)
				{
					trajectoryRenderer = ((Component)this).gameObject.AddComponent<LineRenderer>();
					trajectoryRenderer.startWidth = 0.1f;
					trajectoryRenderer.endWidth = 0.1f;
				}
				((Renderer)trajectoryRenderer).enabled = true;
				trajectoryRenderer.positionCount = trajectoryPoints.Count;
				int num8 = 0;
				Vector3 val23 = (BDKrakensbane.IsActive ? Vector3.zero : AIUtils.PredictPosition(Vector3.zero, Vector3d.op_Implicit(((PartModule)this).vessel.Velocity()), Vector3d.op_Implicit(((PartModule)this).vessel.acceleration), Time.fixedDeltaTime));
				using List<Vector3>.Enumerator enumerator = trajectoryPoints.GetEnumerator();
				while (enumerator.MoveNext())
				{
					trajectoryRenderer.SetPosition(num8, enumerator.Current + val23);
					num8++;
				}
			}
			predictedFlightTime = num3;
			Vector3 val24 = position2 + targetDistance * val.forward;
			if (!FlightGlobals.RefFrameIsRotating)
			{
				val24 -= 0.5f * predictedFlightTime * predictedFlightTime * Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(val24)));
			}
			trajectoryOffset = val24 - val15;
		}
	}

	public float BallisticTrajectorySimulation(ref Vector3 position, Vector3 velocity, float maxTime, float timeStep, float startTime = 0f, bool ignoreWater = false, SimulationStage stage = SimulationStage.Normal, bool resetTrajectoryPoints = true)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_044e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0355: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_0378: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_038e: Unknown result type (might be due to invalid IL or missing references)
		//IL_038f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0395: Unknown result type (might be due to invalid IL or missing references)
		//IL_039a: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0506: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03da: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0403: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_050b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_041f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0284: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_028f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0294: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0526: Unknown result type (might be due to invalid IL or missing references)
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_052d: Unknown result type (might be due to invalid IL or missing references)
		float num = 0f;
		if (FlightGlobals.getAltitudeAtPos(position) < 0f)
		{
			ignoreWater = true;
		}
		bool flag = ((PartModule)this).vessel.InOrbit();
		Vector3 val = Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(position)));
		velocity += 0.5f * timeStep * val;
		Ray val2 = default;
		RaycastHit val3 = default;
		if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DRAW_AIMERS && stage == SimulationStage.Normal)
		{
			if (trajectoryPoints == null)
			{
				trajectoryPoints = new List<Vector3>();
			}
			if (resetTrajectoryPoints)
			{
				trajectoryPoints.Clear();
			}
			if (trajectoryPoints.Count == 0)
			{
				trajectoryPoints.Add(fireTransforms[0].position);
			}
			trajectoryPoints.Add(position);
		}
		while (num < maxTime)
		{
			val2.origin = position;
			val2.direction = velocity;
			Vector3 val4 = timeStep * velocity;
			float altitudeAtPos = FlightGlobals.getAltitudeAtPos(position + val4);
			if ((!flag && Physics.Raycast(val2, ref val3, val4.magnitude, 76185601) && (Object)(object)val3.collider != (Object)null && (Object)(object)((Component)val3.collider).gameObject != (Object)null && (Object)(object)((Component)val3.collider).gameObject.GetComponentInParent<Part>() != (Object)(object)((PartModule)this).part) || (!ignoreWater && altitudeAtPos < 0f) || (stage == SimulationStage.Normal && num + timeStep > maxTime))
			{
				switch (stage)
				{
				case SimulationStage.Normal:
					if (num + timeStep > maxTime)
					{
						velocity -= 0.5f * timeStep * val;
						float num4 = BallisticTrajectorySimulation(ref position, velocity, maxTime - num, (maxTime - num) / 4f, startTime + num, ignoreWater, SimulationStage.Final, resetTrajectoryPoints: false);
						num += num4;
						break;
					}
					goto case SimulationStage.Refining;
				case SimulationStage.Refining:
				{
					velocity -= 0.5f * timeStep * val;
					float num3 = BallisticTrajectorySimulation(ref position, velocity, timeStep, timeStep / 4f, startTime + num, ignoreWater, (timeStep > 5f * Time.fixedDeltaTime) ? SimulationStage.Refining : SimulationStage.Final, resetTrajectoryPoints: false);
					num += num3;
					break;
				}
				case SimulationStage.Final:
					if (!ignoreWater && altitudeAtPos < 0f)
					{
						float altitudeAtPos2 = FlightGlobals.getAltitudeAtPos(position);
						timeStep *= altitudeAtPos2 / (altitudeAtPos2 - altitudeAtPos);
						num += timeStep;
						position += timeStep * velocity;
					}
					else
					{
						if (flag)
						{
							break;
						}
						float num2 = num;
						Vector3 val5 = val3.point - position;
						num = num2 + val5.magnitude / velocity.magnitude;
						position = val3.point;
						if (!((Object)(object)val3.collider != (Object)null) || !((Object)(object)((Component)val3.collider).gameObject != (Object)null))
						{
							break;
						}
						try
						{
							Part val6 = ((Component)val3.collider).gameObject.GetComponentInParent<Part>();
							KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val3.collider).gameObject);
							if ((Object)(object)componentUpwards != (Object)null)
							{
								val6 = ((PartModule)componentUpwards).part;
							}
							if ((Object)(object)val6 == (Object)null)
							{
								autoFire = false;
								autoFireFailReason = "Null target";
							}
						}
						catch (NullReferenceException ex)
						{
							Debug.Log((object)("[BDArmory.ModuleWeapon]:NullReferenceException for Ballistic Hit: " + ex.Message));
						}
					}
					break;
				}
				break;
			}
			float num5 = AIUtils.TimeToCPA(AIUtils.PredictPosition(targetPosition, targetVelocity, targetAcceleration, num) - position, targetVelocity + num * targetAcceleration - velocity, targetAcceleration - val, timeStep);
			if (num5 < timeStep)
			{
				position = AIUtils.PredictPosition(position, velocity, val, num5);
				num += num5;
				break;
			}
			position += val4;
			val = Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(position)));
			velocity += timeStep * val;
			num += timeStep;
			if (BDArmorySettings.DEBUG_LINES && BDArmorySettings.DRAW_AIMERS)
			{
				trajectoryPoints.Add(position);
			}
		}
		if ((BDArmorySettings.DEBUG_LINES && BDArmorySettings.DRAW_AIMERS) & resetTrajectoryPoints)
		{
			trajectoryPoints.Add(position);
			trajectoryRenderer = ((Component)this).gameObject.GetComponent<LineRenderer>();
			if ((Object)(object)trajectoryRenderer == (Object)null)
			{
				trajectoryRenderer = ((Component)this).gameObject.AddComponent<LineRenderer>();
				trajectoryRenderer.startWidth = 0.1f;
				trajectoryRenderer.endWidth = 0.1f;
			}
			((Renderer)trajectoryRenderer).enabled = true;
			trajectoryRenderer.positionCount = trajectoryPoints.Count;
			int num6 = 0;
			Vector3 val7 = (BDKrakensbane.IsActive ? Vector3.zero : AIUtils.PredictPosition(Vector3.zero, Vector3d.op_Implicit(((PartModule)this).vessel.Velocity()), Vector3d.op_Implicit(((PartModule)this).vessel.acceleration), Time.fixedDeltaTime));
			using List<Vector3>.Enumerator enumerator = trajectoryPoints.GetEnumerator();
			while (enumerator.MoveNext())
			{
				trajectoryRenderer.SetPosition(num6, enumerator.Current + val7);
				num6++;
			}
		}
		return num;
	}

	public (Vector3, Vector3, float) BallisticTrajectoryClosestApproachSimulation(Vector3 position, Vector3 velocity, bool bulletDrop, Vector3 targetPosition, Vector3 targetVelocity, Vector3 targetAcceleration, bool targetIsSupported, float timeStep, float maxTime, AIUtils.CPAType cpaType = AIUtils.CPAType.Earliest, float elapsedTime = 0f, SimulationStage stage = SimulationStage.Normal)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		Vector3 item = position;
		Vector3 item2 = targetPosition;
		Vector3 val = (bulletDrop ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(position))) : Vector3.zero);
		Vector3 val2 = (targetIsSupported ? Vector3.zero : Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(targetPosition))));
		targetAcceleration -= val2;
		velocity += 0.5f * timeStep * val;
		targetVelocity += 0.5f * timeStep * (targetAcceleration + val2);
		bool flag = stage != SimulationStage.Normal || Vector3.Dot(targetPosition - position, targetVelocity - velocity) < 0f;
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		while (elapsedTime < maxTime && Time.realtimeSinceStartup - realtimeSinceStartup < 0.1f)
		{
			Vector3 val3 = position;
			Vector3 val4 = targetPosition;
			position += timeStep * velocity;
			targetPosition += timeStep * targetVelocity;
			if (!flag)
			{
				flag = Vector3.Dot(targetPosition - position, targetVelocity - velocity) < 0f;
				if (!flag && Vector3.Dot(targetVelocity - velocity, val2 + targetAcceleration - val) > 0f)
				{
					return (item, item2, 0f);
				}
			}
			if (flag && Vector3.Dot(targetPosition - position, targetVelocity - velocity) >= 0f)
			{
				velocity -= 0.5f * timeStep * val;
				targetVelocity -= 0.5f * timeStep * (targetAcceleration + val2);
				switch (stage)
				{
				case SimulationStage.Normal:
				case SimulationStage.Refining:
					return BallisticTrajectoryClosestApproachSimulation(val3, velocity, bulletDrop, val4, targetVelocity, targetAcceleration + val2, targetIsSupported, timeStep / 4f, maxTime, cpaType, elapsedTime, (timeStep > 5f * Time.fixedDeltaTime) ? SimulationStage.Refining : SimulationStage.Final);
				case SimulationStage.Final:
				{
					float num = AIUtils.TimeToCPA(val3 - val4, velocity - targetVelocity, val - (targetAcceleration + val2), timeStep);
					position = AIUtils.PredictPosition(val3, velocity, val, num);
					targetPosition = AIUtils.PredictPosition(val4, targetVelocity, targetAcceleration + val2, num);
					elapsedTime += num;
					return (position, targetPosition, elapsedTime);
				}
				}
			}
			val = (bulletDrop ? Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(position))) : Vector3.zero);
			if (!targetIsSupported)
			{
				val2 = Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(targetPosition)));
			}
			velocity += timeStep * val;
			targetVelocity += timeStep * (targetAcceleration + val2);
			elapsedTime += timeStep;
		}
		if (elapsedTime < maxTime)
		{
			Debug.LogWarning((object)"[BDArmory.ModuleWeapon]: Ballistic trajectory closest approach simulation timed out.");
		}
		return (position, targetPosition, elapsedTime);
	}

	public Vector3 GetLeadOffset()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return fixedLeadOffset;
	}

	private void UpdateOffsetWeapon()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		if (fireTransforms == null || fireTransforms.Length == 0)
		{
			return;
		}
		Vector3 val = fireTransforms[0].position;
		Vector3 val2 = fireTransforms[0].forward;
		if (((PartModule)this).part.symmetryCounterparts.Count > 0)
		{
			foreach (Part symmetryCounterpart in ((PartModule)this).part.symmetryCounterparts)
			{
				val += ((Component)symmetryCounterpart).transform.position;
				if (((Component)symmetryCounterpart).GetComponent<ModuleWeapon>().fireTransforms != null)
				{
					val2 += ((Component)symmetryCounterpart).GetComponent<ModuleWeapon>().fireTransforms[0].forward;
				}
			}
			val /= (float)(1 + ((PartModule)this).part.symmetryCounterparts.Count);
			val2 /= (float)(1 + ((PartModule)this).part.symmetryCounterparts.Count);
		}
		offsetWeaponPosition = val - ((PartModule)this).vessel.ReferenceTransform.position;
		offsetWeaponDirection = ((PartModule)this).vessel.ReferenceTransform.InverseTransformDirection(val2);
	}

	private void CheckAIAutofire()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		if (targetAcquired && aiControlled)
		{
			Transform val = fireTransforms[0];
			if (eWeaponType == WeaponTypes.Rocket && rocketPod)
			{
				val = rockets[0].parent;
			}
			Vector3 val2 = finalAimTarget - val.position;
			Vector3 forward = val.forward;
			targetCosAngle = Vector3.Dot(forward, val2.normalized);
			safeToFire = CheckForFriendlies(val);
			if (BDArmorySettings.BULLET_WATER_DRAG && eWeaponType == WeaponTypes.Ballistic && FlightGlobals.getAltitudeAtPos(fireTransforms[0].position) < 0f)
			{
				safeToFire = false;
			}
			if (safeToFire)
			{
				Vector3 val3;
				if (eWeaponType == WeaponTypes.Ballistic || eWeaponType == WeaponTypes.Laser)
				{
					autoFire = targetCosAngle >= targetAdjustedMaxCosAngle;
					autoFireFailReason = (autoFire ? "" : "Not on target");
				}
				else
				{
					int num;
					if (targetCosAngle >= targetAdjustedMaxCosAngle)
					{
						val3 = finalAimTarget - val.position;
						num = ((val3.sqrMagnitude > blastRadius * blastRadius * 2f) ? 1 : 0);
					}
					else
					{
						num = 0;
					}
					autoFire = (byte)num != 0;
					autoFireFailReason = (autoFire ? "" : "Not on target");
				}
				if (autoFire && VectorUtils.Angle(Vector3d.op_Implicit(targetPosition - val.position), Vector3d.op_Implicit(forward)) < 5f)
				{
					Vector3 position = val.position;
					Vector3 end;
					if (eWeaponType != WeaponTypes.Laser)
					{
						Vector3 position2 = val.position;
						Vector3 forward2 = val.forward;
						val3 = targetPosition - val.position;
						end = position2 + forward2 * Mathf.Min(1500f, val3.magnitude);
					}
					else
					{
						end = targetPosition;
					}
					if (RadarUtils.TerrainCheck(position, end))
					{
						autoFire = false;
						autoFireFailReason = "Terrain check";
					}
				}
			}
			else
			{
				autoFire = false;
				autoFireFailReason = "Not safe";
			}
			MissileFire weaponManager = WeaponManager;
			if (autoFire && (Object)(object)lastVisualTargetVessel != (Object)null && lastVisualTargetVessel.LandedOrSplashed && ((PartModule)this).vessel.LandedOrSplashed)
			{
				if (weaponManager.staleTarget.ContainsKey(lastVisualTargetVessel) && weaponManager.staleTarget[lastVisualTargetVessel])
				{
					autoFire = false;
					autoFireFailReason = "Stale target";
				}
				else
				{
					Debug.LogError((object)("[BDArmory.ModuleWeapon] staleTarget has null entry for " + ((Object)lastVisualTargetVessel).name));
				}
			}
		}
		else
		{
			autoFire = false;
			autoFireFailReason = (aiControlled ? "No target" : "Not AI controlled");
		}
		if ((autoFire && !BurstOverride && Time.time - autoFireTimer > autoFireLength) || (BurstOverride && autofireShotCount >= fireBurstLength))
		{
			autoFire = false;
			autoFireFailReason = "Disabled after burst";
			if (SpoolUpTime > 0f)
			{
				roundsPerMinute = baseRPM / 10f;
				spooltime = 0f;
			}
			if (eWeaponType == WeaponTypes.Laser && LaserGrowTime > 0f)
			{
				projectileColorC = GUIUtils.ParseColor255(projectileColor);
				startColorS = startColor.Split(","[0]);
				laserDamage = baseLaserdamage;
				tracerStartWidth = tracerBaseSWidth;
				tracerEndWidth = tracerBaseEWidth;
				Offset = 0f;
			}
		}
		if (isAPS && (fireTransforms[0].position - targetPosition).DotNormalized(targetVelocity - ((PartModule)this).part.rb.velocity) < 0.9f)
		{
			autoFire = false;
			autoFireFailReason = "APS threat direction";
		}
	}

	private bool CheckForFriendlies(Transform fireTransform)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0294: Unknown result type (might be due to invalid IL or missing references)
		//IL_0299: Unknown result type (might be due to invalid IL or missing references)
		//IL_029c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0303: Unknown result type (might be due to invalid IL or missing references)
		//IL_0315: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0325: Unknown result type (might be due to invalid IL or missing references)
		MissileFire weaponManager = WeaponManager;
		if ((Object)(object)weaponManager == (Object)null || (Object)(object)((PartModule)weaponManager).vessel == (Object)null)
		{
			return false;
		}
		Vector3 forward = fireTransform.forward;
		Vector3 val;
		if (eWeaponType == WeaponTypes.Laser)
		{
			using (List<Vessel>.Enumerator enumerator = FlightGlobals.Vessels.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					if (VesselModuleRegistry.IgnoredVesselTypes.Contains(enumerator.Current.vesselType) || (Object)(object)enumerator.Current == (Object)null || (Object)(object)enumerator.Current == (Object)(object)((PartModule)weaponManager).vessel)
					{
						continue;
					}
					MissileFire wM = enumerator.Current.ActiveController().WM;
					if (!((Object)(object)wM == (Object)null) && !(wM.Team != weaponManager.Team))
					{
						(float, Vector3) tuple = (enumerator.Current.CoM - fireTransform.position).MagNorm();
						float item = tuple.Item1;
						Vector3 item2 = tuple.Item2;
						Vessel current = enumerator.Current;
						val = default;
						Vector3 fireTransform2 = val;
						val = default;
						float num = current.GetRadius(fireTransform2, val) / item;
						float num2 = Mathf.Clamp(1f - 0.5f * num * num, -1f, 1f);
						if (Vector3.Dot(forward, item2) > num2)
						{
							return false;
						}
					}
				}
			}
			return true;
		}
		Vector3 val2 = ((PartModule)this).part.rb.velocity + BDKrakensbane.FrameVelocityV3f + ((eWeaponType == WeaponTypes.Rocket) ? (thrust * thrustTime / rocketMass * forward) : (baseBulletVelocity * forward));
		Vector3 val3 = Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(fireTransform.position)));
		Vector3 val4 = ((bulletDrop || eWeaponType == WeaponTypes.Rocket) ? val3 : Vector3.zero);
		using (List<Vessel>.Enumerator enumerator2 = FlightGlobals.Vessels.GetEnumerator())
		{
			while (enumerator2.MoveNext())
			{
				if (VesselModuleRegistry.IgnoredVesselTypes.Contains(enumerator2.Current.vesselType) || (Object)(object)enumerator2.Current == (Object)null || (Object)(object)enumerator2.Current == (Object)(object)((PartModule)weaponManager).vessel)
				{
					continue;
				}
				MissileFire wM2 = enumerator2.Current.ActiveController().WM;
				if ((Object)(object)wM2 == (Object)null || wM2.Team != weaponManager.Team)
				{
					continue;
				}
				Vector3 coM = enumerator2.Current.CoM;
				Vector3d val5 = enumerator2.Current.Velocity();
				Vector3d acceleration = enumerator2.Current.acceleration;
				Vector3 val6 = coM - fireTransform.position;
				Vector3d val7 = val5 - val2;
				Vector3d val8 = acceleration - val4;
				float num3 = AIUtils.TimeToCPA(val6, Vector3d.op_Implicit(val7), Vector3d.op_Implicit(val8), maxTargetingRange / val2.magnitude);
				if (num3 != 0f)
				{
					val = AIUtils.PredictPosition(val6, Vector3d.op_Implicit(val7), Vector3d.op_Implicit(val8), num3);
					float sqrMagnitude = val.sqrMagnitude;
					Vessel current2 = enumerator2.Current;
					val = default;
					Vector3 fireTransform3 = val;
					val = default;
					float num4 = current2.GetRadius(fireTransform3, val) + val6.magnitude * ((float)Math.PI / 180f) * maxDeviation;
					if (sqrMagnitude < num4 * num4)
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	private void CheckFinalFire()
	{
		//IL_041d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Unknown result type (might be due to invalid IL or missing references)
		finalFire = false;
		if (fireConditionCheck)
		{
			if (pointingAtSelf || isOverheated || isReloading || (aiControlled && (engageRangeMax < targetDistance || engageRangeMin > targetDistance)))
			{
				if (useRippleFire)
				{
					((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(InitialFireDelay * TimeWarp.CurrentRate));
					isRippleFiring = true;
				}
				if (eWeaponType != WeaponTypes.Laser || ((pulseLaser || BurstFire) && (pulseLaser || !BurstFire || RoundsRemaining < RoundsPerMag) && (!pulseLaser || !(timeSinceFired > beamDuration))))
				{
					return;
				}
				if (!conicAoE)
				{
					for (int i = 0; i < laserRenderers.Length; i++)
					{
						((Renderer)laserRenderers[i]).enabled = false;
					}
				}
				else if (beamCone != null)
				{
					for (int j = 0; j < beamCone.Length; j++)
					{
						beamCone[j].SetActive(false);
					}
				}
				return;
			}
			if (SpoolUpTime > 0f && spooltime < 1f)
			{
				spooltime += TimeWarp.deltaTime / SpoolUpTime;
				spooltime = Mathf.Clamp01(spooltime);
				roundsPerMinute = Mathf.Lerp(baseRPM / 10f, baseRPM, spooltime);
			}
			if (!useRippleFire || isRippleFiring || WeaponManager.GetRippleIndex(WeaponName) == rippleIndex)
			{
				finalFire = true;
			}
			if (BurstFire && RoundsRemaining > 0 && RoundsRemaining < RoundsPerMag)
			{
				finalFire = true;
			}
			if (eWeaponType != WeaponTypes.Laser)
			{
				return;
			}
			if (LaserGrowTime > 0f)
			{
				laserDamage = Mathf.Lerp(laserDamage, laserMaxDamage, 0.02f / LaserGrowTime);
				tracerStartWidth = Mathf.Lerp(tracerStartWidth, tracerMaxStartWidth, 0.02f / LaserGrowTime);
				tracerEndWidth = Mathf.Lerp(tracerEndWidth, tracerMaxEndWidth, 0.02f / LaserGrowTime);
				if (DynamicBeamColor)
				{
					startColorS[0] = Mathf.Lerp(float.Parse(startColorS[0]), float.Parse(endColorS[0]), 0.02f / LaserGrowTime).ToString();
					startColorS[1] = Mathf.Lerp(float.Parse(startColorS[1]), float.Parse(endColorS[1]), 0.02f / LaserGrowTime).ToString();
					startColorS[2] = Mathf.Lerp(float.Parse(startColorS[2]), float.Parse(endColorS[2]), 0.02f / LaserGrowTime).ToString();
					startColorS[3] = Mathf.Lerp(float.Parse(startColorS[3]), float.Parse(endColorS[3]), 0.02f / LaserGrowTime).ToString();
				}
				for (int k = 0; k < 4; k++)
				{
					projectileColorC[k] = float.Parse(startColorS[k]) / 255f;
				}
			}
			UpdateLaserSpecifics(DynamicBeamColor, dynamicFX, LaserGrowTime > 0f, beamScrollRate != 0f);
			return;
		}
		if ((Object)(object)WeaponManager != (Object)null && WeaponManager.GetRippleIndex(WeaponName) == rippleIndex)
		{
			((MonoBehaviour)this).StartCoroutine(IncrementRippleIndex(0f));
			isRippleFiring = false;
		}
		if (eWeaponType == WeaponTypes.Laser)
		{
			if (LaserGrowTime > 0f)
			{
				projectileColorC = GUIUtils.ParseColor255(projectileColor);
				startColorS = startColor.Split(","[0]);
				laserDamage = baseLaserdamage;
				tracerStartWidth = tracerBaseSWidth;
				tracerEndWidth = tracerBaseEWidth;
				Offset = 0f;
			}
			if ((!pulseLaser && !BurstFire) || (!pulseLaser && BurstFire && RoundsRemaining >= RoundsPerMag) || (pulseLaser && timeSinceFired > beamDuration))
			{
				if (!conicAoE)
				{
					for (int l = 0; l < laserRenderers.Length; l++)
					{
						((Renderer)laserRenderers[l]).enabled = false;
					}
				}
				else if (beamCone != null)
				{
					for (int m = 0; m < beamCone.Length; m++)
					{
						beamCone[m].SetActive(false);
					}
				}
			}
		}
		if (SpoolUpTime > 0f && spooltime > 0f)
		{
			spooltime -= TimeWarp.deltaTime / SpoolUpTime;
			spooltime = Mathf.Clamp01(spooltime);
			roundsPerMinute = Mathf.Lerp(baseRPM, baseRPM / 10f, spooltime);
		}
		if (!hasCharged)
		{
			return;
		}
		if (hasChargeHoldAnimation)
		{
			chargeHoldState.enabled = true;
			if (chargeHoldState.normalizedTime > 1f)
			{
				chargeHoldState.normalizedTime = 0f;
			}
			chargeHoldState.speed = fireAnimSpeed;
		}
		else if (hasChargeAnimation)
		{
			chargeState.enabled = true;
			chargeState.speed = 0f;
			chargeState.normalizedTime = 1f;
		}
		if (ChargeTime > 0f && timeSinceFired > chargeHoldLength && !isReloading)
		{
			hasCharged = false;
			if (electricResource)
			{
				RoundsRemaining = 0;
			}
			if ((hasChargeAnimation && hasChargeHoldAnimation) || postFireChargeAnim)
			{
				chargeRoutine = ((MonoBehaviour)this).StartCoroutine(ChargeRoutine(discharge: true));
			}
		}
	}

	private void AimAndFire()
	{
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		if ((!aimAndFireIfPossible && !aimOnly) || (Object)(object)this == (Object)null || (Object)(object)((PartModule)this).vessel == (Object)null || !((PartModule)this).vessel.loaded || !((Component)this).gameObject.activeInHierarchy || (Object)(object)FlightGlobals.currentMainBody == (Object)null)
		{
			return;
		}
		MissileFire weaponManager = WeaponManager;
		if ((Object)(object)weaponManager == (Object)null)
		{
			return;
		}
		if (isAPS || (weaponManager.guardMode && dualModeAPS))
		{
			if (isAPS)
			{
				TrackIncomingProjectile();
			}
			if (weaponManager.guardMode && dualModeAPS && !TrackIncomingProjectile())
			{
				UpdateTargetVessel();
			}
		}
		else
		{
			UpdateTargetVessel();
		}
		if (targetAcquired)
		{
			bool flag = lastTargetAcquisitionType != targetAcquisitionType || (targetAcquisitionType == TargetAcquisitionType.Visual && (Object)(object)lastVisualTargetVessel != (Object)(object)visualTargetVessel);
			SmoothTargetKinematics(targetPosition, targetVelocity, targetAcceleration, targetIsLandedOrSplashed, flag);
			if (flag && BDArmorySettings.AIMING_VISUAL_MALUS > 0f)
			{
				shotsFiredSinceAcquiringTarget = ((targetAcquisitionType == TargetAcquisitionType.Radar || targetAcquisitionType == TargetAcquisitionType.Slaved) ? 4 : 0);
				targetAcquisitionTime = Time.time;
				float num = malusSightingAccuracy;
				Vector3 val = targetPosition - ((Component)this).transform.position;
				float num2 = num * val.magnitude * ((smoothedPartVelocity - targetVelocity).OneNorm() + 1f) + (smoothedPartAcceleration - targetAcceleration).OneNorm();
				kinematicAimMalusDelta = 0.1f * num2 * Random.insideUnitSphere;
				kinematicAimMalus = 0.1f * num2 * Random.insideUnitSphere;
			}
		}
		Aim();
		if (aimAndFireIfPossible)
		{
			CheckWeaponSafety();
			CheckAIAutofire();
			CheckFinalFire();
			if (finalFire)
			{
				if (ChargeTime > 0f && !hasCharged)
				{
					if (!isCharging)
					{
						if (chargeRoutine != null)
						{
							((MonoBehaviour)this).StopCoroutine(chargeRoutine);
							chargeRoutine = null;
						}
						chargeRoutine = ((MonoBehaviour)this).StartCoroutine(ChargeRoutine());
					}
					else
					{
						aimAndFireIfPossible = false;
						aimOnly = false;
					}
				}
				else
				{
					switch (eWeaponType)
					{
					case WeaponTypes.Laser:
						if (FireLaser())
						{
							if (!conicAoE)
							{
								for (int i = 0; i < laserRenderers.Length; i++)
								{
									((Renderer)laserRenderers[i]).enabled = true;
								}
							}
							else if (beamCone != null)
							{
								for (int j = 0; j < beamCone.Length; j++)
								{
									beamCone[j].SetActive(true);
								}
							}
							if (isAPS && ((Object)(object)tgtShell != (Object)null || (Object)(object)tgtRocket != (Object)null))
							{
								((MonoBehaviour)this).StartCoroutine(KillIncomingProjectile(tgtShell, tgtRocket));
							}
						}
						else
						{
							if ((pulseLaser || BurstFire) && (pulseLaser || !BurstFire || RoundsRemaining < RoundsPerMag) && (!pulseLaser || !(timeSinceFired > beamDuration)))
							{
								break;
							}
							if (!conicAoE)
							{
								for (int k = 0; k < laserRenderers.Length; k++)
								{
									((Renderer)laserRenderers[k]).enabled = false;
								}
							}
							else if (beamCone != null)
							{
								for (int l = 0; l < beamCone.Length; l++)
								{
									beamCone[l].SetActive(false);
								}
							}
						}
						break;
					case WeaponTypes.Ballistic:
						Fire();
						break;
					case WeaponTypes.Rocket:
						FireRocket();
						break;
					}
					shotsFiredSinceAcquiringTarget++;
				}
			}
		}
		aimAndFireIfPossible = false;
		aimOnly = false;
	}

	private void DrawAlignmentIndicator()
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_027b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		//IL_033f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0344: Unknown result type (might be due to invalid IL or missing references)
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_0369: Unknown result type (might be due to invalid IL or missing references)
		//IL_036e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e8: Unknown result type (might be due to invalid IL or missing references)
		if (fireTransforms == null || (Object)(object)fireTransforms[0] == (Object)null)
		{
			return;
		}
		Part rootPart = EditorLogic.RootPart;
		if ((Object)(object)rootPart == (Object)null)
		{
			return;
		}
		Transform referenceTransform = rootPart.GetReferenceTransform();
		if (!Object.op_Implicit((Object)(object)referenceTransform))
		{
			return;
		}
		Vector3 val = fireTransforms[0].position + 5f * fireTransforms[0].forward;
		GUIUtils.DrawLineBetweenWorldPositions(fireTransforms[0].position, val, useThisWeaponForAim ? 8 : 4, useThisWeaponForAim ? Color.blue : Color.green);
		Vector3 up = referenceTransform.up;
		Vector3 planeNormal = -referenceTransform.forward;
		Vector3 right = referenceTransform.right;
		Vector3 worldPosB = fireTransforms[0].position + 5f * up;
		GUIUtils.DrawLineBetweenWorldPositions(fireTransforms[0].position, worldPosB, 2f, Color.white);
		GUIUtils.DrawLineBetweenWorldPositions(val, worldPosB, 2f, XKCDColors.Orange);
		string text = "";
		RaycastHit val2 = default;
		if (Physics.Raycast(new Ray(fireTransforms[0].position, fireTransforms[0].forward), ref val2, 1000f, 1))
		{
			Part val3 = ((Component)val2.collider).gameObject.GetComponentInParent<Part>();
			KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)val2.collider).gameObject);
			if ((Object)(object)componentUpwards != (Object)null)
			{
				val3 = ((PartModule)componentUpwards).part;
			}
			if ((Object)(object)val3 != (Object)null)
			{
				text = val3.partInfo.title;
				GUIUtils.DrawTextureOnWorldPos(val2.point, (Texture)(object)BDArmorySetup.Instance.redDotTexture, new Vector2(16f, 16f), 0f);
			}
		}
		if (GUIUtils.WorldToGUIPos(val, out var guiPos))
		{
			Rect val4 = new Rect(guiPos.x, guiPos.y, 100f, 200f);
			Vector3 val5 = 5f * fireTransforms[0].forward.ProjectOnPlanePreNormalized(right);
			Vector3 val6 = 5f * fireTransforms[0].forward.ProjectOnPlanePreNormalized(planeNormal);
			GUIUtils.DrawLineBetweenWorldPositions(fireTransforms[0].position + val5, val, 3f, Color.white);
			GUIUtils.DrawLineBetweenWorldPositions(fireTransforms[0].position + val6, val, 3f, Color.white);
			VectorUtils.Angle(Vector3d.op_Implicit(val5), Vector3d.op_Implicit(up));
			VectorUtils.Angle(Vector3d.op_Implicit(val6), Vector3d.op_Implicit(up));
			Vector3 val7 = Vector3.Project(referenceTransform.position - ((Component)fireTransforms[0]).transform.position, right);
			float magnitude = val7.magnitude;
			float num = 90f - VectorUtils.Angle(Vector3d.op_Implicit(val6), Vector3d.op_Implicit(referenceTransform.up));
			string text2 = ((!(Vector3.Dot(fireTransforms[0].forward, val7) > 0f)) ? "Diverging" : ("Converge: " + Mathf.Round(magnitude * Mathf.Tan(num * ((float)Math.PI / 180f))) + " m"));
			string text3 = $"X: {VectorUtils.Angle(Vector3d.op_Implicit(fireTransforms[0].forward), Vector3d.op_Implicit(val5)):0.00}";
			string text4 = $"Y: {VectorUtils.Angle(Vector3d.op_Implicit(fireTransforms[0].forward), Vector3d.op_Implicit(val6)):0.00}";
			string text5 = text3 + "\n" + text4 + "\n" + text2;
			if (!string.IsNullOrEmpty(text))
			{
				val4.width += (float)(6 * text.Length);
				text5 = text5 + "\nBlocked: " + text;
			}
			GUI.Label(val4, text5);
		}
	}

	private void CheckCrewed()
	{
		if (!gunnerSeatLookedFor)
		{
			IEnumerable<KerbalSeat> source = ((IEnumerable)((PartModule)this).part.Modules).OfType<KerbalSeat>();
			if (source.Count() > 0)
			{
				gunnerSeat = source.First();
			}
			else
			{
				gunnerSeat = null;
			}
			gunnerSeatLookedFor = true;
		}
		if (((Object)(object)gunnerSeat == (Object)null || (Object)(object)gunnerSeat.Occupant == (Object)null) && ((PartModule)this).part.protoModuleCrew.Count <= 0)
		{
			hasGunner = false;
		}
		else
		{
			hasGunner = true;
		}
	}

	private void UpdateHeat()
	{
		if (heat > maxHeat && !isOverheated)
		{
			isOverheated = true;
			autoFire = false;
			autoFireFailReason = "Overheated";
			hasCharged = false;
			if (hasChargeAnimation)
			{
				chargeRoutine = ((MonoBehaviour)this).StartCoroutine(ChargeRoutine(postFireChargeAnim));
			}
			if (!oneShotSound)
			{
				audioSource.Stop();
			}
			wasFiring = false;
			if (spinDownAnimation)
			{
				spinningDown = true;
			}
			audioSource2.PlayOneShot(overheatSound);
			MissileFire weaponManager = WeaponManager;
			if (Object.op_Implicit((Object)(object)weaponManager))
			{
				weaponManager.ResetGuardInterval();
			}
		}
		heat = Mathf.Clamp(heat - heatLoss * TimeWarp.fixedDeltaTime, 0f, float.PositiveInfinity);
		if (heat < maxHeat / 3f && isOverheated)
		{
			isOverheated = false;
			autofireShotCount = 0f;
			RoundsRemaining = 0;
		}
	}

	private void ReloadWeapon()
	{
		if (isReloading)
		{
			ReloadTimer = Mathf.Min(ReloadTimer + TimeWarp.fixedDeltaTime / ReloadTime, 1f);
			if (hasDeployAnim)
			{
				AnimTimer = Mathf.Min(AnimTimer + TimeWarp.fixedDeltaTime / (ReloadTime - deployState.length), 1f);
			}
		}
		if (RoundsRemaining >= RoundsPerMag && !isReloading && (ammoCount > 0.0 || BDArmorySettings.INFINITE_AMMO))
		{
			isReloading = true;
			autoFire = false;
			autoFireFailReason = "Reloading";
			if (eWeaponType == WeaponTypes.Laser)
			{
				if (!conicAoE)
				{
					for (int i = 0; i < laserRenderers.Length; i++)
					{
						((Renderer)laserRenderers[i]).enabled = false;
					}
				}
				else if (beamCone != null)
				{
					for (int j = 0; j < beamCone.Length; j++)
					{
						beamCone[j].SetActive(false);
					}
				}
			}
			wasFiring = false;
			MissileFire weaponManager = WeaponManager;
			if (Object.op_Implicit((Object)(object)weaponManager))
			{
				weaponManager.ResetGuardInterval();
			}
			showReloadMeter = true;
			if (hasReloadAnim)
			{
				if (reloadRoutine != null)
				{
					((MonoBehaviour)this).StopCoroutine(reloadRoutine);
					reloadRoutine = null;
				}
				reloadRoutine = ((MonoBehaviour)this).StartCoroutine(ReloadRoutine());
			}
			else
			{
				if (hasDeployAnim)
				{
					StopShutdownStartupRoutines();
					shutdownRoutine = ((MonoBehaviour)this).StartCoroutine(ShutdownRoutine(calledByReload: true));
				}
				if (!oneShotSound)
				{
					audioSource.Stop();
				}
				if (!string.IsNullOrEmpty(reloadAudioPath))
				{
					audioSource2.Stop();
					audioSource2.PlayOneShot(reloadAudioClip);
				}
			}
		}
		if (!hasReloadAnim && hasDeployAnim && AnimTimer >= 1f && isReloading)
		{
			if (eWeaponType == WeaponTypes.Rocket && rocketPod)
			{
				RoundsRemaining = 0;
				UpdateRocketScales();
			}
			if (weaponState != WeaponStates.Disabled && weaponState != WeaponStates.PoweringDown)
			{
				StopShutdownStartupRoutines();
				startupRoutine = ((MonoBehaviour)this).StartCoroutine(StartupRoutine(calledByReload: true));
			}
		}
		if (ReloadTimer >= 1f && isReloading)
		{
			RoundsRemaining = 0;
			autofireShotCount = 0f;
			gauge.UpdateReloadMeter(1f);
			showReloadMeter = false;
			isReloading = false;
			ReloadTimer = 0f;
			AnimTimer = 0f;
			if (eWeaponType == WeaponTypes.Rocket && rocketPod)
			{
				UpdateRocketScales();
			}
			if (!string.IsNullOrEmpty(reloadCompletePath))
			{
				audioSource2.Stop();
				audioSource2.PlayOneShot(reloadCompleteAudioClip);
			}
		}
	}

	private void UpdateTargetVessel()
	{
		//IL_0e6a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e6f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e75: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e7a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b1f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b24: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b46: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b4b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b50: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b61: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b66: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b6b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b71: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b76: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b7b: Unknown result type (might be due to invalid IL or missing references)
		//IL_051f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0525: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_052e: Unknown result type (might be due to invalid IL or missing references)
		//IL_053c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0541: Unknown result type (might be due to invalid IL or missing references)
		//IL_0547: Unknown result type (might be due to invalid IL or missing references)
		//IL_054c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0551: Unknown result type (might be due to invalid IL or missing references)
		//IL_0557: Unknown result type (might be due to invalid IL or missing references)
		//IL_055c: Unknown result type (might be due to invalid IL or missing references)
		//IL_032a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_0333: Unknown result type (might be due to invalid IL or missing references)
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ab6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0abb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a73: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a78: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a93: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a96: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e4f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e54: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_038c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0399: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c64: Unknown result type (might be due to invalid IL or missing references)
		//IL_0de5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0deb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0df4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e03: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e08: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e15: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e1d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e22: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e27: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e40: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cd6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ce6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ceb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cf0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d0c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a52: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_09fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a12: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a19: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d4c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d5c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d61: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d66: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d34: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d7a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d7c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d89: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d8e: Unknown result type (might be due to invalid IL or missing references)
		targetAcquired = false;
		targetInVisualRange = false;
		slaved = false;
		GPSTarget = false;
		radarTarget = false;
		bool flag = atprAcquired;
		atprAcquired = false;
		lastTargetAcquisitionType = targetAcquisitionType;
		MissileFire weaponManager = WeaponManager;
		if (BDArmorySettings.RUNWAY_PROJECT && BDArmorySettings.RUNWAY_PROJECT_ROUND == 41)
		{
			if (Time.time - staleGoodTargetTime > Mathf.Max(BDArmorySettings.FIRE_RATE_OVERRIDE / 60f, weaponManager.targetScanInterval))
			{
				targetAcquisitionType = TargetAcquisitionType.None;
			}
		}
		else if (Time.time - staleGoodTargetTime > Mathf.Max(roundsPerMinute / 60f, weaponManager.targetScanInterval))
		{
			targetAcquisitionType = TargetAcquisitionType.None;
		}
		if (Object.op_Implicit((Object)(object)weaponManager))
		{
			Vector3 val;
			if (Object.op_Implicit((Object)(object)visualTargetVessel))
			{
				val = ((Component)visualTargetVessel).transform.position - ((Component)this).transform.position;
				targetInVisualRange = val.sqrMagnitude < weaponManager.guardRange * weaponManager.guardRange;
			}
			if (Object.op_Implicit((Object)(object)weaponManager.vesselRadarData) && weaponManager.vesselRadarData.locked)
			{
				TargetSignatureData targetSignatureData = TargetSignatureData.noTarget;
				if (weaponManager.multiTargetNum > 1f && Object.op_Implicit((Object)(object)turret) && (maxPitch != minPitch || yawRange > 0f))
				{
					List<TargetSignatureData> lockedTargets = weaponManager.vesselRadarData.GetLockedTargets();
					for (int i = 0; i < lockedTargets.Count; i++)
					{
						if ((Object)(object)lockedTargets[i].vessel == (Object)(object)visualTargetVessel)
						{
							targetSignatureData = lockedTargets[i];
							break;
						}
					}
				}
				if (targetSignatureData.exists)
				{
					targetVelocity = targetSignatureData.velocity - BDKrakensbane.FrameVelocityV3f;
					ModuleRadar lockedByRadar = targetSignatureData.lockedByRadar;
					targetPosition = targetSignatureData.predictedPositionWithChaffFactor(lockedByRadar.radarChaffClutterFactor, lockedByRadar._radarChaffNotchVFac, lockedByRadar._radarChaffNotchRFac);
					targetRadius = 35f;
					targetAcceleration = targetSignatureData.acceleration;
					targetIsLandedOrSplashed = false;
					if (Object.op_Implicit((Object)(object)targetSignatureData.vessel))
					{
						Vessel vessel = targetSignatureData.vessel;
						val = default;
						Vector3 fireTransform = val;
						val = default;
						targetRadius = vessel.GetRadius(fireTransform, val);
						targetIsLandedOrSplashed = targetSignatureData.vessel.LandedOrSplashed;
					}
					targetAcquired = true;
					targetAcquisitionType = TargetAcquisitionType.Radar;
					radarTarget = true;
					slaved = true;
					if (BDArmorySettings.DEBUG_WEAPONS)
					{
						Debug.Log((object)("[BDArmory.ModuleWeapon - " + shortName + " is tracking target " + targetSignatureData.Name() + " via radarlock from " + ((PartModule)targetSignatureData.lockedByRadar).part.partInfo.title));
					}
					return;
				}
				bool flag2 = (Object)(object)weaponManager.slavedTarget.vessel != (Object)null;
				if (!flag2 || !targetInVisualRange || !(RadarUtils.GetVesselChaffFactor(weaponManager.slavedTarget.vessel) < 1f))
				{
					if (weaponManager.slavingTurrets)
					{
						slaved = true;
					}
					float num;
					if (!flag2)
					{
						num = 35f;
					}
					else
					{
						Vessel vessel2 = weaponManager.slavedTarget.vessel;
						val = default;
						Vector3 fireTransform2 = val;
						val = default;
						num = vessel2.GetRadius(fireTransform2, val);
					}
					targetRadius = num;
					Vector3 val2;
					if (!(weaponManager.slavedPosition != Vector3.zero))
					{
						TargetSignatureData targetData;
						TargetSignatureData targetSignatureData2 = (targetData = weaponManager.vesselRadarData.lockedTargetData.targetData);
						ModuleRadar lockedByRadar2;
						val2 = targetSignatureData2.predictedPositionWithChaffFactor((lockedByRadar2 = targetData.lockedByRadar).radarChaffClutterFactor, lockedByRadar2._radarChaffNotchVFac, lockedByRadar2._radarChaffNotchRFac);
					}
					else
					{
						val2 = weaponManager.slavedPosition;
					}
					targetPosition = val2;
					targetVelocity = (flag2 ? weaponManager.slavedTarget.vessel.rb_velocity : (weaponManager.vesselRadarData.lockedTargetData.targetData.velocity - BDKrakensbane.FrameVelocityV3f));
					targetAcceleration = (flag2 ? weaponManager.slavedAcceleration : weaponManager.vesselRadarData.lockedTargetData.targetData.acceleration);
					if (flag2)
					{
						targetIsLandedOrSplashed = weaponManager.slavedTarget.vessel.LandedOrSplashed;
					}
					else
					{
						targetIsLandedOrSplashed = false;
					}
					targetAcquired = true;
					targetAcquisitionType = TargetAcquisitionType.Slaved;
					if (BDArmorySettings.DEBUG_WEAPONS)
					{
						Debug.Log((object)string.Format("[BDArmory.ModuleWeapon - {0} had no lock for {1}; isVessel? {2}; slaving to primary lock on {3}", shortName, ((Object)(object)visualTargetVessel != (Object)null) ? visualTargetVessel.vesselName : "'unknown'", flag2, flag2 ? weaponManager.slavedTarget.Name() : weaponManager.vesselRadarData.lockedTargetData.Name()));
					}
					return;
				}
			}
			if ((Object)(object)weaponManager.mainTGP != (Object)null && ModuleTargetingCamera.windowIsOpen && weaponManager.mainTGP.slaveTurrets && weaponManager.slavedPosition != Vector3.zero)
			{
				bool flag3 = (Object)(object)weaponManager.mainTGP.lockedVessel != (Object)null;
				slaved = true;
				float num2;
				if (!flag3)
				{
					num2 = 35f;
				}
				else
				{
					Vessel lockedVessel = weaponManager.mainTGP.lockedVessel;
					val = default;
					Vector3 fireTransform3 = val;
					val = default;
					num2 = lockedVessel.GetRadius(fireTransform3, val);
				}
				targetRadius = num2;
				targetPosition = weaponManager.slavedPosition;
				targetVelocity = -BDKrakensbane.FrameVelocityV3f;
				targetAcceleration = Vector3.zero;
				if (flag3)
				{
					targetIsLandedOrSplashed = weaponManager.mainTGP.lockedVessel.LandedOrSplashed;
				}
				else
				{
					targetIsLandedOrSplashed = false;
				}
				targetAcquired = true;
				targetAcquisitionType = TargetAcquisitionType.Slaved;
				if (BDArmorySettings.DEBUG_WEAPONS)
				{
					Debug.Log((object)("[BDArmory.ModuleWeapon - " + shortName + " is tracking target " + (flag3 ? weaponManager.mainTGP.lockedVessel.vesselName : "null target") + " via tgtCamera"));
				}
				return;
			}
			if (aiControlled && Object.op_Implicit((Object)(object)visualTargetVessel) && targetInVisualRange)
			{
				if ((Object)(object)visualTargetPart == (Object)null || (Object)(object)visualTargetPart.vessel != (Object)(object)visualTargetVessel)
				{
					TargetInfo component = ((Component)visualTargetVessel).gameObject.GetComponent<TargetInfo>();
					if ((Object)(object)component == (Object)null)
					{
						if (BDArmorySettings.DEBUG_WEAPONS)
						{
							Debug.Log((object)("[BDArmory.ModuleWeapon]: Targeted vessel " + (((Object)(object)visualTargetVessel != (Object)null) ? visualTargetVessel.vesselName : "'unknown'") + " has no TargetInfo."));
						}
						return;
					}
					List<Part> list = new List<Part>();
					if (targetCOM)
					{
						targetPosition = visualTargetVessel.CoM;
						visualTargetPart = null;
						targetRadius = visualTargetVessel.GetRadius(fireTransforms[0].forward, component.bounds);
					}
					else
					{
						if (targetCockpits)
						{
							for (int j = 0; j < component.targetCommandList.Count; j++)
							{
								if (!list.Contains(component.targetCommandList[j]))
								{
									list.Add(component.targetCommandList[j]);
								}
							}
						}
						if (targetEngines)
						{
							for (int k = 0; k < component.targetEngineList.Count; k++)
							{
								if (!list.Contains(component.targetEngineList[k]))
								{
									list.Add(component.targetEngineList[k]);
								}
							}
						}
						if (targetWeapons)
						{
							for (int l = 0; l < component.targetWeaponList.Count; l++)
							{
								if (!list.Contains(component.targetWeaponList[l]))
								{
									list.Add(component.targetWeaponList[l]);
								}
							}
						}
						if (targetMass)
						{
							for (int m = 0; m < component.targetMassList.Count; m++)
							{
								if (!list.Contains(component.targetMassList[m]))
								{
									list.Add(component.targetMassList[m]);
								}
							}
						}
						if (targetRandom && (Object)(object)component.Vessel != (Object)null)
						{
							for (int n = 0; (float)n < Mathf.Min((float)component.Vessel.Parts.Count, weaponManager.multiTargetNum); n++)
							{
								int index = (int)Random.Range(0f, Mathf.Min((float)component.Vessel.Parts.Count, weaponManager.multiTargetNum));
								if (!list.Contains(component.Vessel.Parts[index]))
								{
									list.Add(component.Vessel.Parts[index]);
								}
							}
						}
						if (!targetCOM && !targetCockpits && !targetEngines && !targetWeapons && !targetMass)
						{
							for (int num3 = 0; num3 < component.targetMassList.Count; num3++)
							{
								if (!list.Contains(component.targetMassList[num3]))
								{
									list.Add(component.targetMassList[num3]);
								}
							}
						}
						list = list.OrderBy((Part w) => w.mass).ToList();
						list.Reverse();
						if (Object.op_Implicit((Object)(object)turret) && (yawRange > 0f || maxPitch > minPitch))
						{
							targetID = (int)Random.Range(0f, Mathf.Min((float)list.Count, weaponManager.multiTargetNum));
						}
						else
						{
							targetID = 0;
						}
						if (list.Count == 0)
						{
							if (BDArmorySettings.DEBUG_WEAPONS)
							{
								Debug.Log((object)("[BDArmory.ModuleWeapon]: Targeted vessel " + visualTargetVessel.vesselName + " has no targetable parts."));
							}
							targetPosition = visualTargetVessel.CoM;
							targetRadius = visualTargetVessel.GetRadius(fireTransforms[0].forward, component.bounds);
						}
						else
						{
							visualTargetPart = list[targetID];
							targetPosition = ((Component)visualTargetPart).transform.position;
							targetRadius = 3f;
						}
					}
				}
				else if (targetCOM)
				{
					targetPosition = visualTargetVessel.CoM;
					visualTargetPart = null;
					Vessel vessel3 = visualTargetVessel;
					val = default;
					Vector3 fireTransform4 = val;
					val = default;
					targetRadius = vessel3.GetRadius(fireTransform4, val, average: true);
				}
				else
				{
					targetPosition = ((Component)visualTargetPart).transform.position;
					targetRadius = 5f;
				}
				targetVelocity = visualTargetVessel.rb_velocity;
				targetAcceleration = Vector3d.op_Implicit(visualTargetVessel.acceleration);
				targetIsLandedOrSplashed = visualTargetVessel.LandedOrSplashed;
				targetAcquired = true;
				targetAcquisitionType = TargetAcquisitionType.Visual;
				return;
			}
			if (BDArmorySetup.Instance.showingWindowGPS && weaponManager.designatedGPSCoords != Vector3d.zero && !aiControlled)
			{
				GPSTarget = true;
				targetPosition = Vector3d.op_Implicit(weaponManager.designatedGPSInfo.worldPos);
				targetRadius = 35f;
				targetVelocity = -BDKrakensbane.FrameVelocityV3f;
				targetAcceleration = Vector3d.op_Implicit(Vector3d.zero);
				targetIsLandedOrSplashed = true;
				targetAcquired = true;
				targetAcquisitionType = TargetAcquisitionType.GPS;
				return;
			}
			if (((PartModule)this).vessel.isActiveVessel && (autoProxyTrackRange > 0f || MouseAimFlight.IsMouseAimActive))
			{
				if (++aptrTicker < 20)
				{
					if (flag)
					{
						targetAcquired = true;
						atprAcquired = true;
					}
				}
				else
				{
					aptrTicker = 0;
					Vessel val3 = null;
					float num4 = autoProxyTrackRange * autoProxyTrackRange;
					if (MouseAimFlight.IsMouseAimActive)
					{
						num4 = Mathf.Max(num4, maxEffectiveDistance * maxEffectiveDistance);
					}
					using (List<Vessel>.Enumerator enumerator = BDATargetManager.LoadedVessels.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							if ((Object)(object)enumerator.Current == (Object)null || !enumerator.Current.loaded || VesselModuleRegistry.IgnoredVesselTypes.Contains(enumerator.Current.vesselType) || !enumerator.Current.IsControllable || (Object)(object)enumerator.Current == (Object)(object)((PartModule)this).vessel)
							{
								continue;
							}
							MissileFire wM = enumerator.Current.ActiveController().WM;
							if ((Object)(object)wM != (Object)null && wM.Team == weaponManager.Team)
							{
								continue;
							}
							Vector3 val4 = enumerator.Current.CoM - ((Component)((PartModule)this).part).transform.position;
							bool flag4 = Object.op_Implicit((Object)(object)turret) && turret.TargetInRange(enumerator.Current.CoM, maxEffectiveDistance, 20f);
							if (flag4 || Vector3.Dot(val4, fireTransforms[0].forward) > 0f)
							{
								val = enumerator.Current.CoM - ((Component)((PartModule)this).part).transform.position;
								float sqrMagnitude = val.sqrMagnitude;
								if (!(sqrMagnitude > num4) && (flag4 || VectorUtils.Angle(Vector3d.op_Implicit(val4), Vector3d.op_Implicit(fireTransforms[0].forward)) < 20f))
								{
									val3 = enumerator.Current;
									num4 = sqrMagnitude;
								}
							}
						}
					}
					if ((Object)(object)val3 != (Object)null)
					{
						targetAcquired = true;
						atprAcquired = true;
						Vessel vessel4 = val3;
						val = default;
						Vector3 fireTransform5 = val;
						val = default;
						targetRadius = vessel4.GetRadius(fireTransform5, val, average: true);
						targetPosition = val3.CoM;
						targetVelocity = val3.rb_velocity;
						targetAcceleration = Vector3d.op_Implicit(val3.acceleration);
						targetIsLandedOrSplashed = val3.LandedOrSplashed;
						atprTargetPosition = targetPosition;
					}
				}
				if (targetAcquired)
				{
					targetPosition = atprTargetPosition;
					targetAcquisitionType = TargetAcquisitionType.AutoProxy;
					return;
				}
			}
		}
		if (!targetAcquired)
		{
			targetVelocity = Vector3.zero;
			targetAcceleration = Vector3.zero;
			targetIsLandedOrSplashed = false;
		}
	}

	private bool TrackIncomingProjectile()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_033e: Unknown result type (might be due to invalid IL or missing references)
		targetAcquired = false;
		atprAcquired = false;
		slaved = false;
		radarTarget = false;
		GPSTarget = false;
		lastTargetAcquisitionType = targetAcquisitionType;
		closestTarget = Vector3.zero;
		MissileFire weaponManager = WeaponManager;
		if (!Object.op_Implicit((Object)(object)weaponManager) || Time.time - staleGoodTargetTime > Mathf.Max(roundsPerMinute / 60f, weaponManager.targetScanInterval))
		{
			targetAcquisitionType = TargetAcquisitionType.None;
		}
		if (Object.op_Implicit((Object)(object)weaponManager) && weaponState == WeaponStates.Enabled)
		{
			if ((Object)(object)tgtShell != (Object)null || (Object)(object)tgtRocket != (Object)null || (Object)(object)visualTargetPart != (Object)null)
			{
				visualTargetVessel = null;
				if ((Object)(object)tgtShell != (Object)null)
				{
					targetVelocity = tgtShell.currentVelocity - BDKrakensbane.FrameVelocityV3f;
					targetPosition = tgtShell.previousPosition;
					targetRadius = 0.25f;
				}
				if ((Object)(object)tgtRocket != (Object)null)
				{
					targetVelocity = tgtRocket.currentVelocity - BDKrakensbane.FrameVelocityV3f;
					targetPosition = tgtRocket.currentPosition;
					targetRadius = 0.25f;
				}
				if ((Object)(object)visualTargetPart != (Object)null)
				{
					targetVelocity = visualTargetPart.vessel.rb_velocity;
					targetPosition = ((Component)visualTargetPart).transform.position;
					visualTargetVessel = visualTargetPart.vessel;
					TargetInfo targetInfo = (((Object)(object)visualTargetVessel != (Object)null) ? ((Component)visualTargetVessel).gameObject.GetComponent<TargetInfo>() : null);
					targetRadius = (((Object)(object)targetInfo != (Object)null) ? visualTargetVessel.GetRadius(fireTransforms[0].forward, targetInfo.bounds) : 0f);
				}
				if ((Object)(object)visualTargetPart != (Object)null && (Object)(object)visualTargetPart.vessel != (Object)null)
				{
					targetAcceleration = Vector3d.op_Implicit(visualTargetPart.vessel.acceleration);
					targetIsLandedOrSplashed = visualTargetPart.vessel.LandedOrSplashed;
				}
				else
				{
					targetAcceleration = Vector3.zero;
					targetIsLandedOrSplashed = false;
				}
				targetAcquired = true;
				targetAcquisitionType = TargetAcquisitionType.Visual;
				if (weaponManager.slavingTurrets && Object.op_Implicit((Object)(object)turret))
				{
					slaved = false;
				}
				if (BDArmorySettings.DEBUG_APS && BDArmorySettings.DEBUG_WEAPONS)
				{
					string[] array = new string[6] { "[BDArmory.ModuleWeapon] tgtVelocity: ", null, null, null, null, null };
					Vector3 val = tgtVelocity;
					array[1] = ((object)val/*cast due to constrained. prefix*/).ToString();
					array[2] = "; tgtPosition: ";
					val = targetPosition;
					array[3] = ((object)val/*cast due to constrained. prefix*/).ToString();
					array[4] = "; tgtAccel: ";
					val = targetAcceleration;
					array[5] = ((object)val/*cast due to constrained. prefix*/).ToString();
					Debug.Log((object)string.Concat(array));
					Debug.Log((object)string.Format("[BDArmory.ModuleWeapon - {0}] Lead Offset: {1}, FinalAimTgt: {2}, tgt CosAngle {3}, wpn CosAngle {4}, Wpn Autofire: {5}", ((Object)(object)((PartModule)this).vessel != (Object)null) ? ((PartModule)this).vessel.GetName() : "null", fixedLeadOffset, finalAimTarget, targetCosAngle, targetAdjustedMaxCosAngle, autoFire));
				}
				return true;
			}
			if (Object.op_Implicit((Object)(object)turret) && (Object)(object)visualTargetVessel == (Object)null)
			{
				turret.ReturnTurret();
			}
			for (int i = 0; i < customTurret.Count; i++)
			{
				if (!((Object)(object)customTurret[i] == (Object)null) && !((Object)(object)((PartModule)customTurret[i]).vessel != (Object)(object)((PartModule)this).vessel) && !customTurret[i].isLocked)
				{
					customTurret[i].ReturnTurret();
				}
			}
		}
		return false;
	}

	private IEnumerator KillIncomingProjectile(PooledBullet shell, PooledRocket rocket)
	{
		if (!((Object)(object)shell != (Object)null) && !((Object)(object)rocket != (Object)null))
		{
			yield break;
		}
		delayTime = -1f;
		if ((double)baseDeviation > 0.05 && (eWeaponType == WeaponTypes.Ballistic || (eWeaponType == WeaponTypes.Laser && pulseLaser)) && Random.Range(0f, targetDistance - Mathf.Cos(baseDeviation) * targetDistance) > 1f)
		{
			yield break;
		}
		float HERatio = 1f - Mathf.Clamp(shell.tntMass / shell.bulletMass, 0f, 0.95f);
		ModuleWeapon moduleWeapon = this;
		float num;
		Vector3 direction;
		if (eWeaponType != WeaponTypes.Ballistic)
		{
			if (eWeaponType != WeaponTypes.Rocket)
			{
				num = -1f;
			}
			else
			{
				float num2 = targetDistance;
				float num3 = targetDistance / predictedFlightTime;
				direction = targetVelocity - ((PartModule)this).part.rb.velocity;
				num = num2 / (num3 + direction.magnitude);
			}
		}
		else
		{
			float num4 = targetDistance;
			float num5 = bulletVelocity;
			direction = targetVelocity - ((PartModule)this).part.rb.velocity;
			num = num4 / (num5 + direction.magnitude);
		}
		moduleWeapon.delayTime = num;
		if (delayTime < 0f)
		{
			delayTime = (((Object)(object)rocket != (Object)null) ? 0.5f : (shell.bulletMass * (HERatio / 2f)));
			delayTime /= LaserDamage(laserDamage, tanAngle, aperture, targetDistance, ((PartModule)this).part.rb.position, targetPosition) / 100f;
			if (delayTime < TimeWarp.fixedDeltaTime)
			{
				delayTime = 0f;
			}
		}
		yield return (object)new WaitForSeconds(delayTime);
		bool flag = false;
		bool flag2 = false;
		if ((Object)(object)shell != (Object)null)
		{
			if (shell.tntMass > 0f)
			{
				if (tntMass > 0f || eWeaponType == WeaponTypes.Laser)
				{
					if (penetrationDepth * 1.3f > shell.caliber / 2f * HERatio)
					{
						flag = true;
					}
					else
					{
						flag2 = true;
					}
				}
				else if (tgtShell.caliber <= caliber * 2f)
				{
					flag = true;
				}
				else
				{
					flag2 = true;
				}
			}
			else if (eWeaponType == WeaponTypes.Laser)
			{
				shell.KillBullet();
				tgtShell = null;
				if (BDArmorySettings.DEBUG_APS)
				{
					Debug.Log((object)("[BDArmory.ModuleWeapon] " + ((PartModule)this).part.partInfo.name + " on " + ((PartModule)this).vessel.vesselName + " Vaporized Incoming Projectile!"));
				}
			}
			else if (tntMass > 0f)
			{
				if (penetrationDepth * 1.3f > shell.caliber / 2f && Mathf.Clamp(tntMass / shell.bulletMass, 0f, 0.95f) > 0.05f)
				{
					flag = true;
				}
				else
				{
					flag2 = true;
				}
			}
			else
			{
				flag2 = true;
			}
		}
		else
		{
			if (rocket.tntMass > 0f)
			{
				rocket.hasDetonated = true;
				Vector3 position = ((Component)rocket).transform.position;
				float tntMassEquivalent = rocket.tntMass;
				string text = rocket.explModelPath;
				string soundPath = rocket.explSoundPath;
				float num6 = rocket.caliber;
				string sourceVesselName = rocket.sourceVesselName;
				direction = default;
				ExplosionFx.CreateExplosion(position, tntMassEquivalent, text, soundPath, ExplosionSourceType.Rocket, num6, null, sourceVesselName, null, null, direction, -1f, isfx: false, rocket.rocketMass * 1000f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, null, 1f, -1f, rocket.currentVelocity);
			}
			((Component)rocket).gameObject.SetActive(false);
			tgtRocket = null;
		}
		if (flag)
		{
			shell.hasDetonated = true;
			Vector3 position2 = ((Component)shell).transform.position;
			float tntMassEquivalent2 = shell.tntMass;
			string text2 = shell.explModelPath;
			string soundPath2 = shell.explSoundPath;
			float num7 = shell.caliber;
			string sourceVesselName2 = shell.sourceVesselName;
			direction = default;
			ExplosionFx.CreateExplosion(position2, tntMassEquivalent2, text2, soundPath2, ExplosionSourceType.Bullet, num7, null, sourceVesselName2, null, null, direction, -1f, isfx: false, shell.bulletMass, -1f, 1f, ExplosionFx.WarheadTypes.Standard, null, 1f, -1f, shell.currentVelocity);
			shell.KillBullet();
			tgtShell = null;
			if (BDArmorySettings.DEBUG_APS)
			{
				Debug.Log((object)("[BDArmory.ModuleWeapon] " + ((PartModule)this).part.partInfo.name + " on " + ((PartModule)this).vessel.vesselName + " Detonated Incoming Projectile!"));
			}
		}
		if (flag2)
		{
			shell.bulletMass -= bulletMass;
			shell.currentVelocity = VectorUtils.GaussianDirectionDeviation(shell.currentVelocity, shell.bulletMass * shell.currentVelocity.magnitude / (bulletMass * bulletVelocity));
			if (BDArmorySettings.DEBUG_APS)
			{
				Debug.Log((object)("[BDArmory.ModuleWeapon] " + ((PartModule)this).part.partInfo.name + " on " + ((PartModule)this).vessel.vesselName + " Deflected Incoming Projectile!"));
			}
		}
	}

	private void SmoothTargetKinematics(Vector3 position, Vector3 velocity, Vector3 acceleration, bool landedOrSplashed, bool reset = false)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		float num = (float)FlightGlobals.currentMainBody.GetAltitude(Vector3d.op_Implicit(position));
		if (num < 12f && num > -10f)
		{
			acceleration = acceleration.ProjectOnPlanePreNormalized(VectorUtils.GetUpDirection(position));
		}
		float value = Vector3.Distance(position, ((Component)((PartModule)this).part).transform.position);
		float num2 = Mathf.Max(1f - BDAMath.Sqrt(value) / (landedOrSplashed ? 256f : 512f), 0.1f);
		float newAlpha = num2 * num2;
		if (!reset)
		{
			targetVelocitySmoothing.Update(velocity + BDKrakensbane.FrameVelocityV3f, num2);
			targetVelocity = targetVelocitySmoothing.Value - BDKrakensbane.FrameVelocityV3f;
			targetAccelerationSmoothing.Update(acceleration, newAlpha);
			targetAcceleration = targetAccelerationSmoothing.Value;
			partVelocitySmoothing.Update(((PartModule)this).part.rb.velocity + BDKrakensbane.FrameVelocityV3f, num2);
			smoothedPartVelocity = partVelocitySmoothing.Value - BDKrakensbane.FrameVelocityV3f;
			partAccelerationSmoothing.Update(Vector3d.op_Implicit(((PartModule)this).part.vessel.acceleration_immediate));
			smoothedPartAcceleration = partAccelerationSmoothing.Value;
		}
		else
		{
			targetVelocitySmoothing.Reset(velocity + BDKrakensbane.FrameVelocityV3f);
			targetVelocity = velocity;
			targetAccelerationSmoothing.Reset(acceleration);
			targetAcceleration = acceleration;
			partVelocitySmoothing.Reset(((PartModule)this).part.rb.velocity + BDKrakensbane.FrameVelocityV3f);
			smoothedPartVelocity = ((PartModule)this).part.rb.velocity;
			partAccelerationSmoothing.Reset(Vector3d.op_Implicit(((PartModule)this).part.vessel.acceleration_immediate));
			smoothedPartAcceleration = partAccelerationSmoothing.Value;
			lastTimeToCPA = -1f;
		}
	}

	private void UpdateGUIWeaponState()
	{
		guiStatusString = weaponState.ToString();
	}

	public float DeployIfBlocking()
	{
		if (!hasDeployAnim || !TrackedReference.op_Implicit((TrackedReference)(object)deployState))
		{
			turret.SetDeployFlag(yawEnabled: true, pitchEnabled: true);
			return 0f;
		}
		if (hasReloadAnim && isReloading)
		{
			return reloadState.length - reloadState.time;
		}
		if (deployState.enabled && deployState.speed > 0f)
		{
			return deployState.length - deployState.time;
		}
		StopShutdownStartupRoutines();
		startupRoutine = ((MonoBehaviour)this).StartCoroutine(StartupRoutine(calledByReload: true));
		return deployState.length;
	}

	private IEnumerator StartupRoutine(bool calledByReload = false, bool secondaryFiring = false)
	{
		if (hasReloadAnim && isReloading)
		{
			yield return new WaitWhileFixed(() => reloadState.normalizedTime < 1f);
		}
		if (!calledByReload)
		{
			weaponState = WeaponStates.PoweringUp;
			UpdateGUIWeaponState();
		}
		if (hasDeployAnim && TrackedReference.op_Implicit((TrackedReference)(object)deployState))
		{
			deployState.enabled = true;
			deployState.speed = 1f;
			yield return new WaitWhileFixed(() => deployState.normalizedTime < 1f);
			deployState.normalizedTime = 1f;
			deployState.speed = 0f;
			deployState.enabled = false;
		}
		if (!calledByReload)
		{
			if (!secondaryFiring)
			{
				weaponState = WeaponStates.Enabled;
			}
			else
			{
				weaponState = WeaponStates.EnabledForSecondaryFiring;
			}
		}
		if (Object.op_Implicit((Object)(object)turret))
		{
			turret.SetDeployFlag(yawEnabled: true, pitchEnabled: true);
		}
		UpdateGUIWeaponState();
		UpdateOffsetWeapon();
		BDArmorySetup.Instance.UpdateCursorState();
		if (isAPS && (ammoCount > 0.0 || BDArmorySettings.INFINITE_AMMO))
		{
			aiControlled = true;
			targetPosition = fireTransforms[0].forward * engageRangeMax;
		}
	}

	private IEnumerator ShutdownRoutine(bool calledByReload = false)
	{
		if (BurstFire && RoundsRemaining > 0 && RoundsRemaining < RoundsPerMag)
		{
			yield return new WaitWhileFixed(() => RoundsRemaining < RoundsPerMag);
			ReloadWeapon();
		}
		if (hasReloadAnim && isReloading)
		{
			yield return new WaitWhileFixed(() => reloadState.normalizedTime < 1f);
		}
		if (!calledByReload)
		{
			weaponState = WeaponStates.PoweringDown;
			UpdateGUIWeaponState();
		}
		else
		{
			guiStatusString = "Reloading";
		}
		BDArmorySetup.Instance.UpdateCursorState();
		if (Object.op_Implicit((Object)(object)turret))
		{
			yield return new WaitForSecondsFixed(0.2f);
			yield return new WaitWhileFixed(() => !turret.ReturnTurret());
		}
		if (customTurret.Count > 0)
		{
			yield return new WaitForSecondsFixed(0.2f);
			int i;
			for (i = 0; i < customTurret.Count; i++)
			{
				if (!((Object)(object)customTurret[i] == (Object)null) && !((Object)(object)((PartModule)customTurret[i]).vessel != (Object)(object)((PartModule)this).vessel) && !customTurret[i].isLocked)
				{
					yield return new WaitWhileFixed(() => !customTurret[i].ReturnTurret());
				}
			}
		}
		if (hasCharged && hasChargeAnimation && postFireChargeAnim)
		{
			yield return chargeRoutine = ((MonoBehaviour)this).StartCoroutine(ChargeRoutine(discharge: true));
		}
		if (hasDeployAnim && (TrackedReference)(object)deployState != (TrackedReference)null)
		{
			if (Object.op_Implicit((Object)(object)turret))
			{
				turret.SetDeployFlag(yawEnabled: false, pitchEnabled: false);
			}
			deployState.enabled = true;
			deployState.speed = -1f;
			yield return new WaitWhileFixed(() => deployState.normalizedTime > 0f);
			deployState.normalizedTime = 0f;
			deployState.speed = 0f;
			deployState.enabled = false;
		}
		if (!calledByReload)
		{
			weaponState = WeaponStates.Disabled;
			UpdateGUIWeaponState();
		}
	}

	private IEnumerator ReloadRoutine()
	{
		guiStatusString = "Reloading";
		hasCharged = false;
		float num = 60f / roundsPerMinute * TimeWarp.CurrentRate;
		float netReloadTime = ReloadTime - num - ((postFireChargeAnim && ChargeTime > 0f) ? ChargeTime : 0f);
		if (hasFireAnimation)
		{
			yield return new WaitForSecondsFixed(Mathf.Min(num, fireState[0].length / fireAnimSpeed));
		}
		for (int i = 0; i < fireState.Length; i++)
		{
			fireState[i].normalizedTime = 1f;
			fireState[i].speed = 0f;
			fireState[i].enabled = false;
		}
		if (hasChargeAnimation && postFireChargeAnim)
		{
			chargeRoutine = ((MonoBehaviour)this).StartCoroutine(ChargeRoutine(discharge: true));
			yield return new WaitWhileFixed(() => chargeState.normalizedTime > 0f);
		}
		if (!oneShotSound)
		{
			audioSource.Stop();
		}
		if (!string.IsNullOrEmpty(reloadAudioPath))
		{
			audioSource2.Stop();
			audioSource2.PlayOneShot(reloadAudioClip);
		}
		reloadState.normalizedTime = 0f;
		reloadState.enabled = true;
		reloadState.speed = reloadState.length / netReloadTime;
		yield return new WaitWhileFixed(() => reloadState.normalizedTime < 1f);
		reloadState.normalizedTime = 1f;
		reloadState.speed = 0f;
		reloadState.enabled = false;
		UpdateGUIWeaponState();
	}

	private IEnumerator ChargeRoutine(bool discharge = false)
	{
		isCharging = true;
		guiStatusString = "Charging";
		if (discharge)
		{
			if (hasChargeHoldAnimation)
			{
				chargeHoldState.enabled = false;
			}
			if (hasChargeAnimation)
			{
				chargeState.enabled = false;
			}
			hasCharged = false;
		}
		if (!string.IsNullOrEmpty(chargeSoundPath) && !discharge)
		{
			audioSource.Stop();
			audioSource.PlayOneShot(chargeSound);
		}
		if (hasChargeAnimation)
		{
			chargeState.normalizedTime = (discharge ? 1 : 0);
			chargeState.enabled = true;
			chargeState.speed = chargeState.length / ChargeTime * (float)((!discharge) ? 1 : (-1));
			yield return new WaitWhileFixed(() => (!discharge) ? (chargeState.normalizedTime < 1f) : (chargeState.normalizedTime > 0f));
			chargeState.normalizedTime = ((!discharge) ? 1 : 0);
			chargeState.speed = 0f;
			chargeState.enabled = false;
		}
		else
		{
			yield return new WaitForSecondsFixed(ChargeTime);
		}
		UpdateGUIWeaponState();
		isCharging = false;
		if (discharge)
		{
			yield break;
		}
		if (!ChargeEachShot)
		{
			hasCharged = true;
		}
		switch (eWeaponType)
		{
		case WeaponTypes.Laser:
			if (FireLaser())
			{
				if (!conicAoE)
				{
					for (int num = 0; num < laserRenderers.Length; num++)
					{
						((Renderer)laserRenderers[num]).enabled = true;
					}
				}
				else if (beamCone != null)
				{
					for (int num2 = 0; num2 < beamCone.Length; num2++)
					{
						beamCone[num2].SetActive(true);
					}
				}
			}
			else
			{
				if ((pulseLaser || BurstFire) && (pulseLaser || !BurstFire || RoundsRemaining < RoundsPerMag) && (!pulseLaser || !(timeSinceFired > beamDuration)))
				{
					break;
				}
				if (!conicAoE)
				{
					for (int num3 = 0; num3 < laserRenderers.Length; num3++)
					{
						((Renderer)laserRenderers[num3]).enabled = false;
					}
				}
				else if (beamCone != null)
				{
					for (int num4 = 0; num4 < beamCone.Length; num4++)
					{
						beamCone[num4].SetActive(false);
					}
				}
			}
			break;
		case WeaponTypes.Ballistic:
			Fire();
			break;
		case WeaponTypes.Rocket:
			FireRocket();
			break;
		}
	}

	private IEnumerator StandbyRoutine()
	{
		yield return StartupRoutine(calledByReload: true);
		weaponState = WeaponStates.Standby;
		UpdateGUIWeaponState();
		BDArmorySetup.Instance.UpdateCursorState();
	}

	private void StopShutdownStartupRoutines()
	{
		if (shutdownRoutine != null)
		{
			((MonoBehaviour)this).StopCoroutine(shutdownRoutine);
			shutdownRoutine = null;
		}
		if (startupRoutine != null)
		{
			((MonoBehaviour)this).StopCoroutine(startupRoutine);
			startupRoutine = null;
		}
		if (standbyRoutine != null)
		{
			((MonoBehaviour)this).StopCoroutine(standbyRoutine);
			standbyRoutine = null;
		}
	}

	private void ParseBulletDragType()
	{
		bulletDragTypeName = bulletDragTypeName.ToLower();
		switch (bulletDragTypeName)
		{
		case "none":
			bulletDragType = PooledBullet.BulletDragTypes.None;
			break;
		case "numericalintegration":
			bulletDragType = PooledBullet.BulletDragTypes.NumericalIntegration;
			break;
		case "analyticestimate":
			bulletDragType = PooledBullet.BulletDragTypes.AnalyticEstimate;
			break;
		default:
			bulletDragType = PooledBullet.BulletDragTypes.AnalyticEstimate;
			break;
		}
	}

	private void ParseAPSType(string type)
	{
		type = type.ToLower();
		switch (type)
		{
		case "ballistic":
			eAPSType = APSTypes.Ballistic;
			break;
		case "missile":
			eAPSType = APSTypes.Missile;
			break;
		case "omni":
			eAPSType = APSTypes.Omni;
			break;
		default:
			eAPSType = APSTypes.None;
			break;
		}
	}

	public void SetupBulletPool()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected Obj, but got Unknown
		if (!((Object)(object)bulletPool != (Object)null))
		{
			GameObject val = new GameObject("Bullet");
			val.AddComponent<PooledBullet>();
			val.SetActive(false);
			bulletPool = ObjectPool.CreateObjectPool(val, 100, canGrow: true, destroyOnLoad: true);
		}
	}

	private void SetupShellPool()
	{
		GameObject model = GameDatabase.Instance.GetModel("BDArmory/Models/shell/model");
		model.SetActive(false);
		model.AddComponent<ShellCasing>();
		shellPool = ObjectPool.CreateObjectPool(model, 50, canGrow: true, destroyOnLoad: true);
	}

	public void SetupRocketPool(string name, string modelpath)
	{
		if (!rocketPool.ContainsKey(name) || (Object)(object)rocketPool[name] == (Object)null)
		{
			GameObject model = GameDatabase.Instance.GetModel(modelpath);
			if ((Object)(object)model == (Object)null)
			{
				Debug.LogError((object)("[BDArmory.ModuleWeapon]: model '" + modelpath + "' not found. Expect exceptions if trying to use this rocket."));
				return;
			}
			model.SetActive(false);
			model.AddComponent<PooledRocket>();
			rocketPool[name] = ObjectPool.CreateObjectPool(model, 10, canGrow: true, destroyOnLoad: true);
		}
	}

	public void SetupAmmo(BaseField field, object obj)
	{
		SetupAmmo(field, obj, updateSymmetric: true);
	}

	public void SetupAmmo(BaseField field, object obj, bool updateSymmetric)
	{
		if (useCustomBelt && customAmmoBelt.Count > 0)
		{
			currentType = customAmmoBelt[AmmoIntervalCounter].ToString();
			currentTypeIndex = customAmmoBeltIndexes[AmmoIntervalCounter];
		}
		else
		{
			ammoList = BDAcTools.ParseNames(bulletType);
			if (ammoTypeIndex >= ammoList.Count)
			{
				Debug.LogWarning((object)$"[BDArmory.ModuleWeapon]: AmmoTypeNum {AmmoTypeNum} is not valid for {WeaponName}. Resetting to 1.");
				AmmoTypeNum = 1f;
				currentTypeIndex = 0;
			}
			currentType = ammoList[ammoTypeIndex].ToString();
			currentTypeIndex = ammoTypeIndex;
		}
		ParseAmmoStats();
		if (!updateSymmetric)
		{
			return;
		}
		foreach (Part symmetryCounterpart in ((PartModule)this).part.symmetryCounterparts)
		{
			if (symmetryCounterpart != null)
			{
				ModuleWeapon component = ((Component)symmetryCounterpart).GetComponent<ModuleWeapon>();
				component.SetupAmmo((field != null) ? ((BaseFieldList<BaseField, KSPField>)(object)((PartModule)component).Fields)[((BaseField<KSPField>)(object)field).name] : null, obj, updateSymmetric: false);
			}
		}
	}

	public void ParseAmmoStats()
	{
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		penetrationDepth = 0f;
		if (eWeaponType == WeaponTypes.Ballistic)
		{
			bulletInfo = bulletInfoList[currentTypeIndex];
			guiAmmoTypeString = "";
			maxDeviation = baseDeviation;
			caliber = bulletInfo.caliber;
			bulletVelocity = bulletInfo.bulletVelocity;
			bulletMass = bulletInfo.bulletMass;
			ProjectileCount = bulletInfo.projectileCount;
			projectileColorC = bulletInfo.projectileColorC;
			startColorC = bulletInfo.startColorC;
			eFuzeType = bulletInfo.eFuzeType;
			tntMass = bulletInfo.tntMass;
			beehive = bulletInfo.beehive;
			Impulse = bulletInfo.impulse;
			massAdjustment = bulletInfo.massMod;
			if (!tracerOverrideWidth)
			{
				tracerStartWidth = caliber / 300f;
				tracerEndWidth = caliber / 750f;
				nonTracerWidth = caliber / 500f;
			}
			SelectedAmmoType = ammoList[currentTypeIndex];
			if (!useCustomBelt)
			{
				baseBulletVelocity = bulletVelocity;
				if (bulletInfo.projectileCount > 1)
				{
					guiAmmoTypeString = StringUtils.Localize("#LOC_BDArmory_Ammo_Shot") + " ";
					AccAdjust(null, null);
				}
				if ((double)bulletInfo.apBulletMod >= 1.1 || bulletInfo.sabot)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_AP") + " ";
				}
				else if ((double)bulletInfo.apBulletMod < 1.1 && bulletInfo.apBulletMod > 0.8f)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_SAP") + " ";
				}
				if (bulletInfo.nuclear)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Nuclear") + " ";
				}
				if (bulletInfo.tntMass > 0f && !bulletInfo.nuclear)
				{
					if (eFuzeType == PooledBullet.BulletFuzeTypes.Timed || eFuzeType == PooledBullet.BulletFuzeTypes.Proximity || eFuzeType == PooledBullet.BulletFuzeTypes.Flak)
					{
						guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Flak") + " ";
					}
					else if (bulletInfo.eHEType == PooledBullet.PooledBulletTypes.Shaped)
					{
						if (bulletInfo.projectileCount > 1)
						{
							guiAmmoTypeString = StringUtils.Localize("#LOC_BDArmory_Ammo_Shot") + " " + StringUtils.Localize("#LOC_BDArmory_Ammo_Shaped") + " ";
						}
						else
						{
							guiAmmoTypeString = StringUtils.Localize("#LOC_BDArmory_Ammo_Shaped") + " ";
						}
					}
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Explosive") + " ";
				}
				if (bulletInfo.incendiary)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Incendiary") + " ";
				}
				if (bulletInfo.EMP && !bulletInfo.nuclear)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_EMP") + " ";
				}
				if (bulletInfo.beehive)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Beehive") + " ";
				}
				if (bulletInfo.tntMass <= 0f && (double)bulletInfo.apBulletMod <= 0.8)
				{
					guiAmmoTypeString += StringUtils.Localize("#LOC_BDArmory_Ammo_Slug");
				}
			}
			else
			{
				guiAmmoTypeString = StringUtils.Localize("#LOC_BDArmory_Ammo_Multiple");
				if (baseBulletVelocity < 0f)
				{
					baseBulletVelocity = bulletInfoList[customAmmoBeltIndexes[0]].bulletVelocity;
				}
			}
			electroLaser = bulletInfo.EMP;
			penetrationDepth = ProjectileUtils.CalculatePenetration(caliber, bulletVelocity, bulletMass, bulletInfo.apBulletMod, 940f, 9.4776186E-07f, bulletInfo.sabot ? 0.94703114f : 0.65606064f, bulletInfo.sabot ? 1.5557578f : 1.2019093f, bulletInfo.sabot ? 2.7537155f : 1.7779193f, bulletInfo.sabot);
		}
		if (eWeaponType == WeaponTypes.Rocket)
		{
			rocketInfo = RocketInfo.rockets[currentType];
			guiAmmoTypeString = "";
			rocketMass = rocketInfo.rocketMass;
			caliber = rocketInfo.caliber;
			thrust = rocketInfo.thrust;
			thrustTime = rocketInfo.thrustTime;
			ProjectileCount = rocketInfo.projectileCount;
			rocketModelPath = rocketInfo.rocketModelPath;
			SelectedAmmoType = rocketInfo.name;
			beehive = rocketInfo.beehive;
			tntMass = rocketInfo.tntMass;
			Impulse = rocketInfo.force;
			massAdjustment = rocketInfo.massMod;
			if (rocketInfo.projectileCount > 1)
			{
				guiAmmoTypeString = StringUtils.Localize("#LOC_BDArmory_Ammo_Shot") + " ";
			}
			if (rocketInfo.nuclear)
			{
				guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Nuclear") + " ";
			}
			else if (rocketInfo.explosive)
			{
				if (rocketInfo.flak)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Flak") + " ";
					eFuzeType = PooledBullet.BulletFuzeTypes.Flak;
				}
				else if (rocketInfo.shaped)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Shaped") + " ";
				}
				if (rocketInfo.EMP || rocketInfo.choker || rocketInfo.impulse)
				{
					if (rocketInfo.EMP)
					{
						guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_EMP") + " ";
					}
					if (rocketInfo.choker)
					{
						guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Choker") + " ";
					}
					if (rocketInfo.impulse)
					{
						guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Impulse") + " ";
					}
				}
				else
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_HE") + " ";
				}
				if (rocketInfo.incendiary)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Incendiary") + " ";
				}
				if (rocketInfo.gravitic)
				{
					guiAmmoTypeString = guiAmmoTypeString + StringUtils.Localize("#LOC_BDArmory_Ammo_Gravitic") + " ";
				}
			}
			else
			{
				guiAmmoTypeString += StringUtils.Localize("#LOC_BDArmory_Ammo_Kinetic");
			}
			if (rocketInfo.flak)
			{
				proximityDetonation = true;
			}
			else
			{
				proximityDetonation = false;
			}
			graviticWeapon = rocketInfo.gravitic;
			impulseWeapon = rocketInfo.impulse;
			electroLaser = rocketInfo.EMP;
			choker = rocketInfo.choker;
			incendiary = rocketInfo.incendiary;
			SetupRocketPool(currentType, rocketModelPath);
			penetrationDepth = ProjectileUtils.CalculatePenetration(caliber, thrust / rocketMass * thrustTime, rocketMass, 0.75f, 940f, 9.4776186E-07f, 0.94703114f, 1.5557578f, 2.7537155f, sabot: true);
		}
		PAWRefresh();
		SetInitialDetonationDistance();
	}

	protected void SetInitialDetonationDistance()
	{
		if (detonationRange == -1f)
		{
			if (eWeaponType == WeaponTypes.Ballistic && bulletInfo.tntMass > 0f && (eFuzeType == PooledBullet.BulletFuzeTypes.Proximity || eFuzeType == PooledBullet.BulletFuzeTypes.Flak))
			{
				blastRadius = BlastPhysicsUtils.CalculateBlastRange(bulletInfo.tntMass);
				detonationRange = (beehive ? 100f : (blastRadius * 0.666f));
			}
			else if (eWeaponType == WeaponTypes.Rocket && rocketInfo.tntMass > 0f)
			{
				blastRadius = BlastPhysicsUtils.CalculateBlastRange(rocketInfo.tntMass);
				detonationRange = (beehive ? 100f : (blastRadius * 0.666f));
			}
		}
		if (BDArmorySettings.DEBUG_WEAPONS)
		{
			Debug.Log((object)("[BDArmory.ModuleWeapon]: DetonationDistance = : " + detonationRange));
		}
	}

	public override string GetInfo()
	{
		ammoList = BDAcTools.ParseNames(bulletType);
		if (BulletInfo.bullets == null || RocketInfo.rockets == null)
		{
			Debug.LogError((object)"[BDArmory.ModuleWeapon]: BDArmory hasn't loaded properly.\n  This is typically a symptom of having installed BDArmory (or other mods) incorrectly.\n  Check the 'AssemblyLoader' section at the start of the KSP.log for duplicate, missing or misplaced mod dlls or other errors/exceptions.");
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(Environment.NewLine);
		stringBuilder.AppendLine("Weapon Type: " + weaponType);
		if (weaponType == "laser")
		{
			if (secondaryAmmoPerShot == 0f)
			{
				secondaryAmmoPerShot = ECPerShot;
			}
			if (electroLaser)
			{
				if (pulseLaser)
				{
					stringBuilder.AppendLine($"Electrolaser EMP damage: {laserDamage}/shot");
				}
				else
				{
					stringBuilder.AppendLine($"Electrolaser EMP damage: {laserDamage}/s");
				}
				stringBuilder.AppendLine(string.Format("{0} required: {1}/s", electricResource ? "Power" : secondaryAmmoName, secondaryAmmoPerShot * (pulseLaser ? (roundsPerMinute / 60f) : 50f)));
			}
			else
			{
				stringBuilder.AppendLine($"Laser damage: {laserDamage}");
				if (LaserGrowTime > 0f)
				{
					stringBuilder.AppendLine($"-Laser takes: {LaserGrowTime} seconds to reach max power");
					stringBuilder.AppendLine($"-Maximum output: {laserMaxDamage} damage");
				}
				if (secondaryAmmoPerShot > 0f || ECPerShot > 0f)
				{
					if (pulseLaser)
					{
						stringBuilder.AppendLine($"{secondaryAmmoName} required per shot: {secondaryAmmoPerShot}");
					}
					else
					{
						stringBuilder.AppendLine($"{secondaryAmmoName}: {secondaryAmmoPerShot}/s");
					}
				}
				if (requestResourceAmount > 0f)
				{
					if (pulseLaser)
					{
						stringBuilder.AppendLine($"{ammoName} required per shot: {requestResourceAmount}");
					}
					else
					{
						stringBuilder.AppendLine($"{ammoName}: {requestResourceAmount}/s");
					}
				}
			}
			if (conicAoE)
			{
				stringBuilder.AppendLine("Conic beam weapon");
				stringBuilder.AppendLine($"- Beam FOV: {beamFOV} deg.");
				stringBuilder.AppendLine($"- Will not hit friendlies in AoE: {!friendlyFire}");
			}
			if (pulseLaser)
			{
				stringBuilder.AppendLine($"Rounds Per Minute: {roundsPerMinute * (float)(fireTransforms?.Length ?? 1)}");
				if (SpoolUpTime > 0f)
				{
					stringBuilder.AppendLine($"Weapon requires {SpoolUpTime} seconds to come to max RPM");
				}
				stringBuilder.AppendLine($"Shot Deviation: {Mathf.Tan((float)Math.PI / 180f * maxDeviation) * 1000f * 0.6425f * 2f:F2} mrad, 80% hit");
				if (HEpulses)
				{
					stringBuilder.AppendLine("Blast:");
					stringBuilder.AppendLine($"- tnt mass:  {Math.Round(laserDamage / 10000f, 2)} kg");
					stringBuilder.AppendLine($"- radius:  {Math.Round(BlastPhysicsUtils.CalculateBlastRange(laserDamage / 10000f), 2)} m");
				}
			}
		}
		else
		{
			stringBuilder.AppendLine($"Rounds Per Minute: {roundsPerMinute * (float)(fireTransforms?.Length ?? 1)}");
			if (SpoolUpTime > 0f)
			{
				stringBuilder.AppendLine($"Weapon requires {SpoolUpTime} second" + ((SpoolUpTime > 1f) ? "s" : "") + " to come to max RPM");
			}
			stringBuilder.AppendLine();
			stringBuilder.AppendLine("Ammunition: " + ammoName);
			if (secondaryAmmoPerShot > 0f || ECPerShot > 0f)
			{
				if (secondaryAmmoPerShot == 0f)
				{
					secondaryAmmoPerShot = ECPerShot;
				}
				stringBuilder.AppendLine($"{secondaryAmmoName} required per shot: {secondaryAmmoPerShot}");
			}
			stringBuilder.AppendLine($"Max Range: {maxEffectiveDistance} m");
			if (minSafeDistance > 0f)
			{
				stringBuilder.AppendLine($"Min Range: {minSafeDistance} m");
			}
			if (weaponType == "ballistic")
			{
				stringBuilder.AppendLine($"Shot Deviation: {Mathf.Tan((float)Math.PI / 180f * maxDeviation) * 1000f * 0.6425f * 2f:F2} mrad, 80% hit");
				for (int i = 0; i < ammoList.Count; i++)
				{
					BulletInfo bulletInfo = BulletInfo.bullets[ammoList[i].ToString()];
					if (bulletInfo == null)
					{
						Debug.LogError((object)("[BDArmory.ModuleWeapon]: The requested bullet type (" + ammoList[i].ToString() + ") does not exist."));
						stringBuilder.AppendLine("Bullet type: " + ammoList[i] + " - MISSING");
						stringBuilder.AppendLine("");
						continue;
					}
					stringBuilder.AppendLine("");
					stringBuilder.AppendLine("Bullet type: " + (string.IsNullOrEmpty(bulletInfo.DisplayName) ? bulletInfo.name : bulletInfo.DisplayName));
					stringBuilder.AppendLine($"Bullet mass: {Math.Round(bulletInfo.bulletMass, 2)} kg");
					stringBuilder.AppendLine($"Muzzle velocity: {Math.Round(bulletInfo.bulletVelocity, 2)} m/s");
					if (bulletInfo.projectileCount > 1)
					{
						stringBuilder.AppendLine("Cannister Round");
						stringBuilder.AppendLine($" - Submunition count: {bulletInfo.projectileCount}");
					}
					float num = ProjectileUtils.CalculatePenetration(bulletInfo.caliber, bulletInfo.bulletVelocity, bulletInfo.bulletMass, bulletInfo.apBulletMod, 940f, 9.4776186E-07f, bulletInfo.sabot ? 0.94703114f : 0.65606064f, bulletInfo.sabot ? 1.5557578f : 1.2019093f, bulletInfo.sabot ? 2.7537155f : 1.7779193f, bulletInfo.sabot);
					stringBuilder.AppendLine($"Estimated Penetration: {num:F2} mm");
					if (bulletInfo.tntMass > 0f && !bulletInfo.nuclear)
					{
						stringBuilder.AppendLine("Blast:");
						stringBuilder.AppendLine($"- tnt mass:  {Math.Round(bulletInfo.tntMass, 3)} kg");
						StringBuilder stringBuilder2 = stringBuilder;
						stringBuilder2.AppendLine("- fuze type: " + bulletInfo.eFuzeType switch
						{
							PooledBullet.BulletFuzeTypes.None => "None", 
							PooledBullet.BulletFuzeTypes.Impact => "Impact", 
							PooledBullet.BulletFuzeTypes.Timed => "Timed", 
							PooledBullet.BulletFuzeTypes.Proximity => "Proximity", 
							PooledBullet.BulletFuzeTypes.Flak => "Flak", 
							PooledBullet.BulletFuzeTypes.Delay => "Delayed", 
							PooledBullet.BulletFuzeTypes.Penetrating => "Penetrating", 
							_ => "Unknown", 
						});
						if (bulletInfo.eFuzeType == PooledBullet.BulletFuzeTypes.Penetrating)
						{
							stringBuilder.AppendLine($"- Min thickness to arm fuze: {((bulletInfo.fuzeSensitivity > 0f) ? bulletInfo.fuzeSensitivity : (num * 0.666f)):F2} mm");
						}
						if (bulletInfo.eFuzeType == PooledBullet.BulletFuzeTypes.Penetrating || bulletInfo.eFuzeType == PooledBullet.BulletFuzeTypes.Delay)
						{
							stringBuilder.AppendLine($"- Fuze delay: {1000f * ((bulletInfo.fuzeDelay > 0f) ? bulletInfo.fuzeDelay : (1f / 30f)):F2} ms");
						}
						stringBuilder.AppendLine($"- radius:  {Math.Round(BlastPhysicsUtils.CalculateBlastRange(bulletInfo.tntMass), 2)} m");
						if (bulletInfo.eFuzeType == PooledBullet.BulletFuzeTypes.Timed || bulletInfo.eFuzeType == PooledBullet.BulletFuzeTypes.Proximity || bulletInfo.eFuzeType == PooledBullet.BulletFuzeTypes.Flak)
						{
							stringBuilder.AppendLine("Air detonation: True");
							stringBuilder.AppendLine($"- auto timing: {bulletInfo.eFuzeType != PooledBullet.BulletFuzeTypes.Proximity}");
							stringBuilder.AppendLine($"- max range: {maxTargetingRange} m");
						}
						else
						{
							stringBuilder.AppendLine("Air detonation: False");
						}
						if (bulletInfo.eHEType == PooledBullet.PooledBulletTypes.Shaped)
						{
							stringBuilder.AppendLine($"Shaped Charge Penetration: {ProjectileUtils.CalculatePenetration((bulletInfo.caliber > 0f) ? (bulletInfo.caliber * 0.05f) : 6f, 5000f, bulletInfo.tntMass * 0.0555f, bulletInfo.apBulletMod):F2} mm");
						}
					}
					if (bulletInfo.nuclear)
					{
						stringBuilder.AppendLine("Nuclear Shell:");
						stringBuilder.AppendLine($"- yield:  {Math.Round(bulletInfo.tntMass, 3)} kT");
						if (bulletInfo.EMP)
						{
							stringBuilder.AppendLine("- generates EMP");
						}
					}
					if (bulletInfo.EMP && !bulletInfo.nuclear)
					{
						stringBuilder.AppendLine("BlueScreen:");
						stringBuilder.AppendLine($"- EMP buildup per hit:{bulletInfo.caliber * Mathf.Clamp(bulletInfo.bulletMass - bulletInfo.tntMass, 0.1f, 100f)}");
					}
					if (bulletInfo.impulse != 0f)
					{
						stringBuilder.AppendLine("Concussive:");
						stringBuilder.AppendLine($"- Impulse to target:{bulletInfo.impulse}");
					}
					if (bulletInfo.massMod != 0f)
					{
						stringBuilder.AppendLine("Gravitic:");
						stringBuilder.AppendLine($"- weight added per hit:{bulletInfo.massMod * 1000f} kg");
					}
					if (bulletInfo.incendiary)
					{
						stringBuilder.AppendLine("Incendiary");
					}
					if (bulletInfo.beehive)
					{
						stringBuilder.AppendLine("Beehive Shell:");
						string[] array = bulletInfo.subMunitionType.Split(';');
						string name = array[0];
						if (array.Length < 2 || !int.TryParse(array[1], out var result))
						{
							result = 1;
						}
						BulletInfo bulletInfo2 = BulletInfo.bullets[name];
						stringBuilder.AppendLine($"- deploys {result}x {(string.IsNullOrEmpty(bulletInfo2.DisplayName) ? bulletInfo2.name : bulletInfo2.DisplayName)}");
					}
					if (bulletInfo.guidanceDPS > 0f)
					{
						stringBuilder.AppendLine("Guidance:");
						stringBuilder.AppendLine($"- Guidance Rate: {Math.Round(bulletInfo.guidanceDPS, 3)} deg/s");
						if (bulletInfo.guidanceRange > 0f)
						{
							stringBuilder.AppendLine($"- Guidance Range: {Math.Round(bulletInfo.guidanceRange)} m");
						}
						else
						{
							stringBuilder.AppendLine("- Guidance Range: Unlimited");
						}
					}
				}
			}
			if (weaponType == "rocket")
			{
				for (int j = 0; j < ammoList.Count; j++)
				{
					RocketInfo rocketInfo = RocketInfo.rockets[ammoList[j].ToString()];
					if (rocketInfo == null)
					{
						Debug.LogError((object)("[BDArmory.ModuleWeapon]: The requested rocket type (" + ammoList[j].ToString() + ") does not exist."));
						stringBuilder.AppendLine("Rocket type: " + ammoList[j] + " - MISSING");
						stringBuilder.AppendLine("");
						continue;
					}
					stringBuilder.AppendLine("Rocket type: " + (string.IsNullOrEmpty(rocketInfo.DisplayName) ? rocketInfo.name : rocketInfo.DisplayName));
					stringBuilder.AppendLine($"Rocket mass: {Math.Round(rocketInfo.rocketMass * 1000f, 2)} kg");
					stringBuilder.AppendLine($"Acceleration: {rocketInfo.thrust / rocketInfo.rocketMass}m/s2");
					if (rocketInfo.explosive && !rocketInfo.nuclear)
					{
						stringBuilder.AppendLine("Blast:");
						stringBuilder.AppendLine($"- tnt mass:  {Math.Round(rocketInfo.tntMass, 3)} kg");
						stringBuilder.AppendLine($"- radius:  {Math.Round(BlastPhysicsUtils.CalculateBlastRange(rocketInfo.tntMass), 2)} m");
						stringBuilder.AppendLine($"Proximity Fuzed: {rocketInfo.flak}");
						if (rocketInfo.shaped)
						{
							stringBuilder.AppendLine($"Estimated Penetration: {ProjectileUtils.CalculatePenetration((rocketInfo.caliber > 0f) ? (rocketInfo.caliber * 0.05f) : 6f, 5000f, rocketInfo.tntMass * 0.0555f, rocketInfo.apMod):F2} mm");
						}
					}
					if (rocketInfo.nuclear)
					{
						stringBuilder.AppendLine("Nuclear Rocket:");
						stringBuilder.AppendLine($"- yield:  {Math.Round(rocketInfo.tntMass, 3)} kT");
						if (rocketInfo.EMP)
						{
							stringBuilder.AppendLine("- generates EMP");
						}
					}
					stringBuilder.AppendLine("");
					if (rocketInfo.projectileCount > 1)
					{
						stringBuilder.AppendLine("Cluster Rocket");
						stringBuilder.AppendLine($" - Submunition count: {rocketInfo.projectileCount}");
					}
					if (!impulseWeapon && !graviticWeapon && !choker && !electroLaser && !incendiary)
					{
						continue;
					}
					stringBuilder.AppendLine("Special Weapon:");
					if (impulseWeapon)
					{
						stringBuilder.AppendLine("Concussion warhead:");
						stringBuilder.AppendLine($"- Impulse to target:{Impulse}");
					}
					if (graviticWeapon)
					{
						stringBuilder.AppendLine("Gravitic warhead:");
						stringBuilder.AppendLine($"- Mass added per part hit:{massAdjustment * 1000f} kg");
					}
					if (electroLaser && !rocketInfo.nuclear)
					{
						stringBuilder.AppendLine("EMP warhead:");
						stringBuilder.AppendLine("- can temporarily shut down targets");
					}
					if (choker)
					{
						stringBuilder.AppendLine("Atmospheric Deprivation Warhead:");
						stringBuilder.AppendLine("- Will temporarily knock out air intakes");
					}
					if (incendiary)
					{
						stringBuilder.AppendLine("Incendiary:");
						stringBuilder.AppendLine("- Covers targets in inferno gel");
					}
					if (rocketInfo.beehive)
					{
						stringBuilder.AppendLine("Cluster Rocket:");
						string[] array2 = rocketInfo.subMunitionType.Split(';');
						string text = array2[0];
						if (array2.Length < 2 || !int.TryParse(array2[1], out var result2))
						{
							result2 = 1;
						}
						if (BulletInfo.bulletNames.Contains(text))
						{
							BulletInfo bulletInfo3 = BulletInfo.bullets[text];
							stringBuilder.AppendLine($"- deploys {result2}x {(string.IsNullOrEmpty(bulletInfo3.DisplayName) ? bulletInfo3.name : bulletInfo3.DisplayName)}");
						}
						else if (RocketInfo.rocketNames.Contains(text))
						{
							RocketInfo rocketInfo2 = RocketInfo.rockets[text];
							stringBuilder.AppendLine($"- deploys {result2}x {(string.IsNullOrEmpty(rocketInfo2.DisplayName) ? rocketInfo2.name : rocketInfo2.DisplayName)}");
						}
					}
				}
				if (externalAmmo)
				{
					stringBuilder.AppendLine("Uses External Ammo");
				}
			}
		}
		stringBuilder.AppendLine("");
		if (BurstFire)
		{
			stringBuilder.AppendLine("Burst Fire Weapon");
			stringBuilder.AppendLine($" - Rounds Per Burst: {RoundsPerMag}");
		}
		if (!BeltFed && !BurstFire)
		{
			stringBuilder.AppendLine(" Reloadable");
			stringBuilder.AppendLine($" - Shots before Reload: {RoundsPerMag}");
			stringBuilder.AppendLine($" - Reload Time: {ReloadTime}");
		}
		if (crewserved)
		{
			stringBuilder.AppendLine("Crew-served Weapon - Requires onboard Kerbal");
		}
		if (isAPS)
		{
			stringBuilder.AppendLine("Autonomous Point Defense Weapon");
			stringBuilder.AppendLine(" - Interception type: " + APSType);
			if (dualModeAPS)
			{
				stringBuilder.AppendLine(" - Dual purpose; can be used offensively");
			}
		}
		return stringBuilder.ToString();
	}

	public ModuleWeapon()
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
	}
}
