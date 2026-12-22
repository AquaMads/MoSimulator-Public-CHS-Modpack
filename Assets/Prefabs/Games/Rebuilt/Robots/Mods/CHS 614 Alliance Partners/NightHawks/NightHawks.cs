using Games.Rebuilt.Components;
using Games.Rebuilt.Robots;
using MoSimLib;
using RobotFramework.Components;
using RobotFramework.Controllers.PidSystems;
using UnityEngine;
using MoSimCore.BaseClasses.GameManagement;
using MoSimCore.Enums;
using RobotFramework.Enums;

public class NightHawks : RebuiltRobotBase
{
    // Joints and rollers: add serialized GenericJoint / RollerGroup references here.
[Header("Joints")]
        [SerializeField] private RollerGroup feederRollers;
        [SerializeField] private GenericJoint intakeJoint;
        [SerializeField] private GenericJoint hopperJoint;
        [SerializeField] private GenericJoint hoodJoint;
        [SerializeField] private GenericJoint climber;
        [SerializeField] private RollerGroup intakeRollers;
         [SerializeField] private RollerGroup kickerBar;
        [SerializeField] private RollerGroup indexerRollers;
        [SerializeField] private RollerGroup shooterRoller;

    // PIDs: add serialized PidConstants here.
[Header("PIDS")]
        [SerializeField] private PidConstants intakePidConstants;
        [SerializeField] private PidConstants hopperPidConstants;
        [SerializeField] private PidConstants hoodPidConstants;
        [SerializeField] private PidConstants climberPidConstants;
    // Interpolations: add serialized RebuiltInterpolation references here.
 [Header("Interpolation Values")]
        [SerializeField] private RebuiltInterpolation FlyWheelInterpolation;
        [SerializeField] private RebuiltInterpolation HoodInterpolation;

    // Mechanism values: add serialized angles, distances, and speeds here.
 [Header("Intake Values")]
        [SerializeField] private float intakeAngle;
    // Runtime state: add target positions, toggles, and the auto-aim controller here.
   [Header("Hopper Values")]
        [SerializeField] private float extendedDistance;


        private float _targetIntakeAngle;
        private bool _intakeDeployed;
        private bool _intakeWobble;

        private float _targetHoodAngle;

        private RebuiltAutoAimController _aim;

        private bool _deployClimb;

        private float _climberTarget;




    protected override void Init()
    {
        // TODO: Set initial PIDs, targets, and toggles; initialize interpolation maps.
 intakeJoint.SetPid(intakePidConstants);
            hopperJoint.SetPid(hopperPidConstants);
            hoodJoint.SetPid(hoodPidConstants);
            climber.SetPid(climberPidConstants);

            Scheduler.AddSubsystems(Intake, Hopper, Shooter, HandleAutoAim, Climber);
            Scheduler.AddProtectedSystem(UpdateJoints);
            Scheduler.AddLateRecursive(UpdatePids);

            _intakeDeployed = false;
            _targetIntakeAngle = 0;
            _targetHoodAngle = 0;

            _aim = GetComponent<RebuiltAutoAimController>();

            _deployClimb = false;

            FlyWheelInterpolation.Initialize(this);
            HoodInterpolation.Initialize(this);
        Scheduler.AddSubsystems(Intake, Hopper, Shooter, HandleAutoAim, Climber);
        Scheduler.AddProtectedSystem(UpdateJoints);
        Scheduler.AddLateRecursive(UpdatePids);
    }

    private void UpdatePids()
    {
        // TODO: Update each joint's PID constants for live tuning.
         intakeJoint.UpdatePid(intakePidConstants);
            hopperJoint.UpdatePid(hopperPidConstants);
            hoodJoint.UpdatePid(hoodPidConstants);
            climber.UpdatePid(climberPidConstants);
    }

    private void Climber()
    {
           if (ClimbAction.WasTriggered() && BaseGameManager.Instance.RobotState != RobotState.Disabled)
            {
                _deployClimb = !_deployClimb;
            }

            _climberTarget = _deployClimb ? 5 : 0;
    }

    private void Intake()
    {
        // TODO: Read IntakeAction / StowAction and control deployment and rollers.
        // Call WobbleIntake() here if the mechanism supports it.
         if (_intakeWobble && shooterRoller.AtSpeed())
            {
                WobbleIntake();
            }
            else if (IntakeAction || _intakeDeployed)
            {
                _targetIntakeAngle = intakeAngle;
            }

            if (!IntakeAction)
            {
                intakeRollers.Stop();
            }

            if (_targetIntakeAngle > 5)
            {
                _intakeDeployed = true;
            }
    }

    private void Hopper()
    {
        // TODO: Choose the hopper target and indexer behavior.
        if (_intakeDeployed)
            {
                hopperJoint.SetLinearTarget(extendedDistance).withAxis(JointAxis.Z);
                if (hopperJoint.GetAxisLocation(JointAxis.Z) >= (extendedDistance - 1) * 0.0254f)
                {
                    hopperJoint.lockAllAxis();
                }
            }
            _intakeWobble = OuttakeAction || AutoPass || ManualShoot;
    }

    private void HandleAutoAim()
    {
        // TODO: Select hub / pass targeting and request auto-aim.
         if (OuttakeAction && InAllianceZone())
            {
                _aim.SetDefaultMap(DefaultMap.Hub);
                _aim.Aim();
            }
            else if ((OuttakeAction && !InAllianceZone()) || AutoPass)
            {
                _aim.SetPassMapClosest();
                _aim.Aim();
            }
            else
            {
                _aim.SetDefaultMap(DefaultMap.Hub);
                FlyWheelInterpolation.SetDefaultMap(DefaultMap.Hub);
                HoodInterpolation.SetDefaultMap(DefaultMap.Hub);
            }
    }

    private void Shooter()
    {
        // TODO: Gate feeding on shooting inputs and alignment; set flywheel / hood targets.
        // Call SetInterpMap() when selecting the shot's interpolation 
        //  if ((!OuttakeAction && !AutoPass && !ManualShoot) || (Mathf.Abs(_aim.GetRotationError()) > 2 && !ManualShoot))
            {
                feederRollers.FlipRpm();
                shooterRoller.SetRpm(0);
                indexerRollers.Stop();
            }

            if (!shooterRoller.AtSpeed())
            {
                indexerRollers.Stop();
                feederRollers.FlipRpm();
            }

            SetInterpMap();

            if (AutoPass || OuttakeAction)
            {
                var shooterSpeed = FlyWheelInterpolation.Interpolate();
                shooterRoller.SetRpm(shooterSpeed);
                feederRollers.SetRpm(shooterSpeed * 2.3f);
            }

            float shooterAngle = HoodInterpolation.Interpolate();
            shooterAngle = Mathf.Clamp(shooterAngle, 0, 35);
            _targetHoodAngle = shooterAngle;

            if (ManualShoot)
            {
                shooterRoller.SetRpm(2400);
                _targetHoodAngle = 20f;
            }
    }

    private void SetInterpMap()
    {
        // TODO: Select the hub / pass maps for the flywheel and hood.
        if (InAllianceZone() && OuttakeAction)
            {
                FlyWheelInterpolation.SetDefaultMap(DefaultMap.Hub);
                HoodInterpolation.SetDefaultMap(DefaultMap.Hub);
            }

            if ((OuttakeAction && !InAllianceZone()) || AutoPass)
            {
                FlyWheelInterpolation.SetPassMapClosest();
                HoodInterpolation.SetPassMapClosest();
            }
    }

    private void UpdateJoints()
    {
        // TODO: Apply the target positions chosen by the subsystems to the joints.
     intakeJoint.SetTargetAngle(_targetIntakeAngle).withAxis(JointAxis.X).useCustomStartingOffset(-107f);
            hoodJoint.SetTargetAngle(_targetHoodAngle).withAxis(JointAxis.X);
            climber.SetLinearTarget(_climberTarget).withAxis(JointAxis.Y).useAutomaticStartingOffset();
        
    }

    private void WobbleIntake()
    {
        var agitateUp = intakeAngle / 1.5f;
            if (_targetIntakeAngle == agitateUp &&
                Utils.InAngularRange(intakeJoint.GetAngle(), agitateUp, 2))
            {
                _targetIntakeAngle = intakeAngle;
            }
            else if (_targetIntakeAngle == intakeAngle &&
                     Utils.InAngularRange(intakeJoint.GetAngle(), intakeAngle, 2))
            {
                _targetIntakeAngle = agitateUp;
            }
        // TODO: Adjust the intake target to clear a jam or agitate fuel.
    }
}
