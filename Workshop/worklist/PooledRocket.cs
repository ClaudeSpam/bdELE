using System;
using System.Collections.Generic;
using System.Linq;
using BDArmory.Armor;
using BDArmory.Competition;
using BDArmory.Damage;
using BDArmory.Extensions;
using BDArmory.FX;
using BDArmory.Settings;
using BDArmory.UI;
using BDArmory.Utils;
using BDArmory.Weapons;
using BDArmory.Weapons.Missiles;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace BDArmory.Bullets;

public class PooledRocket : MonoBehaviour
{
	public RocketInfo rocket;

	public Transform spawnTransform;

	public Vessel sourceVessel;

	public Part sourceWeapon;

	public string sourceVesselName;

	public string team;

	public string rocketName;

	public float rocketMass;

	public float caliber;

	public float apMod;

	public float thrust;

	private Vector3 thrustVector;

	private Vector3 dragVector;

	public float thrustTime;

	public bool shaped;

	public float timeToDetonation;

	private float armingTime;

	public bool flak;

	public bool detonateAtMinimumDistance;

	public bool concussion;

	public bool gravitic;

	public bool EMP;

	public bool choker;

	public bool thief;

	public float massMod;

	public float impulse;

	public bool incendiary;

	public float detonationRange;

	public float tntMass;

	public bool beehive;

	public string subMunitionType;

	private bool explosive = true;

	public float bulletDmgMult = 1f;

	public float dmgMult = 1f;

	public float blastRadius;

	public float randomThrustDeviation = 0.05f;

	public float massScalar = 0.012f;

	private float HERatio = 0.1f;

	public string explModelPath;

	public string explSoundPath;

	public bool nuclear;

	public string flashModelPath;

	public string shockModelPath;

	public string blastModelPath;

	public string plumeModelPath;

	public string debrisModelPath;

	public string blastSoundPath;

	public string rocketSoundPath;

	private float startTime;

	public float lifeTime;

	private Vector3 _currentPosition;

	private Vector3 startPosition;

	private bool startUnderwater;

	private Ray RocketRay;

	private float impactVelocity;

	public Vector3 currentVelocity = Vector3.zero;

	private Vector3 currentAcceleration;

	public bool hasPenetrated;

	public bool hasDetonated;

	public int penTicker;

	private Part CurrentPart;

	private const int layerMask = 67272705;

	private float distanceFromStart;

	public bool isAPSprojectile;

	public bool isSubProjectile;

	public PooledRocket tgtRocket;

	public PooledBullet tgtShell;

	private Rigidbody rb;

	public Rigidbody parentRB;

	private KSPParticleEmitter[] pEmitters;

	private BDAGaplessParticleEmitter[] gpEmitters;

	private float randThrustSeed;

	public AudioSource audioSource;

	private static RaycastHit[] hits = new RaycastHit[10];

	private static Collider[] detonateOverlapSphereColliders = new Collider[10];

	private static List<RaycastHit> allHits;

	private static Collider[] overlapSphereColliders;

	public Vector3 currentPosition
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return _currentPosition;
		}
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			_currentPosition = value;
			((Component)this).transform.position = value;
		}
	}

	private void Awake()
	{
		if (allHits == null)
		{
			allHits = new List<RaycastHit>();
		}
		if (overlapSphereColliders == null)
		{
			overlapSphereColliders = new Collider[1000];
		}
	}

	private void OnEnable()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0400: Expected Obj, but got Unknown
		BDArmorySetup.numberOfParticleEmitters++;
		currentPosition = ((Component)this).transform.position;
		ApplyKrakensbane(reverse: true);
		hasDetonated = false;
		rb = GameObjectExtension.AddOrGetComponent<Rigidbody>(((Component)this).gameObject);
		pEmitters = ((Component)this).gameObject.GetComponentsInChildren<KSPParticleEmitter>();
		using (IEnumerator<KSPParticleEmitter> enumerator = pEmitters.AsEnumerable().GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				if (!((Object)(object)enumerator.Current == (Object)null))
				{
					if (FlightGlobals.getStaticPressure(Vector3d.op_Implicit(currentPosition)) == 0.0 && enumerator.Current.useWorldSpace)
					{
						enumerator.Current.emit = false;
					}
					else if (enumerator.Current.useWorldSpace)
					{
						BDAGaplessParticleEmitter bDAGaplessParticleEmitter = ((Component)enumerator.Current).gameObject.AddComponent<BDAGaplessParticleEmitter>();
						bDAGaplessParticleEmitter.rb = rb;
						bDAGaplessParticleEmitter.emit = true;
					}
					else
					{
						enumerator.Current.emit = true;
						EffectBehaviour.AddParticleEmitter(enumerator.Current);
					}
				}
			}
		}
		gpEmitters = ((Component)this).gameObject.GetComponentsInChildren<BDAGaplessParticleEmitter>();
		startPosition = currentPosition;
		((Component)this).transform.rotation = ((Component)this).transform.parent.rotation;
		startTime = Time.time;
		armingTime = (isSubProjectile ? 0f : BDAMath.Sqrt(4f * blastRadius * rocketMass / thrust));
		if (FlightGlobals.currentMainBody.ocean && FlightGlobals.getAltitudeAtPos(currentPosition) < 0f)
		{
			startUnderwater = true;
		}
		else
		{
			startUnderwater = false;
		}
		massScalar = 0.012f / rocketMass;
		rb.mass = rocketMass;
		rb.isKinematic = false;
		rb.useGravity = false;
		rb.velocity = (Object.op_Implicit((Object)(object)parentRB) ? parentRB.velocity : Vector3.zero);
		currentVelocity = rb.velocity + BDKrakensbane.FrameVelocityV3f;
		((Component)this).transform.parent = null;
		randThrustSeed = Random.Range(0f, 100f);
		thrustVector = new Vector3(0f, 0f, thrust);
		dragVector = default;
		SetupAudio();
		if (Object.op_Implicit((Object)(object)sourceVessel))
		{
			sourceVesselName = sourceVessel.GetName();
			BDACompetitionMode.Instance.Scores.RegisterRocketFired(sourceVesselName);
		}
		else
		{
			sourceVesselName = null;
		}
		if (tntMass <= 0f)
		{
			explosive = false;
		}
		if (explosive)
		{
			HERatio = Mathf.Clamp(tntMass / ((rocketMass * 1000f < tntMass) ? (tntMass * 1.25f) : (rocketMass * 1000f)), 0.01f, 0.95f);
		}
		else
		{
			HERatio = 0f;
		}
		if (caliber >= (float)BDArmorySettings.APS_THRESHOLD)
		{
			BDATargetManager.FiredRockets.Add(this);
		}
		if (nuclear)
		{
			BDModuleNuke bDModuleNuke = sourceWeapon.FindModuleImplementing<BDModuleNuke>();
			if ((Object)(object)bDModuleNuke == (Object)null)
			{
				flashModelPath = BDModuleNuke.defaultflashModelPath;
				shockModelPath = BDModuleNuke.defaultShockModelPath;
				blastModelPath = BDModuleNuke.defaultBlastModelPath;
				plumeModelPath = BDModuleNuke.defaultPlumeModelPath;
				debrisModelPath = BDModuleNuke.defaultDebrisModelPath;
				blastSoundPath = BDModuleNuke.defaultBlastSoundPath;
			}
			else
			{
				flashModelPath = bDModuleNuke.flashModelPath;
				shockModelPath = bDModuleNuke.shockModelPath;
				blastModelPath = bDModuleNuke.blastModelPath;
				plumeModelPath = bDModuleNuke.plumeModelPath;
				debrisModelPath = bDModuleNuke.debrisModelPath;
				blastSoundPath = bDModuleNuke.blastSoundPath;
			}
		}
		TimingManager.FixedUpdateAdd((TimingStage)8, (UpdateAction)BetterLateThanNever);
	}

	private void OnDisable()
	{
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected Obj, but got Unknown
		BDArmorySetup.OnVolumeChange -= UpdateVolume;
		BDArmorySetup.numberOfParticleEmitters--;
		BDAGaplessParticleEmitter[] array = gpEmitters;
		foreach (BDAGaplessParticleEmitter bDAGaplessParticleEmitter in array)
		{
			if ((Object)(object)bDAGaplessParticleEmitter != (Object)null)
			{
				bDAGaplessParticleEmitter.emit = false;
			}
		}
		KSPParticleEmitter[] array2 = pEmitters;
		foreach (KSPParticleEmitter val in array2)
		{
			if ((Object)(object)val != (Object)null)
			{
				val.emit = false;
				EffectBehaviour.RemoveParticleEmitter(val);
			}
		}
		sourceVessel = null;
		sourceVesselName = null;
		spawnTransform = null;
		CurrentPart = null;
		if (caliber >= (float)BDArmorySettings.APS_THRESHOLD)
		{
			BDATargetManager.FiredRockets.Remove(this);
		}
		isAPSprojectile = false;
		tgtRocket = null;
		tgtShell = null;
		rb.isKinematic = true;
		TimingManager.FixedUpdateRemove((TimingStage)8, (UpdateAction)BetterLateThanNever);
	}

	private void FixedUpdate()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_021d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		if (!((Component)this).gameObject.activeInHierarchy)
		{
			return;
		}
		currentPosition = ((Component)this).transform.position;
		distanceFromStart = Vector3.Distance(currentPosition, startPosition);
		if (Object.op_Implicit((Object)(object)rb) && !rb.isKinematic)
		{
			UpdateKinematics();
			float num = Mathf.Clamp01(2.5f * (float)FlightGlobals.getAtmDensity(FlightGlobals.getStaticPressure(Vector3d.op_Implicit(currentPosition)), FlightGlobals.getExternalTemperature(), FlightGlobals.currentMainBody));
			if (num > 0f)
			{
				float num2 = num * 0.5f * 0.012f * currentVelocity.sqrMagnitude * TimeWarp.fixedDeltaTime;
				((Component)this).transform.rotation = Quaternion.RotateTowards(((Component)this).transform.rotation, Quaternion.LookRotation(currentVelocity, ((Component)this).transform.up), num2);
			}
		}
		if (Time.time - startTime > thrustTime)
		{
			using (IEnumerator<KSPParticleEmitter> enumerator = pEmitters.AsEnumerable().GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					if (!((Object)(object)enumerator.Current == (Object)null))
					{
						enumerator.Current.emit = false;
					}
				}
			}
			using (IEnumerator<BDAGaplessParticleEmitter> enumerator2 = gpEmitters.AsEnumerable().GetEnumerator())
			{
				while (enumerator2.MoveNext())
				{
					if (!((Object)(object)enumerator2.Current == (Object)null))
					{
						enumerator2.Current.emit = false;
					}
				}
			}
			if (Object.op_Implicit((Object)(object)audioSource))
			{
				audioSource.loop = false;
				audioSource.Stop();
			}
		}
		if (ProximityAirDetonation())
		{
			Detonate(currentPosition, missed: false, null, airDetonation: true);
		}
		else
		{
			if (CheckCollisions())
			{
				return;
			}
			if (BDArmorySettings.BULLET_WATER_DRAG)
			{
				if (FlightGlobals.currentMainBody.ocean && FlightGlobals.getAltitudeAtPos(currentPosition) > 0f && startUnderwater)
				{
					startUnderwater = false;
					if (BDArmorySettings.waterHitEffect)
					{
						FXMonger.Splash(currentPosition, caliber);
					}
				}
				if (FlightGlobals.currentMainBody.ocean && FlightGlobals.getAltitudeAtPos(currentPosition) <= 0f && !startUnderwater)
				{
					if (tntMass > 0f)
					{
						Detonate(currentPosition, missed: false);
					}
					if (BDArmorySettings.waterHitEffect)
					{
						FXMonger.Splash(currentPosition, caliber);
					}
				}
			}
			if (Time.time - startTime > lifeTime)
			{
				Detonate(currentPosition, missed: true, null, airDetonation: true);
			}
			else if (beehive && Time.time - startTime >= timeToDetonation - 1f)
			{
				Detonate(currentPosition, missed: false, null, airDetonation: true);
			}
		}
	}

	private void BetterLateThanNever()
	{
		ApplyKrakensbane();
	}

	private void ApplyKrakensbane(bool reverse = false)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		if (BDKrakensbane.IsActive)
		{
			Vector3d floatingOriginOffset = BDKrakensbane.FloatingOriginOffset;
			if (reverse)
			{
				currentPosition = Vector3d.op_Implicit(currentPosition + floatingOriginOffset);
				startPosition = Vector3d.op_Implicit(startPosition + floatingOriginOffset);
			}
			else
			{
				currentPosition = Vector3d.op_Implicit(currentPosition - floatingOriginOffset);
				startPosition = Vector3d.op_Implicit(startPosition - floatingOriginOffset);
			}
		}
	}

	private void UpdateKinematics()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = Vector3.zero;
		if (FlightGlobals.RefFrameIsRotating)
		{
			val = Vector3d.op_Implicit(FlightGlobals.getGeeForceAtPosition(Vector3d.op_Implicit(currentPosition)));
			rb.AddForce(val, (ForceMode)5);
		}
		currentAcceleration = val;
		if (Time.time - startTime <= thrustTime)
		{
			thrustVector.x = randomThrustDeviation * (1f - Mathf.PerlinNoise(4f * Time.time, randThrustSeed) * 2f) / massScalar;
			thrustVector.y = randomThrustDeviation * (1f - Mathf.PerlinNoise(randThrustSeed, 4f * Time.time) * 2f) / massScalar;
			rb.AddRelativeForce(thrustVector);
			currentAcceleration += Quaternion.FromToRotation(Vector3.forward, ((Component)rb).transform.forward) * thrustVector / rb.mass;
		}
		if (BDArmorySettings.BULLET_WATER_DRAG && FlightGlobals.getAltitudeAtPos(currentPosition) < 0f)
		{
			dragVector.z = 0f - 0.5f * currentVelocity.sqrMagnitude * 0.5f * ((float)Math.PI * caliber * caliber * 0.25f / 1000000f);
			rb.AddRelativeForce(dragVector);
			currentAcceleration += Quaternion.FromToRotation(Vector3.forward, ((Component)rb).transform.forward) * dragVector / rb.mass;
		}
		currentVelocity = rb.velocity + BDKrakensbane.FrameVelocityV3f;
	}

	private Vector3 PredictPosition(float duration, Vector3 referenceVelocity = default(Vector3))
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		return AIUtils.PredictPosition(currentPosition, currentVelocity - referenceVelocity, currentAcceleration, duration);
	}

	private bool CheckCollisions()
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		hasPenetrated = true;
		penTicker = 0;
		if (BDArmorySettings.VESSEL_RELATIVE_BULLET_CHECKS)
		{
			allHits.Clear();
			CheckCollisionWithVessels();
			CheckCollisionWithScenery();
			{
				foreach (RaycastHit item in allHits.OrderBy((RaycastHit x) => x.distance))
				{
					if (HitAnalysis(item))
					{
						return true;
					}
				}
				return false;
			}
		}
		return CheckCollision();
	}

	private bool CheckCollision()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		float fixedDeltaTime = TimeWarp.fixedDeltaTime;
		Vector3 referenceVelocity = default;
		Vector3 val = PredictPosition(fixedDeltaTime, referenceVelocity);
		referenceVelocity = currentPosition - val;
		float magnitude = referenceVelocity.magnitude;
		RocketRay = new Ray(currentPosition, val - currentPosition);
		int num = Physics.RaycastNonAlloc(RocketRay, hits, magnitude, 67272705);
		if (num == hits.Length)
		{
			hits = Physics.RaycastAll(RocketRay, magnitude, 67272705);
			num = hits.Length;
		}
		if (num > 0)
		{
			foreach (RaycastHit item in from x in hits.Take(num)
				orderby x.distance
				select x)
			{
				if (HitAnalysis(item))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void CheckCollisionWithVessels()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		List<Vessel> list = new List<Vessel>();
		float overlapSphereRadius = GetOverlapSphereRadius();
		int num = Physics.OverlapSphereNonAlloc(currentPosition, overlapSphereRadius, overlapSphereColliders, 67239937);
		if (num == overlapSphereColliders.Length)
		{
			overlapSphereColliders = Physics.OverlapSphere(currentPosition, overlapSphereRadius, 67239937);
			num = overlapSphereColliders.Length;
		}
		using IEnumerator<Collider> enumerator = overlapSphereColliders.Take(num).GetEnumerator();
		while (enumerator.MoveNext())
		{
			if ((Object)(object)enumerator.Current == (Object)null)
			{
				continue;
			}
			try
			{
				Part componentInParent = ((Component)enumerator.Current).GetComponentInParent<Part>();
				if (!((Object)(object)componentInParent == (Object)null) && !((Object)(object)componentInParent.vessel == (Object)(object)sourceVessel) && !ProjectileUtils.IsIgnoredPart(componentInParent) && (Object)(object)componentInParent.vessel != (Object)null && !list.Contains(componentInParent.vessel))
				{
					list.Add(componentInParent.vessel);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[BDArmory.PooledRocket]: Exception thrown in CheckCollisionWithVessels: " + ex.Message + "\n" + ex.StackTrace));
			}
		}
		foreach (Vessel item in list.OrderBy((Vessel v) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			Vector3 val = v.CoM - currentPosition;
			return val.sqrMagnitude;
		}))
		{
			CheckCollisionWithVessel(item);
		}
	}

	private float GetOverlapSphereRadius()
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		float num = 0f;
		using List<Vessel>.Enumerator enumerator = FlightGlobals.Vessels.GetEnumerator();
		while (enumerator.MoveNext())
		{
			if ((Object)(object)enumerator.Current == (Object)null || !enumerator.Current.loaded)
			{
				continue;
			}
			Vector3 val = enumerator.Current.rb_velocity + BDKrakensbane.FrameVelocityV3f - currentVelocity;
			if (!(Vector3.Dot(val, enumerator.Current.CoM - currentPosition) >= 0f))
			{
				float sqrMagnitude = val.sqrMagnitude;
				if (sqrMagnitude > num)
				{
					num = sqrMagnitude;
				}
			}
		}
		return 100f + TimeWarp.fixedDeltaTime * BDAMath.Sqrt(num);
	}

	private void CheckCollisionWithVessel(Vessel vessel)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = PredictPosition(TimeWarp.fixedDeltaTime, vessel.rb_velocity + BDKrakensbane.FrameVelocityV3f);
		Vector3 val2 = val - currentPosition;
		float magnitude = val2.magnitude;
		RocketRay = new Ray(currentPosition, val - currentPosition);
		int num = Physics.RaycastNonAlloc(RocketRay, hits, magnitude, 67239937);
		if (num == hits.Length)
		{
			hits = Physics.RaycastAll(RocketRay, magnitude, 67239937);
			num = hits.Length;
		}
		if (num <= 0)
		{
			return;
		}
		using IEnumerator<RaycastHit> enumerator = hits.Take(num).AsEnumerable().GetEnumerator();
		while (enumerator.MoveNext())
		{
			RaycastHit current = enumerator.Current;
			Part componentInParent = ((Component)current.collider).gameObject.GetComponentInParent<Part>();
			if (!((Object)(object)componentInParent == (Object)null) && (Object)(object)componentInParent.vessel == (Object)(object)vessel)
			{
				allHits.Add(enumerator.Current);
			}
		}
	}

	private void CheckCollisionWithScenery()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		float fixedDeltaTime = TimeWarp.fixedDeltaTime;
		Vector3 referenceVelocity = default;
		Vector3 val = PredictPosition(fixedDeltaTime, referenceVelocity);
		referenceVelocity = currentPosition - val;
		float magnitude = referenceVelocity.magnitude;
		RocketRay = new Ray(currentPosition, val - currentPosition);
		int num = Physics.RaycastNonAlloc(RocketRay, hits, magnitude, 32768);
		if (num == hits.Length)
		{
			hits = Physics.RaycastAll(RocketRay, magnitude, 32768);
			num = hits.Length;
		}
		allHits.AddRange(hits.Take(num));
	}

	private bool HitAnalysis(RaycastHit hit)
	{
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_066c: Unknown result type (might be due to invalid IL or missing references)
		//IL_067b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0680: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0690: Unknown result type (might be due to invalid IL or missing references)
		//IL_069a: Unknown result type (might be due to invalid IL or missing references)
		//IL_069f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0941: Unknown result type (might be due to invalid IL or missing references)
		//IL_073a: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0801: Unknown result type (might be due to invalid IL or missing references)
		//IL_0807: Unknown result type (might be due to invalid IL or missing references)
		//IL_0811: Unknown result type (might be due to invalid IL or missing references)
		//IL_081b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0820: Unknown result type (might be due to invalid IL or missing references)
		//IL_082c: Unknown result type (might be due to invalid IL or missing references)
		//IL_095c: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ad: Unknown result type (might be due to invalid IL or missing references)
		if (!hasPenetrated || hasDetonated)
		{
			return true;
		}
		KerbalEVA componentUpwards;
		Part componentInParent;
		try
		{
			componentInParent = ((Component)hit.collider).gameObject.GetComponentInParent<Part>();
			componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)hit.collider).gameObject);
		}
		catch (NullReferenceException ex)
		{
			Debug.LogWarning((object)("[BDArmory.PooledRocket]:NullReferenceException for Kinetic Hit: " + ex.Message));
			return false;
		}
		if ((Object)(object)componentInParent != (Object)null)
		{
			if (ProjectileUtils.IsIgnoredPart(componentInParent))
			{
				return false;
			}
			if ((Object)(object)componentInParent == (Object)(object)CurrentPart && ProjectileUtils.IsArmorPart(CurrentPart))
			{
				return false;
			}
		}
		CurrentPart = componentInParent;
		Vector3 directionIn;
		if ((Object)(object)componentUpwards != (Object)null)
		{
			componentInParent = ((PartModule)componentUpwards).part;
			if ((Object)(object)componentInParent.rb != (Object)null)
			{
				directionIn = currentVelocity - (componentInParent.rb.velocity + BDKrakensbane.FrameVelocityV3f);
				impactVelocity = directionIn.magnitude;
			}
			else
			{
				impactVelocity = currentVelocity.magnitude;
			}
			if (dmgMult < 0f)
			{
				componentInParent.AddInstagibDamage();
			}
			else
			{
				ProjectileUtils.ApplyDamage(componentInParent, hit, dmgMult, 1f, caliber, rocketMass * 1000f, impactVelocity, bulletDmgMult, distanceFromStart, explosive, incendiary, hasRichocheted: false, sourceVessel, rocketName, team, ExplosionSourceType.Rocket, firstHit: true, partAlreadyHit: true, cockpitPen: true);
			}
			ResourceUtils.StealResources(componentInParent, sourceVessel, thief);
			Detonate(hit.point, missed: false, componentInParent);
			return true;
		}
		if ((Object)(object)componentInParent != (Object)null && (Object)(object)componentInParent.vessel == (Object)(object)sourceVessel)
		{
			return false;
		}
		Vector3 val = currentVelocity;
		if ((Object)(object)componentInParent != (Object)null && (Object)(object)componentInParent.rb != (Object)null)
		{
			val = currentVelocity - (componentInParent.rb.velocity + BDKrakensbane.FrameVelocityV3f);
		}
		float num = VectorUtils.Angle(Vector3d.op_Implicit(val), Vector3d.op_Implicit(-hit.normal));
		if (ProjectileUtils.CheckGroundHit(componentInParent, hit, caliber))
		{
			if (!BDArmorySettings.PAINTBALL_MODE)
			{
				ProjectileUtils.CheckBuildingHit(hit, rocketMass * 1000f, currentVelocity, bulletDmgMult);
			}
			Detonate(hit.point, missed: false);
			return true;
		}
		impactVelocity = val.magnitude;
		if (gravitic)
		{
			ModuleMassAdjust moduleMassAdjust = componentInParent.FindModuleImplementing<ModuleMassAdjust>();
			if ((Object)(object)moduleMassAdjust == (Object)null)
			{
				moduleMassAdjust = (ModuleMassAdjust)(object)componentInParent.AddModule("ModuleMassAdjust", false);
			}
			moduleMassAdjust.massMod += massMod;
			moduleMassAdjust.duration += BDArmorySettings.WEAPON_FX_DURATION;
		}
		if ((concussion && (Object)(object)componentInParent.rb != (Object)null) || BDArmorySettings.PAINTBALL_MODE)
		{
			if (concussion && (Object)(object)componentInParent.rb != (Object)null)
			{
				componentInParent.rb.AddForceAtPosition(val.normalized * impulse, hit.point, (ForceMode)5);
			}
			BDACompetitionMode.Instance.Scores.RegisterRocketStrike(sourceVesselName, componentInParent.vessel.GetName());
			Detonate(hit.point, missed: false, componentInParent);
			return true;
		}
		float num2 = (float)Math.Cos(Math.PI * (double)num / 180.0);
		float num3 = ProjectileUtils.CalculateThickness(componentInParent, num2);
		float num4 = 0f;
		float num5 = 0f;
		HitpointTracker hitpointTracker = componentInParent.FindModuleImplementing<HitpointTracker>();
		if ((Object)(object)hitpointTracker != (Object)null)
		{
			float ductility = hitpointTracker.Ductility;
			float hardness = hitpointTracker.Hardness;
			float strength = hitpointTracker.Strength;
			float safeUseTemp = hitpointTracker.SafeUseTemp;
			float density = hitpointTracker.Density;
			float num6 = hitpointTracker.vFactor;
			float muParam = hitpointTracker.muParam1;
			float muParam2 = hitpointTracker.muParam2;
			float muParam3 = hitpointTracker.muParam3;
			if (componentInParent.skinTemperature > (double)safeUseTemp)
			{
				num6 *= 1.254902f;
				if (componentInParent.skinTemperature > (double)(safeUseTemp * 1.5f))
				{
					num6 *= 1.7777778f;
				}
			}
			int armorType = (int)hitpointTracker.ArmorTypeNum;
			if (BDArmorySettings.DEBUG_ARMOR)
			{
				Debug.Log((object)("[BDArmory.PooledRocket]: ArmorVars found: Strength : " + strength + "; Ductility: " + ductility + "; Hardness: " + hardness + "; MaxTemp: " + safeUseTemp + "; Density: " + density));
			}
			float bulletEnergy = ProjectileUtils.CalculateProjectileEnergy(rocketMass * 1000f, impactVelocity);
			float num7 = ProjectileUtils.CalculateDeformation(ProjectileUtils.CalculateArmorStrength(caliber, num3, ductility, strength, density, safeUseTemp, componentInParent), bulletEnergy, caliber, impactVelocity, hardness, density, HERatio, 1f, sabot: false);
			num4 = ProjectileUtils.CalculatePenetration(caliber, impactVelocity, rocketMass * 1000f, apMod, strength, num6, muParam, muParam2, muParam3);
			caliber = num7;
			num5 = ProjectileUtils.CalculateArmorPenetration(componentInParent, num4, num3);
			ModuleReactiveArmor moduleReactiveArmor = componentInParent.FindModuleImplementing<ModuleReactiveArmor>();
			if ((Object)(object)moduleReactiveArmor != (Object)null)
			{
				if (num5 > 1f)
				{
					float armorModifier = moduleReactiveArmor.armorModifier;
					if (moduleReactiveArmor.NXRA)
					{
						num3 *= armorModifier;
					}
					else if (caliber >= moduleReactiveArmor.sensitivity && ((Object)((Component)hit.collider).transform).name.Substring(0, 8) == "section_")
					{
						num3 *= armorModifier;
						if (tntMass <= 0f)
						{
							if (int.TryParse(((Object)((Component)hit.collider).transform).name.Substring(8), out var result))
							{
								int sectionDestroyed = result - 1;
								directionIn = default;
								moduleReactiveArmor.UpdateSectionScales(sectionDestroyed, directionInput: false, directionIn);
							}
							else
							{
								Debug.LogWarning((object)("[BDArmory.PooledBullet]: Hit on ERA: " + ((Object)componentInParent).name + " has hit an improperly named section: " + ((Object)((Component)hit.collider).transform).name + ". Please ensure that these are named \"section_[number]\" and that your \"sections\" transform does not have colliders."));
							}
						}
					}
				}
				num5 = ProjectileUtils.CalculateArmorPenetration(componentInParent, num4, num3);
			}
			else
			{
				ProjectileUtils.CalculateArmorDamage(componentInParent, num5, caliber, hardness, ductility, density, impactVelocity, sourceVessel.GetName(), ExplosionSourceType.Rocket, armorType);
			}
		}
		else
		{
			Debug.Log((object)"[BDArmory.PooledRocket]: ArmorVars not found; hitPart null");
		}
		if (num4 > num3)
		{
			currentVelocity *= BDAMath.Sqrt(num3 / num4);
			if (penTicker > 0)
			{
				currentVelocity *= 0.55f;
			}
			rb.velocity = currentVelocity - BDKrakensbane.FrameVelocityV3f;
		}
		if (num5 > 1f)
		{
			hasPenetrated = true;
			bool flag = ProjectileUtils.CalculateBulletStatus(rocketMass * 1000f, caliber);
			if (dmgMult < 0f)
			{
				componentInParent.AddInstagibDamage();
			}
			else
			{
				bool cockpitPen = 16f * impactVelocity * BDAMath.Sqrt(rocketMass / caliber) > Mathf.Max(20f / num2, 1f);
				ProjectileUtils.ApplyDamage(componentInParent, hit, dmgMult, num5, caliber, rocketMass * 1000f, impactVelocity, bulletDmgMult, distanceFromStart, explosive, incendiary, hasRichocheted: false, sourceVessel, rocketName, team, ExplosionSourceType.Rocket, penTicker <= 0, penTicker <= 0, cockpitPen);
				if (!explosive)
				{
					BDACompetitionMode.Instance.Scores.RegisterRocketStrike(sourceVesselName, componentInParent.vessel.GetName());
				}
			}
			ResourceUtils.StealResources(componentInParent, sourceVessel, thief);
			penTicker++;
			if (explosive || !flag)
			{
				currentPosition += currentVelocity * TimeWarp.fixedDeltaTime / 3f;
				Detonate(currentPosition, missed: false, componentInParent);
				return true;
			}
			if (penTicker >= 2)
			{
				Detonate(hit.point, missed: false, componentInParent);
				return true;
			}
			if (currentVelocity.sqrMagnitude <= 10000f && hasPenetrated && Time.time - startTime > thrustTime)
			{
				if (BDArmorySettings.DEBUG_WEAPONS)
				{
					Debug.Log((object)"[BDArmory.PooledRocket]: Rocket ballistic velocity too low, stopping");
				}
				Detonate(hit.point, missed: false, componentInParent);
				return true;
			}
			return false;
		}
		if ((Object)(object)componentInParent.rb != (Object)null && componentInParent.rb.mass > 0f)
		{
			float num8 = impactVelocity * impactVelocity * (1f / hit.distance) * (rocketMass * 1000f) / (componentInParent.vessel.GetTotalMass() * 1000f);
			componentInParent.rb.AddForceAtPosition(val.normalized * num8, hit.point, (ForceMode)5);
			if (BDArmorySettings.DEBUG_WEAPONS)
			{
				Debug.Log((object)("[BDArmory.PooledRocket]: Force Applied " + Math.Round(num8, 2) + "| Vessel mass in kgs=" + componentInParent.vessel.GetTotalMass() * 1000f + "| rocket effective mass =" + rocketMass * 1000f));
			}
		}
		hasPenetrated = false;
		Detonate(hit.point, missed: false, componentInParent);
		return true;
	}

	private bool ProximityAirDetonation()
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_0398: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		if (isAPSprojectile && ((Object)(object)tgtShell != (Object)null || (Object)(object)tgtRocket != (Object)null) && currentPosition.CloserToThan(((Object)(object)tgtShell != (Object)null) ? tgtShell.currentPosition : tgtRocket.currentPosition, detonationRange / 2f))
		{
			if (BDArmorySettings.DEBUG_WEAPONS)
			{
				Debug.Log((object)(("[BDArmory.PooledRocket]: rocket proximity to APS target | Distance overlap = " + detonationRange + "| tgt name = " + (object)tgtShell != null) ? ((Object)tgtShell).name : ((Object)tgtRocket).name));
			}
			return true;
		}
		if (Time.time - startTime < armingTime)
		{
			return false;
		}
		if (((!explosive && !nuclear) || !(tntMass > 0f)) && !beehive)
		{
			return false;
		}
		if (!flak)
		{
			return false;
		}
		using List<Vessel>.Enumerator enumerator = BDATargetManager.LoadedVessels.GetEnumerator();
		while (enumerator.MoveNext())
		{
			if ((Object)(object)enumerator.Current == (Object)null || !enumerator.Current.loaded || (Object)(object)enumerator.Current == (Object)(object)sourceVessel)
			{
				continue;
			}
			Vector3 val = Vector3d.op_Implicit(enumerator.Current.Velocity() - currentVelocity);
			float magnitude = val.magnitude;
			if (Vector3.Dot(val, enumerator.Current.CoM - currentPosition) >= 0f)
			{
				continue;
			}
			float num = detonationRange;
			Vessel current = enumerator.Current;
			Vector3 val2 = default;
			Vector3 fireTransform = val2;
			val2 = default;
			float num2 = num + current.GetRadius(fireTransform, val2, average: true);
			float num3 = TimeWarp.fixedDeltaTime + 2f * num2 / Mathf.Max(1f, magnitude);
			float num4 = enumerator.Current.TimeToCPA(currentPosition, currentVelocity, currentAcceleration, num3);
			if (!(num4 > 0f) || !(num4 < num3))
			{
				continue;
			}
			Vector3 val3 = enumerator.Current.PredictPosition(num4);
			val2 = AIUtils.PredictPosition(currentPosition, currentVelocity, currentAcceleration, num4) - val3;
			float sqrMagnitude = val2.sqrMagnitude;
			float num5 = num2 * num2;
			if (!(sqrMagnitude < num5))
			{
				continue;
			}
			if (!detonateAtMinimumDistance)
			{
				float num6 = BDAMath.Sqrt(num5 - sqrMagnitude);
				if (Time.time - startTime > thrustTime)
				{
					num4 = Mathf.Max(0f, num4 - num6 / magnitude);
				}
				else
				{
					float magnitude2 = currentAcceleration.magnitude;
					magnitude += num4 * magnitude2;
					float num7 = magnitude * magnitude - 2f * magnitude2 * num6;
					num4 = ((num7 > 0f) ? Mathf.Max(0f, num4 - (magnitude - BDAMath.Sqrt(num7)) / magnitude2) : 0f);
				}
			}
			if (num4 < TimeWarp.fixedDeltaTime)
			{
				currentPosition = AIUtils.PredictPosition(currentPosition, currentVelocity, currentAcceleration, num4);
				if (BDArmorySettings.DEBUG_WEAPONS)
				{
					object[] array = new object[6] { detonationRange, num2, null, null, null, null };
					val2 = currentPosition - enumerator.Current.PredictPosition(num4);
					array[2] = val2.magnitude;
					array[3] = num4;
					array[4] = enumerator.Current.vesselName;
					Vessel current2 = enumerator.Current;
					val2 = default;
					Vector3 fireTransform2 = val2;
					val2 = default;
					array[5] = current2.GetRadius(fireTransform2, val2, average: true);
					Debug.Log((object)string.Format("[BDArmory.PooledRocket]: Detonating proxy rocket with detonation range {0}m ({1}m) at distance {2}m ({3}s) from {4} of radius {5}m", array));
				}
				currentPosition -= num4 * BDKrakensbane.FrameVelocityV3f;
				return true;
			}
		}
		return false;
	}

	private void Update()
	{
		if (!((Component)this).gameObject.activeInHierarchy || !HighLogic.LoadedSceneIsFlight)
		{
			return;
		}
		if (BDArmorySetup.GameIsPaused || Time.time - startTime > thrustTime)
		{
			if (audioSource.isPlaying)
			{
				audioSource.Stop();
			}
		}
		else if (!audioSource.isPlaying)
		{
			audioSource.Play();
		}
	}

	private void Detonate(Vector3 pos, bool missed, Part hitPart = null, bool airDetonation = false)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0403: Unknown result type (might be due to invalid IL or missing references)
		//IL_042a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_077f: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_076f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0764: Unknown result type (might be due to invalid IL or missing references)
		//IL_076a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0682: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_07fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0500: Unknown result type (might be due to invalid IL or missing references)
		//IL_0578: Unknown result type (might be due to invalid IL or missing references)
		//IL_0530: Unknown result type (might be due to invalid IL or missing references)
		//IL_0536: Unknown result type (might be due to invalid IL or missing references)
		//IL_053b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0540: Unknown result type (might be due to invalid IL or missing references)
		//IL_0544: Unknown result type (might be due to invalid IL or missing references)
		//IL_054f: Unknown result type (might be due to invalid IL or missing references)
		//IL_055b: Unknown result type (might be due to invalid IL or missing references)
		hasDetonated = true;
		if (!missed)
		{
			if (beehive)
			{
				BeehiveDetonation();
			}
			else if (tntMass > 0f)
			{
				Vector3 val = default;
				if (shaped)
				{
					val = currentVelocity.normalized;
				}
				if (gravitic)
				{
					int num = Physics.OverlapSphereNonAlloc(currentPosition, blastRadius, detonateOverlapSphereColliders, 67272705);
					if (num == detonateOverlapSphereColliders.Length)
					{
						detonateOverlapSphereColliders = Physics.OverlapSphere(currentPosition, blastRadius, 67272705);
						num = detonateOverlapSphereColliders.Length;
					}
					using IEnumerator<Collider> enumerator = detonateOverlapSphereColliders.Take(num).GetEnumerator();
					while (enumerator.MoveNext())
					{
						if ((Object)(object)enumerator.Current == (Object)null)
						{
							continue;
						}
						Part componentInParent = ((Component)enumerator.Current).GetComponentInParent<Part>();
						if ((Object)(object)componentInParent == (Object)null || ProjectileUtils.IsIgnoredPart(componentInParent))
						{
							continue;
						}
						float num2 = Vector3.Distance(currentPosition, ((Component)componentInParent).transform.position);
						if (gravitic && componentInParent.mass > 0f)
						{
							ModuleMassAdjust moduleMassAdjust = componentInParent.vessel.rootPart.FindModuleImplementing<ModuleMassAdjust>();
							if ((Object)(object)moduleMassAdjust == (Object)null)
							{
								moduleMassAdjust = (ModuleMassAdjust)(object)componentInParent.vessel.rootPart.AddModule("ModuleMassAdjust", false);
							}
							moduleMassAdjust.massMod += massMod * (1f - num2 / blastRadius);
							moduleMassAdjust.duration += BDArmorySettings.WEAPON_FX_DURATION * (1f - num2 / blastRadius);
						}
					}
				}
				Vector3 val6;
				if (incendiary)
				{
					NativeArray<RaycastCommand> val2 = new NativeArray<RaycastCommand>(20, (Allocator)3, (NativeArrayOptions)1);
					NativeArray<RaycastHit> val3 = new NativeArray<RaycastHit>(20, (Allocator)3, (NativeArrayOptions)1);
					for (int i = 0; i < 20; i++)
					{
						val2[i] = new RaycastCommand(currentPosition, VectorUtils.GaussianDirectionDeviation(currentVelocity, 80f), blastRadius * 1.2f, 1, 1);
					}
					JobHandle val4 = RaycastCommand.ScheduleBatch(val2, val3, 1, default(JobHandle));
					val4.Complete();
					Enumerator<RaycastHit> enumerator2 = val3.GetEnumerator();
					try
					{
						while (enumerator2.MoveNext())
						{
							RaycastHit current = enumerator2.Current;
							if (!((Object)(object)current.collider != (Object)null))
							{
								continue;
							}
							KerbalEVA componentUpwards = GameObjectExtension.GetComponentUpwards<KerbalEVA>(((Component)current.collider).gameObject);
							Part val5 = (Object.op_Implicit((Object)(object)componentUpwards) ? ((PartModule)componentUpwards).part : ((Component)current.collider).gameObject.GetComponentInParent<Part>());
							if ((Object)(object)val5 != (Object)null)
							{
								float num3 = Vector3.Distance(currentPosition, current.point);
								BulletHitFX.AttachFire(current.point, val5, caliber, sourceVesselName, BDArmorySettings.WEAPON_FX_DURATION * (1f - num3 / blastRadius), 1, surfaceFire: true);
								if (BDArmorySettings.DEBUG_WEAPONS)
								{
									Debug.Log((object)("[BDArmory.PooledRocket]: Applying fire to " + ((Object)val5).name + " at distance " + num3 + "m, for " + BDArmorySettings.WEAPON_FX_DURATION * (1f - num3 / blastRadius) + " seconds"));
								}
							}
							if (BDArmorySettings.DEBUG_WEAPONS)
							{
								string[] array = new string[6] { "[BDArmory.PooledRocket] incendiary raytrace: ", null, null, null, null, null };
								val6 = current.point;
								array[1] = val6.x.ToString();
								array[2] = "; ";
								val6 = current.point;
								array[3] = val6.y.ToString();
								array[4] = "; ";
								val6 = current.point;
								array[5] = val6.z.ToString();
								Debug.Log((object)string.Concat(array));
							}
						}
					}
					finally
					{
						((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
					}
				}
				if (concussion || EMP || choker)
				{
					int num4 = Physics.OverlapSphereNonAlloc(currentPosition, 25f, detonateOverlapSphereColliders, 67272705);
					if (num4 == detonateOverlapSphereColliders.Length)
					{
						detonateOverlapSphereColliders = Physics.OverlapSphere(currentPosition, 25f, 67272705);
						num4 = detonateOverlapSphereColliders.Length;
					}
					using (IEnumerator<Collider> enumerator3 = detonateOverlapSphereColliders.Take(num4).GetEnumerator())
					{
						HashSet<Vessel> hashSet = new HashSet<Vessel>();
						while (enumerator3.MoveNext())
						{
							if ((Object)(object)enumerator3.Current == (Object)null || (Object)(object)((Component)enumerator3.Current).gameObject == (Object)(object)((Component)FlightGlobals.currentMainBody).gameObject)
							{
								continue;
							}
							Part componentInParent2 = ((Component)enumerator3.Current).GetComponentInParent<Part>();
							if ((Object)(object)componentInParent2 == (Object)null || ProjectileUtils.IsIgnoredPart(componentInParent2) || hashSet.Contains(componentInParent2.vessel))
							{
								continue;
							}
							hashSet.Add(componentInParent2.vessel);
							if (!((Object)(object)componentInParent2 != (Object)null))
							{
								continue;
							}
							float num5 = Vector3.Distance(((Component)componentInParent2).transform.position, currentPosition);
							if (concussion && componentInParent2.mass > 0f)
							{
								Rigidbody val7 = componentInParent2.rb;
								val6 = ((Component)componentInParent2).transform.position - currentPosition;
								val7.AddForceAtPosition(val6.normalized * impulse, ((Component)componentInParent2).transform.position, (ForceMode)5);
							}
							if (EMP && !VesselModuleRegistry.IgnoredVesselTypes.Contains(componentInParent2.vesselType))
							{
								ModuleDrainEC moduleDrainEC = componentInParent2.vessel.rootPart.FindModuleImplementing<ModuleDrainEC>();
								if ((Object)(object)moduleDrainEC == (Object)null)
								{
									moduleDrainEC = (ModuleDrainEC)(object)componentInParent2.vessel.rootPart.AddModule("ModuleDrainEC", false);
									if ((Object)(object)componentInParent2.vessel.rootPart.FindModuleImplementing<MissileBase>() != (Object)null)
									{
										moduleDrainEC.isMissile = true;
									}
								}
								moduleDrainEC.incomingDamage = (25f - num5) * 5f * BDArmorySettings.DMG_MULTIPLIER;
								moduleDrainEC.softEMP = false;
							}
							if (choker)
							{
								ModuleDrainIntakes moduleDrainIntakes = componentInParent2.vessel.rootPart.FindModuleImplementing<ModuleDrainIntakes>();
								if ((Object)(object)moduleDrainIntakes == (Object)null)
								{
									moduleDrainIntakes = (ModuleDrainIntakes)(object)componentInParent2.vessel.rootPart.AddModule("ModuleDrainIntakes", false);
								}
								moduleDrainIntakes.drainDuration += BDArmorySettings.WEAPON_FX_DURATION * (1f - num5 / 25f);
							}
						}
					}
					float tntMassEquivalent = tntMass;
					string text = explModelPath;
					string soundPath = explSoundPath;
					float num6 = caliber;
					string text2 = sourceVesselName;
					Vector3 direction = val;
					Vector3 sourceVelocity;
					if (!airDetonation)
					{
						val6 = default;
						sourceVelocity = val6;
					}
					else
					{
						sourceVelocity = currentVelocity;
					}
					ExplosionFx.CreateExplosion(pos, tntMassEquivalent, text, soundPath, ExplosionSourceType.Rocket, num6, null, text2, null, null, direction, -1f, isfx: true, 0f, -1f, 1f, ExplosionFx.WarheadTypes.Standard, hitPart, 1f, -1f, sourceVelocity);
				}
				else if (nuclear)
				{
					string text3 = sourceVesselName;
					string displayName = rocket.DisplayName;
					float num7 = tntMass * 200f;
					float yield = tntMass;
					float thermalShock = tntMass;
					bool eMP = EMP;
					string blastSound = blastSoundPath;
					string flashModel = flashModelPath;
					string shockModel = shockModelPath;
					string blastModel = blastModelPath;
					string plumeModel = plumeModelPath;
					string debrisModel = debrisModelPath;
					Vector3 sourceVelocity2;
					if (!airDetonation)
					{
						val6 = default;
						sourceVelocity2 = val6;
					}
					else
					{
						sourceVelocity2 = currentVelocity;
					}
					NukeFX.CreateExplosion(pos, ExplosionSourceType.Rocket, text3, displayName, 0f, num7, yield, thermalShock, eMP, blastSound, flashModel, shockModel, blastModel, plumeModel, debrisModel, "", "", null, hitPart, sourceVelocity2);
				}
				else
				{
					float tntMassEquivalent2 = tntMass;
					string text4 = explModelPath;
					string soundPath2 = explSoundPath;
					float num8 = caliber;
					string text5 = sourceVesselName;
					Vector3 direction2 = val;
					float projectilemass = rocketMass * 1000f;
					float dmgMutator = dmgMult;
					int warheadType = (shaped ? 1 : 0);
					float num9 = apMod;
					float distancetravelled = (ProjectileUtils.isReportingWeapon(sourceWeapon) ? distanceFromStart : (-1f));
					Vector3 sourceVelocity3;
					if (!airDetonation)
					{
						val6 = default;
						sourceVelocity3 = val6;
					}
					else
					{
						sourceVelocity3 = currentVelocity;
					}
					ExplosionFx.CreateExplosion(pos, tntMassEquivalent2, text4, soundPath2, ExplosionSourceType.Rocket, num8, null, text5, null, null, direction2, -1f, isfx: false, projectilemass, -1f, dmgMutator, (ExplosionFx.WarheadTypes)warheadType, hitPart, num9, distancetravelled, sourceVelocity3);
				}
			}
		}
		((Component)this).gameObject.SetActive(false);
	}

	public void BeehiveDetonation()
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		if (subMunitionType == null)
		{
			Debug.Log((object)"[BDArmory.PooledRocket] Beehive round not configured with subMunitionType!");
			return;
		}
		string[] array = subMunitionType.Split(';');
		string text = array[0];
		if (array.Length < 2 || !int.TryParse(array[1], out var result))
		{
			result = 1;
		}
		if (BulletInfo.bulletNames.Contains(text))
		{
			BulletInfo bulletInfo = BulletInfo.bullets[text];
			float additionalPhysicsVel = thrust / rocketMass * Mathf.Clamp(Time.time - startTime, 0f, thrustTime);
			PooledBullet.SourceInfo sourceInfo = new PooledBullet.SourceInfo(sourceVessel, team, sourceWeapon, currentPosition);
			PooledBullet.GraphicsInfo graphicsInfo = new PooledBullet.GraphicsInfo("BDArmory/Textures/bullet", bulletInfo.projectileColorC, bulletInfo.startColorC, bulletInfo.caliber / 300f, bulletInfo.caliber / 750f, 0f, 1.75f, 2.65f, "", (bulletInfo.tntMass > 0.5f) ? explModelPath : "BDArmory/Models/explosion/30mmExplosion", explSoundPath);
			PooledBullet.NukeInfo nukeInfo = (bulletInfo.nuclear ? new PooledBullet.NukeInfo(flashModelPath, shockModelPath, blastModelPath, plumeModelPath, debrisModelPath, blastSoundPath) : new PooledBullet.NukeInfo());
			float magnitude = currentVelocity.magnitude;
			float tTL = Mathf.Max(bulletInfo.projectileTTL, 1.1f * detonationRange / (bulletInfo.bulletVelocity + magnitude));
			PooledBullet.FireBullet(bulletInfo, result * bulletInfo.projectileCount, sourceInfo, graphicsInfo, nukeInfo, drop: true, tTL, TimeWarp.fixedDeltaTime, detonationRange, detonationRange / Mathf.Max(1f, magnitude), isAPSprojectile, tgtRocket, tgtShell, thief, dmgMult, bulletDmgMult, addSourcePartVel: false, magnitude, additionalPhysicsVel, currentVelocity, isSubP: true);
			return;
		}
		RocketInfo rocketInfo = RocketInfo.rockets[text];
		for (int i = 0; i < result; i++)
		{
			GameObject pooledObject = ModuleWeapon.rocketPool[rocketInfo.name].GetPooledObject();
			pooledObject.transform.position = currentPosition;
			pooledObject.transform.rotation = ((Component)this).transform.rotation;
			pooledObject.transform.localScale = ((Component)this).transform.localScale;
			PooledRocket component = pooledObject.GetComponent<PooledRocket>();
			component.explModelPath = explModelPath;
			component.explSoundPath = explSoundPath;
			component.caliber = rocketInfo.caliber;
			component.apMod = rocketInfo.apMod;
			component.rocketMass = rocketInfo.rocketMass;
			component.blastRadius = (blastRadius = BlastPhysicsUtils.CalculateBlastRange(rocketInfo.tntMass));
			component.thrust = rocketInfo.thrust;
			component.thrustTime = rocketInfo.thrustTime;
			component.flak = rocketInfo.flak;
			component.detonateAtMinimumDistance = detonateAtMinimumDistance;
			component.detonationRange = detonationRange;
			component.timeToDetonation = detonationRange / Mathf.Max(1f, currentVelocity.magnitude);
			component.tntMass = rocketInfo.tntMass;
			component.shaped = rocketInfo.shaped;
			component.concussion = rocketInfo.impulse;
			component.gravitic = rocketInfo.gravitic;
			component.EMP = rocketInfo.EMP;
			component.nuclear = rocketInfo.nuclear;
			component.beehive = rocketInfo.beehive;
			component.choker = choker;
			component.impulse = rocketInfo.force;
			component.massMod = rocketInfo.massMod;
			component.incendiary = rocketInfo.incendiary;
			component.randomThrustDeviation = rocketInfo.thrustDeviation;
			component.bulletDmgMult = bulletDmgMult;
			component.sourceVessel = sourceVessel;
			component.sourceWeapon = sourceWeapon;
			pooledObject.transform.SetParent(((Component)this).transform);
			component.rocketName = rocketName + " submunition";
			component.team = team;
			component.parentRB = parentRB;
			component.rocket = RocketInfo.rockets[rocketInfo.name];
			component.rocketSoundPath = rocketSoundPath;
			component.thief = thief;
			component.dmgMult = dmgMult;
			if (isAPSprojectile)
			{
				component.isAPSprojectile = true;
				component.tgtShell = tgtShell;
				component.tgtRocket = tgtRocket;
			}
			component.isSubProjectile = true;
			pooledObject.SetActive(true);
		}
	}

	private void SetupAudio()
	{
		audioSource = ((Component)this).gameObject.GetComponent<AudioSource>();
		if ((Object)(object)audioSource == (Object)null)
		{
			audioSource = ((Component)this).gameObject.AddComponent<AudioSource>();
		}
		audioSource.loop = true;
		audioSource.minDistance = 1f;
		audioSource.maxDistance = 2000f;
		audioSource.dopplerLevel = 0.5f;
		audioSource.volume = 0.9f * BDArmorySettings.BDARMORY_WEAPONS_VOLUME;
		audioSource.pitch = 1f;
		audioSource.priority = 255;
		audioSource.spatialBlend = 1f;
		audioSource.clip = SoundUtils.GetAudioClip(rocketSoundPath);
		UpdateVolume();
		BDArmorySetup.OnVolumeChange += UpdateVolume;
	}

	private void UpdateVolume()
	{
		if (Object.op_Implicit((Object)(object)audioSource))
		{
			audioSource.volume = BDArmorySettings.BDARMORY_WEAPONS_VOLUME;
		}
	}

	private void OnGUI()
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		if (((HighLogic.LoadedSceneIsFlight && BDArmorySetup.GAME_UI_ENABLED && !MapView.MapIsEnabled && BDTISettings.TEAMICONS) || (HighLogic.LoadedSceneIsFlight && !BDArmorySetup.GAME_UI_ENABLED && !MapView.MapIsEnabled && BDTISettings.TEAMICONS && BDTISettings.PERSISTANT)) && BDTISettings.MISSILES && distanceFromStart > 100f)
		{
			GUIUtils.DrawTextureOnWorldPos(((Component)this).transform.position, (Texture)(object)BDTISetup.Instance.TextureIconRocket, new Vector2(20f, 20f), 0f);
		}
	}

	public PooledRocket()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
	}
}
