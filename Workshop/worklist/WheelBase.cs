using System;
using System.Collections.Generic;
using KSP.Localization;
using ModuleWheels;
using UnityEngine;
using VehiclePhysics;

public class ModuleWheelBase : PartModule, IModuleInfo, IContractObjectiveModule
{
	public enum DriftCorrectionState
	{
		Idle,
		Acquire,
		Fix
	}

	[SerializeField]
	private KSPWheelController wheel;

	[SerializeField]
	private GameObject wheelHost;

	[KSPField(isPersistant = true)]
	public WheelType wheelType;

	[KSPField(isPersistant = true)]
	public bool isGrounded;

	[KSPField]
	public bool FitWheelColliderToMesh;

	[KSPField]
	public float radius;

	[KSPField]
	public Vector3 center;

	[KSPField]
	public float mass;

	[KSPField]
	public float frictionSharpness;

	[KSPField]
	public float wheelDamping = 0.05f;

	[KSPField]
	public float wheelMaxSpeed = 1000f;

	[KSPField]
	public string clipObject = string.Empty;

	private GameObject clipGameObject;

	[KSPField]
	public float adherentStart = 0.5f;

	[KSPField]
	public float frictionAdherent = 0.25f;

	[KSPField]
	public float peakStart = 4f;

	[KSPField]
	public float frictionPeak = 1.45f;

	[KSPField]
	public float limitStart = 7f;

	[KSPField]
	public float frictionLimit = 1.1f;

	[KSPField]
	public bool autoFrictionAvailable = true;

	[KSPField(isPersistant = true)]
	public bool autoFriction = true;

	[KSPField(guiFormat = "0.0", isPersistant = true, guiActive = false, guiName = "#autoLOC_6001457")]
	[UI_FloatRange(controlEnabled = true, scene = UI_Scene.All, stepIncrement = 0.01f, maxValue = 10f, minValue = 0.01f, affectSymCounterparts = UI_Scene.All)]
	public float frictionMultiplier = 1f;

	[KSPField]
	public float geeBias = 1.6f;

	public bool suspensionEnabled = true;

	[KSPField]
	public float groundHeightOffset;

	[KSPField]
	public int inactiveSubsteps = -1;

	[KSPField]
	public int activeSubsteps = -1;

	[KSPField]
	public float tireForceSharpness = 10f;

	[KSPField]
	public float suspensionForceSharpness = 10f;

	[KSPField]
	public bool ApplyForcesToParent;

	[KSPField]
	public string wheelColliderTransformName = "wheelCollider";

	[KSPField]
	public string wheelTransformName = "";

	[KSPField]
	public string TooltipTitle = "Wheel";

	[KSPField]
	public string TooltipPrimaryField;

	[KSPField]
	public float springSlerpRate = 0.02f;

	[KSPField]
	public float minimumDownforce = 0.5f;

	[KSPField]
	public bool useNewFrictionModel;

	public Transform wheelColliderHost;

	public Transform wheelTransform;

	private List<ModuleWheelSubmodule> subModules;

	private bool setup;

	private BaseEvent evtAutoFrictionToggle;

	private BaseField fldFrictionMultiplier;

	[SerializeField]
	private bool driftCorrection;

	[NonSerialized]
	private Collider gCollider;

	[NonSerialized]
	private Collider gColliderPrev;

	[NonSerialized]
	private Vessel vSrfContact;

	[NonSerialized]
	private Part tgtParent;

	[NonSerialized]
	private string vLandedAt;

	public Vector2 slipDisplacement;

	private WheelSubsystems inopSystems;

	private WheelSubsystem inopOnRails;

	private WheelSubsystem inopSuspension;

	private ModuleWheelBrakes brakesSubmodule;

	private ModuleWheelLock wheelLockSubmodule;

	private ModuleWheelDamage wheelDamageSubmodule;

	[SerializeField]
	private bool rbBrakeConstraints;

	private float schloompaTime = 2f;

	private ModuleWheelDamage moduleWheelDamage;

	private float acquireMaxSpeed = 0.1f;

	private Vector3 fixFwd;

	private Vector3 error;

	private Vector3 errorLast;

	[SerializeField]
	private float kd = 100f;

	[SerializeField]
	private float ki = 0.1f;

	private DriftCorrectionState driftCorrectionState = DriftCorrectionState.Acquire;

	public KSPWheelController Wheel => wheel;

	public Vector3 WheelOrgPosR { get; private set; }

	public Quaternion WheelOrgRotR { get; private set; }

	public WheelSubsystems InopSystems => inopSystems;

	public override void OnAwake()
	{
		subModules = new List<ModuleWheelSubmodule>();
		inopSystems = new WheelSubsystems();
	}

	public override void OnStart(StartState state)
	{
		if (part.autoStrutMode == Part.AutoStrutMode.ForceHeaviest)
		{
			part.autoStrutMode = Part.AutoStrutMode.Heaviest;
		}
		suspensionEnabled = true;
		if (!string.IsNullOrEmpty(wheelTransformName))
		{
			wheelTransform = part.FindModelTransform(wheelTransformName);
			if (wheelTransform == null)
			{
				Debug.LogError("[ModuleWheelBase]: No transform called " + wheelTransformName + " found in " + part.partName + " hierarchy", gameObject);
				return;
			}
		}
		wheelColliderHost = part.FindModelTransform(wheelColliderTransformName);
		if (wheelColliderHost == null)
		{
			Debug.LogError("[ModuleWheelBase]: No transform called " + wheelColliderTransformName + " found in " + part.partName + " hierarchy", gameObject);
			return;
		}
		if (HighLogic.LoadedSceneIsFlight)
		{
			StartCoroutine(CallbackUtil.WaitUntil(() => part.started && !part.packed, wheelSetup));
		}
		GameEvents.onPartPack.Add(onPartPack);
		GameEvents.onPartUnpack.Add(onPartUnpack);
		GameEvents.onVesselSOIChanged.Add(SOIChange);
		GameEvents.onVesselWasModified.Add(OnVesselModified);
		GameEvents.onDockingComplete.Add(onDockingComplete);
		GameEvents.onVesselsUndocking.Add(onVesselUndocking);
		inopOnRails = new WheelSubsystem("Part is on-rails", WheelSubsystem.SystemTypes.WheelCollider, this);
		inopSuspension = new WheelSubsystem("Suspension is disabled", WheelSubsystem.SystemTypes.Suspension, this);
		evtAutoFrictionToggle = Events["EvtAutoFrictionToggle"];
		fldFrictionMultiplier = Fields["frictionMultiplier"];
		ActionUIUpdate();
		if (!string.IsNullOrEmpty(clipObject))
		{
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>();
			int num = 0;
			for (int num2 = componentsInChildren.Length; num < num2; num++)
			{
				Transform transform = componentsInChildren[num];
				if (transform.gameObject.name == clipObject)
				{
					clipGameObject = transform.gameObject;
					break;
				}
			}
		}
		if (activeSubsteps < 0)
		{
			activeSubsteps = GameSettings.WHEEL_SUBSTEPS_ACTIVE;
		}
		if (inactiveSubsteps < 0)
		{
			inactiveSubsteps = GameSettings.WHEEL_SUBSTEPS_INACTIVE;
		}
		wheelDamageSubmodule = GetComponent<ModuleWheelDamage>();
		brakesSubmodule = GetComponent<ModuleWheelBrakes>();
		wheelLockSubmodule = GetComponent<ModuleWheelLock>();
		if (wheelLockSubmodule != null && wheelType == WheelType.LEG && vessel != null && vessel.mainBody.GeeASL > 1.100000023841858)
		{
			ki = 1000f;
		}
		if (wheelType == WheelType.LEG)
		{
			minimumDownforce = 10f;
		}
	}

	private void wheelSetup()
	{
		part.UpdateAutoStrut();
		wheelHost = part.Rigidbody.gameObject;
		Vector3 linearVelocity = part.Rigidbody.linearVelocity;
		WheelCollider component = wheelColliderHost.GetComponent<WheelCollider>();
		if (component != null)
		{
			component.enabled = true;
		}
		wheel = KSPWheelController.Create(part.Rigidbody, wheelHost, wheelColliderHost.gameObject);
		wheel.gravity.Value = vessel.gravityForPos;
		wheel.minimumdownForce = minimumDownforce;
		if (wheel.wheelCollider != null)
		{
			wheel.wheelCollider.springSlerpRate = springSlerpRate;
		}
		Transform transform = part.partTransform.Find("model");
		if (transform != null)
		{
			wheel.wcTransform.SetParent(transform.parent);
			wheel.wcTransform.localScale *= 1f / part.rescaleFactor;
		}
		int num = ~LayerUtil.DefaultEquivalent;
		num = ~(num | 0x20000) | 0x8000;
		if (wheel.wheelCollider != null)
		{
			wheel.wheelCollider.layerMask = num;
			wheel.wheelCollider.mass = mass;
			CheckSubsteps();
			wheel.wheelCollider.suspensionDistance = 0.02f;
			wheel.wheelCollider.suspensionAnchor = 0.5f;
			wheel.wheelCollider.springRate = 10000f;
			wheel.wheelCollider.damperRate = 1f;
			wheel.wheelCollider.groundPenetration = 0.02f;
		}
		wheel.tireForceSmoothing = true;
		wheel.tireForceSharpness = tireForceSharpness;
		wheel.suspensionForceSmoothing = true;
		wheel.suspensionForceSharpness = suspensionForceSharpness;
		if (frictionSharpness > 0f)
		{
			wheel.tireSideDeflection = true;
			wheel.tireSideDeflectionRate = frictionSharpness;
		}
		wheel.wheelDamping = 1f - wheelDamping;
		wheel.maxRpm = WheelUtil.SpeedToRpm(wheelMaxSpeed, radius);
		wheel.OnShouldIgnoreForces = IgnoreForcesOnSameVesselContact;
		if (wheel.wheelCollider != null)
		{
			if (FitWheelColliderToMesh && wheelTransform != null)
			{
				wheel.wheelCollider.AdjustToWheelMesh();
			}
			else
			{
				wheel.wheelCollider.radius = radius * part.rescaleFactor;
				wheel.wheelCollider.center = center * part.rescaleFactor;
			}
		}
		if (wheelTransform != null)
		{
			WheelOrgPosR = part.partTransform.InverseTransformPoint(wheelTransform.position);
			WheelOrgRotR = Quaternion.Inverse(part.partTransform.rotation) * wheelTransform.rotation;
			if (wheel.wheelCollider != null)
			{
				wheel.wheelCollider.wheelTransform = wheelTransform;
			}
		}
		else
		{
			WheelOrgPosR = part.partTransform.InverseTransformPoint(wheelColliderHost.position);
			WheelOrgRotR = Quaternion.Inverse(part.partTransform.rotation) * wheelColliderHost.rotation;
		}
		inopSystems.OnModified = OnSubsystemsModified;
		OnWheelSetup(wheel);
		if (HighLogic.LoadedSceneIsFlight && part.vessel.mainBody != null)
		{
			ApplyGeeBias((float)part.vessel.mainBody.GeeASL);
		}
		else if (HighLogic.LoadedSceneIsFlight)
		{
			ApplyGeeBias(1f);
		}
		wheel.tireFriction.model = TireFriction.Model.Lineal;
		setup = true;
		InopUpdate(force: true);
		if (!wheel.enabled)
		{
			wheel.Initialize();
		}
		wheel.rb.linearVelocity = linearVelocity;
		if (ApplyForcesToParent && part.parent != null)
		{
			wheel.tgtRb = part.parent.Rigidbody;
			tgtParent = part.parent;
		}
	}

	public float ApplyGeeBias(float gee)
	{
		if (autoFriction)
		{
			if (useNewFrictionModel)
			{
				frictionMultiplier = Mathf.Clamp(gee * geeBias + 0.4f, 0.4f, 10f);
			}
			else
			{
				minimumDownforce = 10f;
				if (geeBias == 1.6f)
				{
					geeBias = 1f;
				}
				frictionMultiplier = Mathf.Clamp(1f / gee * geeBias + 1f, 0.5f, 10f);
			}
		}
		if (Wheel != null && wheel.tireFriction != null)
		{
			Wheel.tireFriction.settings.adherent.x = adherentStart;
			Wheel.tireFriction.settings.peak.x = peakStart;
			Wheel.tireFriction.settings.limit.x = limitStart;
			UpdateFriction();
		}
		return frictionMultiplier;
	}

	public void UpdateFriction()
	{
		Wheel.tireFriction.settings.adherent.y = frictionAdherent * frictionMultiplier;
		Wheel.tireFriction.settings.peak.y = frictionPeak * frictionMultiplier;
		Wheel.tireFriction.settings.limit.y = frictionLimit * frictionMultiplier;
	}

	public void OnDestroy()
	{
		GameEvents.onVesselWasModified.Remove(OnVesselModified);
		GameEvents.onPartPack.Remove(onPartPack);
		GameEvents.onPartUnpack.Remove(onPartUnpack);
		GameEvents.onVesselSOIChanged.Remove(SOIChange);
		GameEvents.onDockingComplete.Remove(onDockingComplete);
		GameEvents.onVesselsUndocking.Remove(onVesselUndocking);
	}

	private void FixedUpdate()
	{
		if (!setup || !HighLogic.LoadedSceneIsFlight || part.packed || part.State == PartStates.DEAD)
		{
			return;
		}
		CheckSuspensionToggle();
		CheckSubsteps();
		slipDisplacement.x = wheel.currentState.localWheelVelocity.x;
		slipDisplacement.y = wheel.currentState.angularVelocity * radius - wheel.currentState.localWheelVelocity.y;
		slipDisplacement *= TimeWarp.deltaTime;
		if (wheelDamageSubmodule != null && wheel.IsGrounded && !isGrounded)
		{
			wheelDamageSubmodule.ResetImmunity();
			if (GameSettings.WHEEL_DAMAGE_WHEELCOLLIDER_ENABLED)
			{
				Vector3 linearVelocity = part.Rigidbody.linearVelocity;
				Collider collider = wheel.currentState.hit.collider;
				if (collider.attachedRigidbody != null)
				{
					linearVelocity -= wheel.currentState.hit.collider.attachedRigidbody.linearVelocity;
				}
				wheelDamageSubmodule.HandleCollisionVelocity(collider.gameObject, linearVelocity, wheel.currentState.hit.normal);
			}
		}
		isGrounded = wheel.IsGrounded;
		if (!autoFriction)
		{
			UpdateFriction();
		}
		wheel.gravity.Value = vessel.gravityForPos;
		LandingDetectionUpdate();
		wheel.maxRpm = WheelUtil.SpeedToRpm(wheelMaxSpeed, radius);
		wheel.wheelDamping = 1f - wheelDamping;
		if (driftCorrection)
		{
			updateDriftFix();
		}
		if (wheelType != WheelType.LEG)
		{
			LSchloomphaVPPProcessing();
		}
	}

	private void CheckSubsteps()
	{
		if (wheel != null && vessel != null)
		{
			wheel.integrationSteps = ((vessel == FlightGlobals.ActiveVessel) ? activeSubsteps : inactiveSubsteps);
		}
	}

	private void LandingDetectionUpdate()
	{
		if (!LandedDetectionNeedsUpdate(wheel.currentState.hit.collider, gColliderPrev, vSrfContact, wheel.IsGrounded))
		{
			return;
		}
		gColliderPrev = gCollider;
		gCollider = wheel.currentState.hit.collider;
		part.GroundContact = false;
		if (vessel.GroundContacts.Contains(part))
		{
			vessel.GroundContacts.Remove(part);
		}
		vSrfContact = null;
		vessel.crashObjectName = null;
		if (wheel.IsGrounded)
		{
			if (gCollider == null)
			{
				throw new InvalidOperationException("[ModuleWheelBase]: wheel says it's grounded but hit.collider is null! this can't possibly be right.");
			}
			if (gCollider.gameObject.layer == 15)
			{
				if (gCollider.gameObject.tag != string.Empty)
				{
					vLandedAt = gCollider.gameObject.tag;
					if (!gCollider.gameObject.CompareTag("Untagged"))
					{
						if (ROCManager.Instance != null && gCollider.gameObject.CompareTag("ROC"))
						{
							GameObject terrainObj = null;
							vLandedAt = ROCManager.Instance.GetTerrainTag(gCollider.gameObject, out terrainObj);
						}
						vessel.SetLandedAt(vLandedAt, gCollider.gameObject);
					}
					else
					{
						vLandedAt = string.Empty;
						vessel.SetLandedAt(vLandedAt);
					}
				}
				else
				{
					vLandedAt = string.Empty;
					vessel.SetLandedAt(vLandedAt);
				}
				part.GroundContact = true;
				if (!vessel.GroundContacts.Contains(part))
				{
					vessel.GroundContacts.Add(part);
				}
				CrashObjectName componentUpwards = Part.GetComponentUpwards<CrashObjectName>(gCollider.gameObject);
				if (componentUpwards != null)
				{
					vessel.crashObjectName = componentUpwards;
				}
			}
			else if (gCollider.gameObject.layer == 0)
			{
				Part partUpwardsCached = FlightGlobals.GetPartUpwardsCached(gCollider.gameObject);
				if (partUpwardsCached != null && !vessel.parts.Contains(partUpwardsCached) && partUpwardsCached.vessel.LandedOrSplashed)
				{
					part.GroundContact = true;
					if (!vessel.GroundContacts.Contains(part))
					{
						vessel.GroundContacts.Add(part);
					}
					vSrfContact = partUpwardsCached.vessel;
					vLandedAt = vSrfContact.landedAt;
					vessel.SetLandedAt(vLandedAt, null, partUpwardsCached.vessel.displaylandedAt);
				}
			}
		}
		else
		{
			part.ResetCollisions();
		}
		vessel.checkLanded();
	}

	protected bool LandedDetectionNeedsUpdate(Collider hitCollider, Collider hitColliderPrev, Vessel vContact, bool isGrounded)
	{
		if (isGrounded && (bool)vessel && !vessel.Landed)
		{
			return true;
		}
		if (hitColliderPrev != hitCollider)
		{
			return true;
		}
		if (hitCollider != null && !isGrounded)
		{
			return true;
		}
		if ((hitCollider == null) & isGrounded)
		{
			return true;
		}
		if (vContact != null && !vContact.Landed)
		{
			return true;
		}
		return false;
	}

	private bool IgnoreForcesOnSameVesselContact(VehicleBase.WheelState st)
	{
		Collider collider = st.hit.collider;
		if (collider == null)
		{
			return false;
		}
		Rigidbody attachedRigidbody = collider.attachedRigidbody;
		if (attachedRigidbody == null)
		{
			return false;
		}
		Part component = attachedRigidbody.GetComponent<Part>();
		if (component == null)
		{
			return false;
		}
		if (component.vessel == vessel)
		{
			return true;
		}
		return false;
	}

	private void LSchloomphaVPPProcessing()
	{
		if (!(Time.timeSinceLevelLoad > 3f) || !vessel.loaded || !vessel.Landed || !isGrounded || !(wheel != null) || (!(brakesSubmodule != null) && !(wheelLockSubmodule != null)))
		{
			return;
		}
		if ((brakesSubmodule != null && brakesSubmodule.brakeInput >= 1f) || (wheelLockSubmodule != null && wheel.brakeInput >= 1f))
		{
			if (((wheelType == WheelType.LEG) ? (vessel.srfSpeed < 0.10000000149011612) : (vessel.srfSpeed < 9.999999747378752E-06)) && !rbBrakeConstraints)
			{
				toggleRbConstraints(freeze: true);
				StartCoroutine(CallbackUtil.DelayedCallback(schloompaTime, toggleRbConstraints, arg: false));
				rbBrakeConstraints = true;
			}
		}
		else
		{
			rbBrakeConstraints = false;
		}
	}

	private void EnableWheelCollider()
	{
		wheel.wheelCollider.gameObject.SetActive(value: true);
		WheelCollider wheelCollider = wheel.wheelCollider.ResetWheelCollider();
		CollisionManager.IgnoreCollidersOnVessel(vessel, wheelCollider);
		wheel.wheelCollider.enabled = true;
	}

	private void DisableWheelCollider(bool immediate = false)
	{
		wheel.wheelCollider.enabled = false;
		WheelCollider wheelCollider = wheel.wheelCollider.GetWheelCollider();
		if (wheelCollider != null)
		{
			if (immediate)
			{
				UnityEngine.Object.DestroyImmediate(wheelCollider);
			}
			else
			{
				UnityEngine.Object.Destroy(wheelCollider);
			}
		}
		wheel.wheelCollider.gameObject.SetActive(value: false);
	}

	private void OnVesselModified(Vessel v)
	{
		if (!(v == null) && v == vessel && ApplyForcesToParent)
		{
			if (part.parent == null)
			{
				wheel.tgtRb = part.Rigidbody;
				tgtParent = null;
			}
			else if (tgtParent == null || tgtParent.vessel != vessel || tgtParent != part.parent)
			{
				wheel.tgtRb = part.parent.Rigidbody;
				tgtParent = part.parent;
			}
		}
	}

	internal override void ResetWheelGroundCheck()
	{
		gColliderPrev = null;
	}

	public void OnPutToGround(PartHeightQuery qry)
	{
		if (groundHeightOffset != 0f)
		{
			ModuleWheelDeployment moduleWheelDeployment = part.FindModuleImplementing<ModuleWheelDeployment>();
			bool flag = false;
			if (moduleWheelDeployment != null && moduleWheelDeployment.stateString == "Retracted")
			{
				qry.lowestOnParts[part] = Mathf.Min(qry.lowestOnParts[part], part.partTransform.TransformPoint(WheelOrgPosR).y - radius);
				flag = true;
			}
			if (!flag)
			{
				Debug.Log("Putting to ground, manually-defined ground offset: " + groundHeightOffset);
				qry.lowestOnParts[part] = Mathf.Min(qry.lowestOnParts[part], part.partTransform.position.y - groundHeightOffset);
			}
		}
		else
		{
			qry.lowestOnParts[part] = Mathf.Min(qry.lowestOnParts[part], part.partTransform.TransformPoint(WheelOrgPosR).y - radius);
		}
		qry.lowestPoint = Mathf.Min(qry.lowestPoint, qry.lowestOnParts[part]);
	}

	public void RegisterSubmodule(ModuleWheelSubmodule m)
	{
		subModules.AddUnique(m);
		if (setup)
		{
			m.OnWheelInit(wheel);
		}
	}

	public void UnregisterSubmodule(ModuleWheelSubmodule m)
	{
		subModules.Remove(m);
	}

	private void OnWheelSetup(KSPWheelController w)
	{
		int count = subModules.Count;
		while (count-- > 0)
		{
			subModules[count].OnWheelInit(w);
		}
	}

	private void onPartPack(Part p)
	{
		if (p == part)
		{
			InopSystems.AddSubsystem(inopOnRails);
		}
	}

	internal void onPartUnpack(Part p)
	{
		if (p == part)
		{
			InopSystems.RemoveSubsystem(inopOnRails);
		}
	}

	private void onDockingComplete(GameEvents.FromToAction<Part, Part> FromTo)
	{
		if (FromTo.from.vessel == vessel || FromTo.to.vessel == vessel)
		{
			holdWheelDamage();
			CollisionManager.IgnoreCollidersOnVessel(vessel, wheel.wheelCollider.GetWheelCollider());
			suspensionEnabled = false;
			CheckSuspensionToggle();
			toggleRbConstraints(freeze: false);
			InopWheelCollider(inop: true, force: true);
			InopWheelCollider(inop: false, force: true);
			wheel.wheelCollider.springRate = 0f;
			suspensionEnabled = true;
			CheckSuspensionToggle();
			if (brakesSubmodule != null)
			{
				float brakeInput = brakesSubmodule.brakeInput;
				brakesSubmodule.brakeInput = 1f;
				StartCoroutine(CallbackUtil.DelayedCallback(1f, resetBrakeInput, brakeInput));
			}
			rbBrakeConstraints = false;
			if (wheelType != WheelType.LEG)
			{
				LSchloomphaVPPProcessing();
			}
		}
	}

	private void resetBrakeInput(float prevInput)
	{
		brakesSubmodule.brakeInput = prevInput;
	}

	private void onVesselUndocking(Vessel fromVessel, Vessel toVessel)
	{
		if ((fromVessel == vessel || toVessel == vessel) && !fromVessel.isEVA && !toVessel.isEVA)
		{
			holdWheelDamage();
			CollisionManager.IgnoreCollidersOnVessel(vessel, wheel.wheelCollider.GetWheelCollider());
			suspensionEnabled = false;
			CheckSuspensionToggle();
			toggleRbConstraints(freeze: false);
			InopWheelCollider(inop: true, force: true);
			InopWheelCollider(inop: false, force: true);
			wheel.wheelCollider.springRate = 0f;
			suspensionEnabled = true;
			CheckSuspensionToggle();
			rbBrakeConstraints = false;
		}
	}

	private void toggleRbConstraints(bool freeze)
	{
		if (freeze)
		{
			InputLockManager.SetControlLock(ControlTypes.GROUP_BRAKES | ControlTypes.WHEEL_STEER | ControlTypes.WHEEL_THROTTLE, "WheelRBConstraints");
			holdWheelDamage(schloompaTime * 1.5f);
			CollisionManager.IgnoreCollidersOnVessel(vessel, wheel.wheelCollider.GetWheelCollider());
			part.Rigidbody.constraints = RigidbodyConstraints.FreezeAll;
		}
		else
		{
			part.Rigidbody.constraints = RigidbodyConstraints.None;
			InputLockManager.RemoveControlLock("WheelRBConstraints");
		}
	}

	private void holdWheelDamage(float seconds = 3f)
	{
		if (moduleWheelDamage == null)
		{
			moduleWheelDamage = GetComponent<ModuleWheelDamage>();
		}
		if (moduleWheelDamage != null)
		{
			moduleWheelDamage.startupTime = seconds;
		}
	}

	private void SOIChange(GameEvents.HostedFromToAction<Vessel, CelestialBody> FromTo)
	{
		if (FromTo.from == vessel)
		{
			ApplyGeeBias((float)FromTo.to.GeeASL);
		}
	}

	public override void OnInventoryModeDisable()
	{
		if (wheel != null)
		{
			onPartPack(part);
			DisableWheelCollider(immediate: true);
			VPWheelCollider componentInChildren = wheel.GetComponentInChildren<VPWheelCollider>(includeInactive: true);
			if (componentInChildren != null)
			{
				UnityEngine.Object.Destroy(componentInChildren);
			}
			UnityEngine.Object.Destroy(wheel);
		}
		if (part.Rigidbody != null)
		{
			part.Rigidbody.isKinematic = true;
		}
	}

	public override void OnInventoryModeEnable()
	{
		if (part.Rigidbody != null)
		{
			part.Rigidbody.isKinematic = false;
		}
		onPartUnpack(part);
	}

	public override void DemoteToPhysicslessPart()
	{
		OnInventoryModeDisable();
	}

	public override void PromoteToPhysicalPart()
	{
		if (part.rb != null)
		{
			part.rb.isKinematic = false;
		}
		else
		{
			part.rb = gameObject.AddComponent<Rigidbody>();
			part.rb.isKinematic = false;
			part.rb.useGravity = false;
		}
		if (wheelColliderHost == null)
		{
			wheelColliderHost = part.FindModelTransform(wheelColliderTransformName);
		}
		if (wheel == null)
		{
			wheelSetup();
			wheelColliderHost.transform.SetParent(part.partTransform.Find("model"));
			wheel.wheelCollider.gameObject.SetActive(value: true);
		}
		if (wheel != null && wheel.wheelCollider == null)
		{
			wheel.wheelCollider = wheelColliderHost.GetComponent<VPWheelCollider>() ?? wheelColliderHost.gameObject.AddComponent<VPWheelCollider>();
			wheel.wheelCollider.ResetWheelCollider();
		}
		onPartUnpack(part);
	}

	public override string GetInfo()
	{
		string text = "";
		int count = subModules.Count;
		while (count-- > 0)
		{
			string text2 = subModules[count].OnGatherInfo();
			if (!string.IsNullOrEmpty(text2))
			{
				text = text + text2 + "\n";
			}
		}
		return text;
	}

	public string GetModuleTitle()
	{
		return "Wheel";
	}

	public Callback<Rect> GetDrawModulePanelCallback()
	{
		return null;
	}

	public string GetPrimaryField()
	{
		return TooltipPrimaryField;
	}

	public override string GetModuleDisplayName()
	{
		return TooltipTitle;
	}

	private void OnSubsystemsModified(WheelSubsystems sub)
	{
		if (sub == inopSystems)
		{
			InopUpdate();
		}
	}

	private void InopUpdate(bool force = false)
	{
		InopWheelCollider(inopSystems.HasType(WheelSubsystem.SystemTypes.WheelCollider), force);
		InopWheelTransform(inopSystems.HasType(WheelSubsystem.SystemTypes.Tire));
	}

	private void InopWheelCollider(bool inop, bool force)
	{
		if (wheel == null)
		{
			return;
		}
		if (inop && (force || wheel.enabled) && setup)
		{
			DisableWheelCollider(force);
			wheel.enabled = false;
			wheel.IsGrounded = false;
			if (clipGameObject != null)
			{
				clipGameObject.layer = 26;
			}
		}
		if (!inop && (force || !wheel.enabled) && setup)
		{
			Vector3 linearVelocity = part.Rigidbody.linearVelocity;
			EnableWheelCollider();
			wheel.enabled = true;
			wheel.rb.linearVelocity = linearVelocity;
			if (clipGameObject != null)
			{
				clipGameObject.layer = 30;
				clipGameObject.tag = "Wheel_Piston_Collider";
			}
		}
	}

	private void InopWheelTransform(bool disable)
	{
		wheel.wheelCollider.updateWheel = !disable;
	}

	public virtual void EnableSuspension(KSPActionParam param)
	{
		suspensionEnabled = true;
	}

	public virtual void DisableSuspension(KSPActionParam param)
	{
		suspensionEnabled = false;
	}

	private void CheckSuspensionToggle()
	{
		if (!suspensionEnabled && !InopSystems.Contains(inopSuspension))
		{
			InopSystems.AddSubsystem(inopSuspension);
		}
		else if (suspensionEnabled && InopSystems.Contains(inopSuspension))
		{
			InopSystems.RemoveSubsystem(inopSuspension);
		}
	}

	protected void updateDriftFix()
	{
		switch (driftCorrectionState)
		{
		case DriftCorrectionState.Idle:
			if (wheel.IsGrounded)
			{
				driftCorrectionState = DriftCorrectionState.Acquire;
			}
			break;
		case DriftCorrectionState.Acquire:
			if (wheel.IsGrounded)
			{
				if (wheel.currentState.localWheelVelocity.sqrMagnitude < Mathf.Pow(acquireMaxSpeed, 2f))
				{
					fixFwd = getFixFwd();
					error = Vector3.zero;
					driftCorrectionState = DriftCorrectionState.Fix;
				}
			}
			else
			{
				driftCorrectionState = DriftCorrectionState.Idle;
			}
			break;
		case DriftCorrectionState.Fix:
			if (wheel.IsGrounded)
			{
				if (wheel.currentState.localWheelVelocity.sqrMagnitude < Mathf.Pow(acquireMaxSpeed, 2f) && wheel.IsGrounded)
				{
					getFixTorque(fixFwd, getFixFwd());
					Vector3 vector = error * ki;
					Vector3 vector2 = (error - errorLast) * kd;
					wheel.RbTgt.AddTorque(vector + vector2, ForceMode.Acceleration);
				}
				else
				{
					driftCorrectionState = DriftCorrectionState.Acquire;
				}
			}
			else
			{
				driftCorrectionState = DriftCorrectionState.Idle;
			}
			break;
		}
	}

	protected Vector3 getFixFwd()
	{
		if (wheelType != WheelType.LEG)
		{
			return wheel.cachedTransform.forward;
		}
		return wheel.cachedTransform.right;
	}

	protected void getFixTorque(Vector3 fixOrt, Vector3 refOrt)
	{
		Vector3 vector = Vector3.Cross(refOrt, fixOrt) * (float)vessel.mainBody.GeeASL;
		errorLast = error;
		error += vector / Time.deltaTime;
	}

	[KSPEvent(active = true, guiActive = true, guiActiveEditor = true, guiName = "")]
	public void EvtAutoFrictionToggle()
	{
		autoFriction = !autoFriction;
		ActionUIUpdate();
		ATsymPartUpdate();
	}

	[KSPAction("#autoLOC_6001457")]
	public void ActAutoFrictionToggle(KSPActionParam act)
	{
		autoFriction = act.type != KSPActionType.Activate || (act.type == KSPActionType.Toggle && !autoFriction);
		ActionUIUpdate();
	}

	protected void ActionUIUpdate()
	{
		if (autoFrictionAvailable)
		{
			evtAutoFrictionToggle.guiName = Localizer.Format("#autoLOC_7001003", Convert.ToInt32(autoFriction));
			fldFrictionMultiplier.guiActive = !autoFriction;
			fldFrictionMultiplier.guiActiveEditor = !autoFriction;
			if (HighLogic.LoadedSceneIsFlight && part.vessel.mainBody != null)
			{
				ApplyGeeBias((float)part.vessel.mainBody.GeeASL);
			}
			else if (HighLogic.LoadedSceneIsFlight)
			{
				ApplyGeeBias(1f);
			}
			return;
		}
		evtAutoFrictionToggle.guiActive = false;
		evtAutoFrictionToggle.guiActiveEditor = false;
		fldFrictionMultiplier.guiActive = false;
		fldFrictionMultiplier.guiActiveEditor = false;
		autoFriction = false;
		frictionMultiplier = 1f;
		if (HighLogic.LoadedSceneIsFlight)
		{
			if (part.vessel.mainBody != null)
			{
				ApplyGeeBias((float)part.vessel.mainBody.GeeASL);
			}
			else
			{
				ApplyGeeBias(1f);
			}
		}
	}

	protected void ATsymPartUpdate()
	{
		int i = 0;
		for (int count = part.symmetryCounterparts.Count; i < count; i++)
		{
			ModuleWheelBase obj = part.symmetryCounterparts[i].Modules[part.Modules.IndexOf(this)] as ModuleWheelBase;
			obj.autoFriction = autoFriction;
			obj.ActionUIUpdate();
		}
	}

	public string GetContractObjectiveType()
	{
		return "Wheel";
	}

	public bool CheckContractObjectiveValidity()
	{
		return wheelType == WheelType.MOTORIZED;
	}
}
