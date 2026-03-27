using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using SmartTrafficController;
using System;

namespace TrafficControllerTests
{
    /// <summary>
    /// Unit tests for TrafficController using NUnit 4 and NSubstitute.
    /// Naming convention: MethodBeingTested_Scenario_ExpectedOutcome
    /// Each test is annotated with its corresponding requirement number.
    /// </summary>
    [TestFixture]
    public class TrafficControllerTests
    {
        // ── Shared mocks recreated fresh before every test ────────────────────
        private IVehicleSignalManager _vehicleSignalManager;
        private IPedestrianSignalManager _pedestrianSignalManager;
        private ITimeManager _timeManager;
        private IWebService _webService;
        private IEmailService _emailService;

        [SetUp]
        public void Setup()
        {
            // Create a fresh substitute for every dependency before each test
            _vehicleSignalManager = Substitute.For<IVehicleSignalManager>();
            _pedestrianSignalManager = Substitute.For<IPedestrianSignalManager>();
            _timeManager = Substitute.For<ITimeManager>();
            _webService = Substitute.For<IWebService>();
            _emailService = Substitute.For<IEmailService>();

            // Default stubs: all hardware calls succeed unless overridden in a specific test
            _timeManager.HasElapsedSeconds(3).Returns(true);
            _vehicleSignalManager.SetAllRed().Returns(true);
            _vehicleSignalManager.SetAllGreen().Returns(true);
            _pedestrianSignalManager.SetWalk(Arg.Any<bool>()).Returns(true);
            _pedestrianSignalManager.SetWait(Arg.Any<bool>()).Returns(true);
            _pedestrianSignalManager.SetAudible(Arg.Any<bool>()).Returns(true);
            _webService.FaultDetected().Returns(false);
        }

        // Helper: creates a DI-injected controller starting at amber/wait
        private TrafficController CreateInjected(string id = "A1")
            => new TrafficController(id, _vehicleSignalManager, _pedestrianSignalManager,
                                     _timeManager, _webService, _emailService);

        // ═════════════════════════════════════════════════════════════════════
        // L1R1 / L1R2 – Single-parameter constructor and ID lowercasing
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L1R1 – constructor stores ID
        public void Constructor_StoresIdInLowercase_Uppercase()
        {
            var c = new TrafficController("JUNCTION_A1");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("junction_a1"));
        }

        [Test]
        // Requirement: L1R2 – already lowercase ID unchanged
        public void Constructor_StoresIdInLowercase_Lowercase()
        {
            var c = new TrafficController("junction_a1");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("junction_a1"));
        }

        [Test]
        // Requirement: L1R2 – mixed case ID converted to lowercase
        public void Constructor_StoresIdInLowercase_MixedCase()
        {
            var c = new TrafficController("JunCTion_X9");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("junction_x9"));
        }

        [Test]
        // Requirement: L1R2 – numeric characters preserved
        public void Constructor_StoresIdInLowercase_WithNumbers()
        {
            var c = new TrafficController("TC123");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("tc123"));
        }

        [Test]
        // Requirement: L1R2 – dash character preserved
        public void Constructor_StoresIdInLowercase_WithDash()
        {
            var c = new TrafficController("TC-NORTH");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("tc-north"));
        }

        [Test]
        // Requirement: L1R2 – all uppercase converted
        public void Constructor_StoresIdInLowercase_AllAlpha()
        {
            var c = new TrafficController("ALPHA");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("alpha"));
        }

        [Test]
        // Requirement: L1R2 – mixed alphanumeric converted
        public void Constructor_StoresIdInLowercase_AlphaNumericMixed()
        {
            var c = new TrafficController("BeTa99");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("beta99"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L1R4 – Initial signal states
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L1R4 – initial vehicle state is "amber"
        public void Constructor_DefaultVehicleStateIsAmber()
        {
            var c = new TrafficController("A1");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
        }

        [Test]
        // Requirement: L1R4 – initial pedestrian state is "wait"
        public void Constructor_DefaultPedestrianStateIsWait()
        {
            var c = new TrafficController("A1");
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        [Test]
        // Requirement: L1R4 – DI constructor also starts at amber/wait
        public void Constructor_DI_DefaultVehicleStateIsAmber()
        {
            var c = CreateInjected();
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
        }

        [Test]
        // Requirement: L1R4 – DI constructor pedestrian starts at "wait"
        public void Constructor_DI_DefaultPedestrianStateIsWait()
        {
            var c = CreateInjected();
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        [Test]
        // Requirement: L1R2 – DI constructor lowercases ID
        public void Constructor_DI_StoresLowercaseId()
        {
            var c = CreateInjected("JUNCTION_B2");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("junction_b2"));
        }

        [Test]
        // Requirement: L2R3 – DI constructor accepts all 5 dependencies without throwing
        public void Constructor_DI_AcceptsAllDependencies_NoException()
        {
            Assert.DoesNotThrow(() => CreateInjected());
        }

        // ═════════════════════════════════════════════════════════════════════
        // Getters
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L1R1 – GetIntersectionID returns stored lowercase ID
        public void GetIntersectionID_ReturnsStoredId()
        {
            var c = new TrafficController("ABC123");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("abc123"));
        }

        [Test]
        // Requirement: L1R4 – GetCurrentVehicleSignalState returns "amber" initially
        public void GetCurrentVehicleSignalState_ReturnsAmberInitially()
        {
            var c = new TrafficController("A1");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
        }

        [Test]
        // Requirement: L1R4 – GetCurrentPedestrianSignalState returns "wait" initially
        public void GetCurrentPedestrianSignalState_ReturnsWaitInitially()
        {
            var c = new TrafficController("A1");
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L1R3 – SetIntersectionID
        // ═════════════════════════════════════════════════════════════════════

        [TestCase("TC99", "tc99")]
        [TestCase("MAIN_ST", "main_st")]
        [TestCase("Already", "already")]
        [TestCase("12AB", "12ab")]
        [TestCase("mixed123CASE", "mixed123case")]
        // Requirement: L1R3 – SetIntersectionID stores value in lowercase
        public void SetIntersectionID_AnyCase_StoresLowercase(string input, string expected)
        {
            var c = new TrafficController("initial");
            c.SetIntersectionID(input);
            Assert.That(c.GetIntersectionID(), Is.EqualTo(expected));
        }

        [Test]
        // Requirement: L1R3 – SetIntersectionID overwrites previous ID
        public void SetIntersectionID_OverwritesPreviousID()
        {
            var c = new TrafficController("OLD");
            c.SetIntersectionID("NEW");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("new"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L1R5 – SetStateDirect valid inputs
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L1R5 – "red"/"wait" is valid
        public void SetStateDirect_RedWait_ReturnsTrue()
        {
            var c = new TrafficController("A1");
            Assert.That(c.SetStateDirect("red", "wait"), Is.True);
        }

        [Test]
        // Requirement: L1R5 – "redamber"/"wait" is valid
        public void SetStateDirect_RedAmberWait_ReturnsTrue()
        {
            var c = new TrafficController("A1");
            Assert.That(c.SetStateDirect("redamber", "wait"), Is.True);
        }

        [Test]
        // Requirement: L1R5 – "green"/"wait" is valid
        public void SetStateDirect_GreenWait_ReturnsTrue()
        {
            var c = new TrafficController("A1");
            Assert.That(c.SetStateDirect("green", "wait"), Is.True);
        }

        [Test]
        // Requirement: L1R5 – "amber"/"walk" is valid
        public void SetStateDirect_AmberWalk_ReturnsTrue()
        {
            var c = new TrafficController("A1");
            Assert.That(c.SetStateDirect("amber", "walk"), Is.True);
        }

        [Test]
        // Requirement: L1R5 – "oosv"/"oosp" is valid
        public void SetStateDirect_OosvOosp_ReturnsTrue()
        {
            var c = new TrafficController("A1");
            Assert.That(c.SetStateDirect("oosv", "oosp"), Is.True);
        }

        [Test]
        // Requirement: L1R5 – vehicle state stored in lowercase after valid call
        public void SetStateDirect_StoresVehicleStateInLowercase()
        {
            var c = new TrafficController("A1");
            c.SetStateDirect("GREEN", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
        }

        [Test]
        // Requirement: L1R5 – pedestrian state stored in lowercase after valid call
        public void SetStateDirect_StoresPedestrianStateInLowercase()
        {
            var c = new TrafficController("A1");
            c.SetStateDirect("green", "WALK");
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
        }

        [Test]
        // Requirement: L1R5 – both states updated on valid call
        public void SetStateDirect_UpdatesBothStatesWhenValid()
        {
            var c = new TrafficController("A1");
            c.SetStateDirect("red", "walk");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("red"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
        }

        [Test]
        // Requirement: L1R5 – SetStateDirect bypasses transition rules
        public void SetStateDirect_OverridesTransitionRules()
        {
            var c = new TrafficController("A1");
            // amber → green would be invalid via SetCurrentState, but valid here
            c.SetStateDirect("green", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
        }

        [TestCase("blue", "wait")]
        [TestCase("red", "stop")]
        [TestCase("", "wait")]
        [TestCase("red", "")]
        [TestCase("purple", "walk")]
        [TestCase("amber", "go")]
        // Requirement: L1R5 – invalid states return false
        public void SetStateDirect_InvalidStates_ReturnsFalse(string vehicle, string pedestrian)
        {
            var c = new TrafficController("A1");
            Assert.That(c.SetStateDirect(vehicle, pedestrian), Is.False);
        }

        [Test]
        // Requirement: L1R5 – state unchanged after invalid SetStateDirect call
        public void SetStateDirect_DoesNotChangeStateWhenInvalid()
        {
            var c = new TrafficController("A1");
            c.SetStateDirect("green", "walk");
            c.SetStateDirect("invalid", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L2R2 – Three-parameter constructor
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L2R2 – "red"/"wait" start states accepted
        public void SecondConstructor_RedWait_SetsStates()
        {
            var c = new TrafficController("A1", "red", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("red"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        [Test]
        // Requirement: L2R2 – "green"/"walk" start states accepted
        public void SecondConstructor_GreenWalk_SetsStates()
        {
            var c = new TrafficController("A1", "green", "walk");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
        }

        [Test]
        // Requirement: L2R2 – uppercase inputs stored as lowercase
        public void SecondConstructor_UppercaseInputs_StoredLowercase()
        {
            var c = new TrafficController("A1", "GREEN", "WALK");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
        }

        [Test]
        // Requirement: L2R2 – ID also converted to lowercase
        public void SecondConstructor_IDConvertedToLowercase()
        {
            var c = new TrafficController("NORTH", "red", "wait");
            Assert.That(c.GetIntersectionID(), Is.EqualTo("north"));
        }

        [TestCase("blue", "wait")]
        [TestCase("oosv", "wait")]
        [TestCase("invalid", "wait")]
        [TestCase("", "wait")]
        [TestCase("red", "stop")]
        [TestCase("red", "oosp")]
        [TestCase("red", "invalid")]
        [TestCase("red", "")]
        // Requirement: L2R2 – invalid or oos start states throw ArgumentException
        public void SecondConstructor_InvalidStates_ThrowsArgumentException(string vehicle, string pedestrian)
        {
            Assert.Throws<ArgumentException>(() => new TrafficController("A1", vehicle, pedestrian));
        }

        [Test]
        // Requirement: L2R2 – exception message matches specification exactly
        public void SecondConstructor_InvalidState_ExceptionMessageCorrect()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                new TrafficController("A1", "oosv", "wait"));

            Assert.That(ex.Message, Is.EqualTo(
                "Argument Exception: TrafficController can only be initialised to the following states: " +
                "'green', 'amber', 'red', 'redamber' for the vehicle signals and " +
                "'wait' or 'walk' for the pedestrian signal"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L2R1 – SetCurrentState valid/invalid transitions
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L2R1 – red → redamber is valid
        public void SetCurrentState_AllowsRedToRedAmber()
        {
            var c = new TrafficController("A1", "red", "wait");
            Assert.That(c.SetCurrentState("redamber", "wait"), Is.True);
        }

        [Test]
        // Requirement: L2R1 – green → amber is valid
        public void SetCurrentState_AllowsGreenToAmber()
        {
            var c = new TrafficController("A1", "green", "wait");
            Assert.That(c.SetCurrentState("amber", "wait"), Is.True);
        }

        [Test]
        // Requirement: L2R1 – amber → red valid (no hardware, no DI)
        public void SetCurrentState_AllowsAmberToRed_NoHardware()
        {
            var c = new TrafficController("A1", "amber", "wait");
            Assert.That(c.SetCurrentState("red", "walk"), Is.True);
        }

        [Test]
        // Requirement: L2R1/L3R3 – any state can transition to oosv/oosp
        public void SetCurrentState_AllowsTransitionToOosv()
        {
            var c = new TrafficController("A1", "green", "wait");
            Assert.That(c.SetCurrentState("oosv", "oosp"), Is.True);
        }

        [Test]
        // Requirement: L2R1 – green → red is not allowed (skips amber)
        public void SetCurrentState_RejectsGreenToRed()
        {
            var c = new TrafficController("A1", "green", "wait");
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [Test]
        // Requirement: L2R1 – amber → green is not allowed (skips red/redamber)
        public void SetCurrentState_RejectsAmberToGreen()
        {
            var c = new TrafficController("A1", "amber", "wait");
            Assert.That(c.SetCurrentState("green", "walk"), Is.False);
        }

        [Test]
        // Requirement: L2R1 – red → green skips redamber; invalid
        public void SetCurrentState_RejectsRedToGreen()
        {
            var c = new TrafficController("A1", "red", "wait");
            Assert.That(c.SetCurrentState("green", "wait"), Is.False);
        }

        [Test]
        // Requirement: L2R1 – invalid vehicle name returns false
        public void SetCurrentState_InvalidVehicle_ReturnsFalse()
        {
            var c = new TrafficController("A1", "red", "wait");
            Assert.That(c.SetCurrentState("purple", "wait"), Is.False);
        }

        [Test]
        // Requirement: L2R1 – invalid pedestrian name returns false
        public void SetCurrentState_InvalidPedestrian_ReturnsFalse()
        {
            var c = new TrafficController("A1", "red", "wait");
            Assert.That(c.SetCurrentState("redamber", "stop"), Is.False);
        }

        [Test]
        // Requirement: L2R1 – state preserved after invalid transition attempt
        public void SetCurrentState_PreservesOldStateIfInvalidTransition()
        {
            var c = new TrafficController("A1", "green", "wait");
            c.SetCurrentState("red", "walk");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        [Test]
        // Requirement: L2R1 – oosv state has no valid outgoing transitions
        public void SetCurrentState_FromOosv_ReturnsFalse()
        {
            var c = new TrafficController("A1");
            c.SetStateDirect("oosv", "oosp");
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [TestCase("RED", "WALK")]
        [TestCase("Red", "Walk")]
        [TestCase("rEd", "wAlK")]
        // Requirement: L2R1 – SetCurrentState is case-insensitive
        public void SetCurrentState_MixedCase_ValidTransition_ReturnsTrue(string v, string p)
        {
            var c = new TrafficController("A1"); // amber/wait
            Assert.That(c.SetCurrentState(v, p), Is.True);
        }

        [Test]
        // Requirement: L2R1 – repeated invalid calls leave state unchanged
        public void SetCurrentState_MultipleInvalidCalls_StateRemainsAmber()
        {
            var c = new TrafficController("A1");
            c.SetCurrentState("green", "wait");
            c.SetCurrentState("green", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
        }

        [Test]
        // Requirement: L2R1 – full amber→red→redamber→green→amber cycle all return true (DI)
        public void SetCurrentState_FullCycle_AllReturnTrue()
        {
            var c = CreateInjected();
            Assert.That(c.SetCurrentState("red", "walk"), Is.True, "amber→red");
            Assert.That(c.SetCurrentState("redamber", "walk"), Is.True, "red→redamber");
            Assert.That(c.SetCurrentState("green", "wait"), Is.True, "redamber→green");
            Assert.That(c.SetCurrentState("amber", "wait"), Is.True, "green→amber");
        }

        [Test]
        // Requirement: L2R1 – full cycle ends back at amber/wait
        public void SetCurrentState_FullCycle_EndsAtAmberWait()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            c.SetCurrentState("redamber", "walk");
            c.SetCurrentState("green", "wait");
            c.SetCurrentState("amber", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L2R4 – GetStatusReport concatenation
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L2R4 – GetStatusReport concatenates all three statuses
        public void GetStatusReport_CombinesStatusesCorrectly()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,OK,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            Assert.That(c.GetStatusReport(),
                Is.EqualTo("VehicleSignal,OK,PedestrianSignal,OK,Timer,OK,"));
        }

        [Test]
        // Requirement: L2R4 – order is vehicle then pedestrian then timer
        public void GetStatusReport_OrderIsVehiclePedestrianTimer()
        {
            _vehicleSignalManager.GetStatus().Returns("V,");
            _pedestrianSignalManager.GetStatus().Returns("P,");
            _timeManager.GetStatus().Returns("T,");
            var c = CreateInjected();
            Assert.That(c.GetStatusReport(), Is.EqualTo("V,P,T,"));
        }

        [Test]
        // Requirement: L2R4 – GetStatus() called exactly once on each manager
        public void GetStatusReport_CallsGetStatusOnAllThreeManagers()
        {
            _vehicleSignalManager.GetStatus().Returns("V,");
            _pedestrianSignalManager.GetStatus().Returns("P,");
            _timeManager.GetStatus().Returns("T,");
            var c = CreateInjected();
            c.GetStatusReport();
            _vehicleSignalManager.Received(1).GetStatus();
            _pedestrianSignalManager.Received(1).GetStatus();
            _timeManager.Received(1).GetStatus();
        }

        // ═════════════════════════════════════════════════════════════════════
        // L3R1 – amber → red hardware interactions
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L3R1 – HasElapsedSeconds(3) called on amber→red
        public void AmberToRed_CallsHasElapsedSeconds3()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            _timeManager.Received(1).HasElapsedSeconds(3);
        }

        [Test]
        // Requirement: L3R1 – SetAllRed() called on amber→red
        public void AmberToRed_CallsSetAllRed()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            _vehicleSignalManager.Received(1).SetAllRed();
        }

        [Test]
        // Requirement: L3R1 – SetWalk(true) called on amber→red
        public void AmberToRed_CallsSetWalkTrue()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            _pedestrianSignalManager.Received(1).SetWalk(true);
        }

        [Test]
        // Requirement: L3R1 – SetAudible(true) called on amber→red
        public void AmberToRed_CallsSetAudibleTrue()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            _pedestrianSignalManager.Received(1).SetAudible(true);
        }

        [Test]
        // Requirement: L3R1 – returns true when all hardware succeeds
        public void AmberToRed_AllHardwareOk_ReturnsTrue()
        {
            var c = CreateInjected();
            Assert.That(c.SetCurrentState("red", "walk"), Is.True);
        }

        [Test]
        // Requirement: L3R1 – HasElapsedSeconds false → returns false
        public void AmberToRed_TimeFails_ReturnsFalse()
        {
            _timeManager.HasElapsedSeconds(3).Returns(false);
            var c = CreateInjected();
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [Test]
        // Requirement: L3R1 – HasElapsedSeconds false → state unchanged
        public void AmberToRed_TimeFails_StateUnchanged()
        {
            _timeManager.HasElapsedSeconds(3).Returns(false);
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
        }

        [Test]
        // Requirement: L3R1 – SetAllRed false → returns false
        public void AmberToRed_SetAllRedFails_ReturnsFalse()
        {
            _vehicleSignalManager.SetAllRed().Returns(false);
            var c = CreateInjected();
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [Test]
        // Requirement: L3R1 – SetAllRed false → state unchanged
        public void AmberToRed_SetAllRedFails_StateUnchanged()
        {
            _vehicleSignalManager.SetAllRed().Returns(false);
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
        }

        [Test]
        // Requirement: L3R1 – SetWalk(true) false → returns false
        public void AmberToRed_SetWalkFails_ReturnsFalse()
        {
            _pedestrianSignalManager.SetWalk(true).Returns(false);
            var c = CreateInjected();
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [Test]
        // Requirement: L3R1 – SetAudible(true) false → returns false
        public void AmberToRed_SetAudibleFails_ReturnsFalse()
        {
            _pedestrianSignalManager.SetAudible(true).Returns(false);
            var c = CreateInjected();
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [Test]
        // Requirement: L3R1 – SetAllRed NOT called before 3 seconds elapsed
        public void AmberToRed_TimeFails_SetAllRedNotCalled()
        {
            _timeManager.HasElapsedSeconds(3).Returns(false);
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            _vehicleSignalManager.DidNotReceive().SetAllRed();
        }

        [Test]
        // Requirement: L3R1 – vehicle state is "red" after successful transition
        public void AmberToRed_Success_SetsVehicleStateRed()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("red"));
        }

        [Test]
        // Requirement: L3R1 – pedestrian state is "walk" after successful transition
        public void AmberToRed_Success_SetsPedestrianStateWalk()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
        }

        // ═════════════════════════════════════════════════════════════════════
        // L3R2 – redamber → green hardware interactions
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L3R2 – HasElapsedSeconds(3) called on redamber→green
        public void RedAmberToGreen_CallsHasElapsedSeconds3()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            _timeManager.Received(1).HasElapsedSeconds(3);
        }

        [Test]
        // Requirement: L3R2 – SetWalk(false) called on redamber→green
        public void RedAmberToGreen_CallsSetWalkFalse()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            _pedestrianSignalManager.Received(1).SetWalk(false);
        }

        [Test]
        // Requirement: L3R2 – SetAudible(false) called on redamber→green
        public void RedAmberToGreen_CallsSetAudibleFalse()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            _pedestrianSignalManager.Received(1).SetAudible(false);
        }

        [Test]
        // Requirement: L3R2 – SetWait(true) called on redamber→green
        public void RedAmberToGreen_CallsSetWaitTrue()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            _pedestrianSignalManager.Received(1).SetWait(true);
        }

        [Test]
        // Requirement: L3R2 – SetAllGreen() called on redamber→green
        public void RedAmberToGreen_CallsSetAllGreen()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            _vehicleSignalManager.Received(1).SetAllGreen();
        }

        [Test]
        // Requirement: L3R2 – returns true when all hardware succeeds
        public void RedAmberToGreen_AllHardwareOk_ReturnsTrue()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            Assert.That(c.SetCurrentState("green", "wait"), Is.True);
        }

        [Test]
        // Requirement: L3R2 – HasElapsedSeconds false → returns false
        public void RedAmberToGreen_TimeFails_ReturnsFalse()
        {
            _timeManager.HasElapsedSeconds(3).Returns(false);
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            Assert.That(c.SetCurrentState("green", "wait"), Is.False);
        }

        [Test]
        // Requirement: L3R2 – HasElapsedSeconds false → state unchanged
        public void RedAmberToGreen_TimeFails_StateUnchanged()
        {
            _timeManager.HasElapsedSeconds(3).Returns(false);
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("redamber"));
        }

        [Test]
        // Requirement: L3R2 – SetAllGreen false → returns false
        public void RedAmberToGreen_SetAllGreenFails_ReturnsFalse()
        {
            _vehicleSignalManager.SetAllGreen().Returns(false);
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            Assert.That(c.SetCurrentState("green", "wait"), Is.False);
        }

        [Test]
        // Requirement: L3R2 – SetWalk(false) fails → returns false
        public void RedAmberToGreen_SetWalkFalseFails_ReturnsFalse()
        {
            _pedestrianSignalManager.SetWalk(false).Returns(false);
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            Assert.That(c.SetCurrentState("green", "wait"), Is.False);
        }

        [Test]
        // Requirement: L3R2 – SetAllGreen NOT called before 3 seconds elapsed
        public void RedAmberToGreen_TimeFails_SetAllGreenNotCalled()
        {
            _timeManager.HasElapsedSeconds(3).Returns(false);
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            _vehicleSignalManager.DidNotReceive().SetAllGreen();
        }

        [Test]
        // Requirement: L3R2 – vehicle state is "green" after successful transition
        public void RedAmberToGreen_Success_SetsVehicleStateGreen()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
        }

        [Test]
        // Requirement: L3R2 – pedestrian state is "wait" after successful transition
        public void RedAmberToGreen_Success_SetsPedestrianStateWait()
        {
            var c = CreateInjected();
            c.SetStateDirect("redamber", "walk");
            c.SetCurrentState("green", "wait");
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
        }

        [Test]
        // Requirement: L3R2 – SetAllRed NOT called for non-amber→red transitions
        public void SetCurrentState_RedToRedAmber_DoesNotCallSetAllRed()
        {
            var c = CreateInjected();
            c.SetStateDirect("red", "walk");
            c.SetCurrentState("redamber", "walk");
            _vehicleSignalManager.DidNotReceive().SetAllRed();
        }

        [Test]
        // Requirement: L3R2 – SetAllGreen NOT called for non-redamber→green transitions
        public void SetCurrentState_GreenToAmber_DoesNotCallSetAllGreen()
        {
            var c = CreateInjected();
            c.SetStateDirect("green", "wait");
            c.SetCurrentState("amber", "wait");
            _vehicleSignalManager.DidNotReceive().SetAllGreen();
        }

        // ═════════════════════════════════════════════════════════════════════
        // L3R3 – Transitioning to oosv/oosp triggers fault detection
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L3R3 – transition to oosv/oosp calls FaultDetected()
        public void SetCurrentState_ToOosv_CallsFaultDetected()
        {
            var c = CreateInjected();
            c.SetCurrentState("oosv", "oosp");
            _webService.Received(1).FaultDetected();
        }

        [Test]
        // Requirement: L3R3 – transition to oosv/oosp calls LogEngineerRequired("out of service")
        public void SetCurrentState_ToOosv_LogsOutOfService()
        {
            var c = CreateInjected();
            c.SetCurrentState("oosv", "oosp");
            _webService.Received(1).LogEngineerRequired("out of service");
        }

        [Test]
        // Requirement: L3R3 – vehicle state is "oosv" after oos transition
        public void SetCurrentState_ToOosv_SetsVehicleStateOosv()
        {
            var c = CreateInjected();
            c.SetCurrentState("oosv", "oosp");
            Assert.That(c.GetCurrentVehicleSignalState(), Is.EqualTo("oosv"));
        }

        [Test]
        // Requirement: L3R3 – pedestrian state is "oosp" after oos transition
        public void SetCurrentState_ToOosv_SetsPedestrianStateOosp()
        {
            var c = CreateInjected();
            c.SetCurrentState("oosv", "oosp");
            Assert.That(c.GetCurrentPedestrianSignalState(), Is.EqualTo("oosp"));
        }

        [Test]
        // Requirement: L3R3 – after entering oosv, further SetCurrentState calls return false
        public void SetCurrentState_FromOosv_AfterFault_ReturnsFalse()
        {
            var c = CreateInjected();
            c.SetCurrentState("oosv", "oosp");
            Assert.That(c.SetCurrentState("red", "walk"), Is.False);
        }

        [Test]
        // Requirement: L3R3 – FaultDetected NOT called for normal transitions
        public void SetCurrentState_NormalTransition_DoesNotCallFaultDetected()
        {
            var c = CreateInjected();
            c.SetCurrentState("red", "walk");
            _webService.DidNotReceive().FaultDetected();
        }

        // ═════════════════════════════════════════════════════════════════════
        // L3R4 – GetStatusReport logs only faulty device types
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L3R4 – no faults → LogEngineerRequired NOT called
        public void GetStatusReport_NoFaults_DoesNotLogEngineerRequired()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,OK,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.DidNotReceive().LogEngineerRequired(Arg.Any<string>());
        }

        [Test]
        // Requirement: L3R4 – vehicle fault only → logs "VehicleSignal,"
        public void GetStatusReport_VehicleFaultOnly_LogsVehicleSignal()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.Received(1).LogEngineerRequired("VehicleSignal,");
        }

        [Test]
        // Requirement: L3R4 – pedestrian fault only → logs "PedestrianSignal,"
        public void GetStatusReport_PedestrianFaultOnly_LogsPedestrianSignal()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,OK,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,FAULT,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.Received(1).LogEngineerRequired("PedestrianSignal,");
        }

        [Test]
        // Requirement: L3R4 – timer fault only → logs "Timer,"
        public void GetStatusReport_TimerFaultOnly_LogsTimer()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,OK,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,FAULT,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.Received(1).LogEngineerRequired("Timer,");
        }

        [Test]
        // Requirement: L3R4 – vehicle + pedestrian fault → logs "VehicleSignal,PedestrianSignal,"
        public void GetStatusReport_VehicleAndPedestrianFault_LogsBoth()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,FAULT,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.Received(1).LogEngineerRequired("VehicleSignal,PedestrianSignal,");
        }

        [Test]
        // Requirement: L3R4 – all three faults → logs "VehicleSignal,PedestrianSignal,Timer,"
        public void GetStatusReport_AllThreeFaults_LogsAllThree()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,FAULT,");
            _timeManager.GetStatus().Returns("Timer,FAULT,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.Received(1).LogEngineerRequired("VehicleSignal,PedestrianSignal,Timer,");
        }

        [Test]
        // Requirement: L3R4 – multiple faults → LogEngineerRequired called exactly once
        public void GetStatusReport_MultipleFaults_LogCalledOnce()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,FAULT,");
            _timeManager.GetStatus().Returns("Timer,FAULT,");
            var c = CreateInjected();
            c.GetStatusReport();
            _webService.Received(1).LogEngineerRequired(Arg.Any<string>());
        }

        // ═════════════════════════════════════════════════════════════════════
        // L3R5 – Email fallback when LogEngineerRequired throws
        // ═════════════════════════════════════════════════════════════════════

        [Test]
        // Requirement: L3R5 – LogEngineerRequired throws → SendMail called
        public void GetStatusReport_LogThrows_SendsEmail()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            _webService
                .When(x => x.LogEngineerRequired(Arg.Any<string>()))
                .Do(_ => throw new Exception("Web service unavailable"));
            var c = CreateInjected();
            c.GetStatusReport();
            _emailService.Received(1).SendMail(
                "transportoffice@gmail.com",
                "failed to log out of service",
                "Web service unavailable");
        }

        [Test]
        // Requirement: L3R5 – email sent to correct address
        public void GetStatusReport_LogThrows_EmailCorrectAddress()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            _webService
                .When(x => x.LogEngineerRequired(Arg.Any<string>()))
                .Do(_ => throw new Exception("timeout"));
            var c = CreateInjected();
            c.GetStatusReport();
            _emailService.Received(1).SendMail(
                "transportoffice@gmail.com", Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        // Requirement: L3R5 – email subject is "failed to log out of service"
        public void GetStatusReport_LogThrows_EmailCorrectSubject()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            _webService
                .When(x => x.LogEngineerRequired(Arg.Any<string>()))
                .Do(_ => throw new Exception("timeout"));
            var c = CreateInjected();
            c.GetStatusReport();
            _emailService.Received(1).SendMail(
                Arg.Any<string>(), "failed to log out of service", Arg.Any<string>());
        }

        [Test]
        // Requirement: L3R5 – email body contains the exception message
        public void GetStatusReport_LogThrows_EmailBodyIsExceptionMessage()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            _webService
                .When(x => x.LogEngineerRequired(Arg.Any<string>()))
                .Do(_ => throw new Exception("DB unavailable"));
            var c = CreateInjected();
            c.GetStatusReport();
            _emailService.Received(1).SendMail(
                Arg.Any<string>(), Arg.Any<string>(), "DB unavailable");
        }

        [Test]
        // Requirement: L3R5 – log succeeds → no email sent
        public void GetStatusReport_LogSucceeds_NoEmailSent()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,FAULT,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            c.GetStatusReport();
            _emailService.DidNotReceive().SendMail(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        // Requirement: L3R5 – no fault → no email sent
        public void GetStatusReport_NoFault_NoEmailSent()
        {
            _vehicleSignalManager.GetStatus().Returns("VehicleSignal,OK,");
            _pedestrianSignalManager.GetStatus().Returns("PedestrianSignal,OK,");
            _timeManager.GetStatus().Returns("Timer,OK,");
            var c = CreateInjected();
            c.GetStatusReport();
            _emailService.DidNotReceive().SendMail(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        // Requirement: L3R5 – oosv transition throws on log → email sent
        public void SetCurrentState_ToOosv_LogThrows_SendsEmail()
        {
            _webService
                .When(w => w.LogEngineerRequired("out of service"))
                .Do(_ => throw new Exception("network error"));
            var c = CreateInjected();
            c.SetCurrentState("oosv", "oosp");
            _emailService.Received(1).SendMail(
                "transportoffice@gmail.com",
                "failed to log out of service",
                "network error");
        }
    }
}