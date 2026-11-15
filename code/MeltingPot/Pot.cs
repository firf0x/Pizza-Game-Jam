using System;
using System.Collections.Generic;
using Game.Lib;
using Game.Materials;
using Game.Shop;
using Godot;

namespace Game.MeltingPot
{
    public partial class Pot : Area2D
    {
        [Export] private Container spriteContainer;

        [ExportGroup("Fill Visual")]
        [Export] private CanvasItem fillVisual;
        [Export] private string fillPercentParameter = "fill_percent";
        [Export] private bool invertFill = false;

        [ExportGroup("Fill Animation")]
        [Export] private float fillAnimationDuration = 0.3f;
        [Export] private Tween.TransitionType fillAnimationTransition = Tween.TransitionType.Cubic;
        [Export] private Tween.EaseType fillAnimationEase = Tween.EaseType.Out;

        [ExportGroup("Completion Sequence")]
        [Export] private AnimationPlayer completionAnimationPlayer;
        [Export] private string completionAnimationFirst = "start";
        [Export] private string completionAnimationSecond = "complete";
        [Export] private PackedScene rewardPrefab;
        [Export] private Node2D rewardSpawnPoint;
        [Export] private string rewardAnimationName = "appear";

        [ExportGroup("Alloy Textures")]
        [Export] private Texture2D stoneTexture;
        [Export] private Texture2D copperTexture;
        [Export] private Texture2D ironTexture;
        [Export] private Texture2D goldTexture;
        [Export] private Texture2D titaniumTexture;
        [Export] private Texture2D mithrilTexture;

        [ExportGroup("Generation")]
        [Export] private int minSprites = 1;
        [Export] private int maxSprites = 5;

        [ExportGroup("Scoring")]
        [Export] private int stonePoints    = 1;
        [Export] private int copperPoints   = 3;
        [Export] private int ironPoints     = 2;
        [Export] private int goldPoints     = 10;
        [Export] private int titaniumPoints = 25;
        [Export] private int mithrilPoints  = 100;

        [ExportGroup("Bellows")]
        [Export] private BellowsController bellows;
        [Export] private float idleBeforeDecay = 3f;
        [Export] private float fillDecayRate   = 0.15f;

        [ExportGroup("Acceptance")]
        [Export] private bool  requireSpecialEye = true;
        [Export] private Rect2 specialEyeRegion  = new(0, 0, 16, 16);
        [Export] private bool  debugRejection    = false;

        [ExportGroup("Behavior")]
        [Export] public AlloyPool Pool { get; set; }
        [Export] private bool autoGenerateOnReady = true;
        [Export] private bool regenerateOnComplete = true;

        [ExportGroup("Sprite Appearance")]
        [Export] private Vector2 spriteSize = new(64, 64);
        [Export] private int spriteSpacing = 12;

        [ExportGroup("Consumed Appearance")]
        [Export] private Color consumedTint = new(1f, 1f, 1f, 0.3f);

        [ExportGroup("Sounds")]
        [Export] public AudioStreamPlayer2D EjectSound { get; set; }
        [Export] public AudioStreamPlayer2D AlloyDepositSound { get; set; }

        [Signal] public delegate void CompletedEventHandler();
        [Signal] public delegate void AlloyRejectedEventHandler(Alloy alloy);

        private readonly SlotManager _slotManager = new();
        private readonly FillController _fillController = new();

        private bool  _isCompletionSequencePlaying;
        private bool  _completionTriggered;

        private float _bellowsFill;
        private float _timeSinceLastPump;

        public ObjectRequest CurrentRequest { get; private set; }

        public override void _Ready()
        {
            _slotManager.Initialize(spriteContainer, spriteSize, spriteSpacing, consumedTint);

            _fillController.Initialize(
                this,
                fillVisual,
                fillPercentParameter,
                invertFill,
                fillAnimationDuration,
                fillAnimationTransition,
                fillAnimationEase);

            BodyEntered += OnBodyEntered;

            if (bellows != null)
                bellows.Pumped += OnBellowsPumped;
            else
                GD.PushWarning("[Pot] BellowsController не назначен — используется старая механика заполнения.");

            if (autoGenerateOnReady) GenerateAndDisplay();
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;

            if (bellows != null)
            {
                _timeSinceLastPump += dt;
                if (_timeSinceLastPump > idleBeforeDecay && _bellowsFill > 0f)
                {
                    _bellowsFill = Mathf.Max(0f, _bellowsFill - fillDecayRate * dt);
                    _fillController.SetRawPercentInstant(_bellowsFill);
                }
            }
            else
            {
                _bellowsFill = ComputeCap();
            }

            if (!_completionTriggered
                && _slotManager.TotalRequired > 0
                && _slotManager.Remaining == 0
                && _bellowsFill >= 0.999f)
            {
                _completionTriggered = true;
                OnSlotManagerCompleted();
            }
        }

        private void OnBellowsPumped(float amount)
        {
            float cap = ComputeCap();
            _bellowsFill = Mathf.Min(_bellowsFill + amount, cap);
            _timeSinceLastPump = 0f;
            _fillController.SetRawPercentInstant(_bellowsFill);
        }

        private float ComputeCap()
        {
            if (_slotManager.TotalRequired <= 0) return 0f;
            int placed = _slotManager.TotalRequired - _slotManager.Remaining;
            return Mathf.Clamp((float)placed / _slotManager.TotalRequired, 0f, 1f);
        }

        private void OnSlotManagerCompleted()
        {
            if (_isCompletionSequencePlaying) return;

            bool hasFirst = completionAnimationPlayer != null
                && !string.IsNullOrEmpty(completionAnimationFirst)
                && completionAnimationPlayer.HasAnimation(completionAnimationFirst);

            if (!hasFirst)
            {
                SpawnReward();
                EmitSignal(SignalName.Completed);
                if (regenerateOnComplete)
                    GenerateAndDisplay();
                return;
            }

            _isCompletionSequencePlaying = true;
            completionAnimationPlayer.AnimationFinished += OnFirstAnimationFinished;
            completionAnimationPlayer.Play(completionAnimationFirst);
        }

        private void OnFirstAnimationFinished(StringName animName)
        {
            if (animName != completionAnimationFirst) return;
            completionAnimationPlayer.AnimationFinished -= OnFirstAnimationFinished;

            if (!completionAnimationPlayer.HasAnimation(completionAnimationSecond))
            {
                FinishCompletionSequence();
                return;
            }

            completionAnimationPlayer.AnimationFinished += OnSecondAnimationFinished;
            completionAnimationPlayer.Play(completionAnimationSecond);
        }

        private void OnSecondAnimationFinished(StringName animName)
        {
            if (animName != completionAnimationSecond) return;
            completionAnimationPlayer.AnimationFinished -= OnSecondAnimationFinished;
            FinishCompletionSequence();
        }

        private void FinishCompletionSequence()
        {
            SpawnReward();
            EmitSignal(SignalName.Completed);

            if (regenerateOnComplete)
                GenerateAndDisplay();

            _isCompletionSequencePlaying = false;
        }

        private void SpawnReward()
        {
            if (EjectSound != null) EjectSound.Play();

            if (rewardPrefab == null)
            {
                GD.PushWarning($"[Pot] SpawnReward: rewardPrefab не назначен на '{Name}'.");
                return;
            }

            if (rewardSpawnPoint == null)
            {
                GD.PushWarning($"[Pot] SpawnReward: rewardSpawnPoint не назначен на '{Name}'.");
                return;
            }

            var reward = rewardPrefab.Instantiate<Node2D>();
            if (reward == null)
            {
                GD.PushWarning("[Pot] SpawnReward: не удалось инстанцировать rewardPrefab.");
                return;
            }

            if (reward is Ingot ingot)
                ingot.SetPoints(CalculateRewardPoints());

            rewardSpawnPoint.AddChild(reward);

            var xform = new Transform2D(0f, rewardSpawnPoint.GlobalPosition);
            if (reward is RigidBody2D rb)
            {
                rb.GlobalTransform = xform;
                PhysicsServer2D.BodySetState(rb.GetRid(), PhysicsServer2D.BodyState.Transform, xform);
            }
            else
            {
                reward.GlobalPosition = rewardSpawnPoint.GlobalPosition;
            }

            if (reward is AlloyBase alloyBase)
                ActivateAlloyReward(alloyBase);

            var rewardAnimPlayer = reward.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
            if (rewardAnimPlayer != null
                && !string.IsNullOrEmpty(rewardAnimationName)
                && rewardAnimPlayer.HasAnimation(rewardAnimationName))
            {
                rewardAnimPlayer.Play(rewardAnimationName);
            }
        }

        private static void ActivateAlloyReward(AlloyBase alloyBase)
        {
            alloyBase.IsActive = true;
            alloyBase.Visible = true;
            alloyBase.Freeze = false;
            alloyBase.Sleeping = false;

            if (alloyBase.Collider != null)
                alloyBase.Collider.Disabled = false;

            if (alloyBase.CollisionLayer == 0u)
            {
                GD.PushWarning(
                    $"[Pot] Награда '{alloyBase.Name}' имеет CollisionLayer=0 — " +
                    "её нельзя будет схватить рукой.");
            }
        }

        private int PointsFor(AlloyEnum alloy) => alloy switch
        {
            AlloyEnum.Stone    => stonePoints,
            AlloyEnum.Copper   => copperPoints,
            AlloyEnum.Iron     => ironPoints,
            AlloyEnum.Gold     => goldPoints,
            AlloyEnum.Titanium => titaniumPoints,
            AlloyEnum.Mithril  => mithrilPoints,
            _                  => 0,
        };

        private int CalculateRewardPoints()
        {
            int basePoints = _slotManager.GetConsumedPoints(PointsFor);
            if (basePoints <= 0) return 0;
            return Mathf.RoundToInt(basePoints * UpgradeSystem.ValueMultiplier);
        }

        public void GenerateAndDisplay()
        {
            Display(new ObjectRequest(minSprites, maxSprites, allowEmpty: false));
        }

        public void Display(ObjectRequest request)
        {
            _slotManager.Clear();
            CurrentRequest = request;

            _bellowsFill = 0f;
            _timeSinceLastPump = 0f;
            _completionTriggered = false;

            if (spriteContainer != null)
            {
                foreach (var alloy in request.Alloys)
                {
                    if (!alloy.HasValue) continue;
                    AddSlotForAlloy(alloy.Value);
                }

                if (_slotManager.TotalRequired == 0)
                {
                    var forced = request.RollAlloy(allowEmpty: false);
                    if (forced.HasValue)
                        AddSlotForAlloy(forced.Value);
                }
            }

            if (bellows == null)
                _fillController.UpdateProgress(_slotManager.TotalRequired, _slotManager.Remaining);
            else
                _fillController.SetRawPercentInstant(0f);
        }

        private void AddSlotForAlloy(AlloyEnum alloy)
        {
            var texture = ResolveTexture(alloy);
            _slotManager.AddSlot(alloy, texture);
        }

        private void OnBodyEntered(Node2D body)
        {
            if (body is not Alloy alloy) return;
            if (!alloy.IsActive) return;
            if (alloy.IsQueuedForDeletion()) return;

            // ВОССТАНОВЛЕННАЯ ПРОВЕРКА НА ГЛАЗ С СЕРДЕЧКОМ
            if (requireSpecialEye && !alloy.HasEyeWithRegion(specialEyeRegion))
            {
                if (debugRejection)
                    GD.Print($"[Pot:{Name}] Отклонено: у '{alloy.Name}' нет глаза с регионом {specialEyeRegion}.");
                EmitSignal(SignalName.AlloyRejected, alloy);
                return;
            }

            if (!_slotManager.TryConsume(alloy)) return;

            if (AlloyDepositSound != null)
            {
                AlloyDepositSound.PitchScale = (float)GD.RandRange(0.9, 1.1);
                AlloyDepositSound.Play();
            }

            if (Pool != null)
                Pool.Despawn(alloy);
            else
                alloy.QueueFree();

            if (bellows == null)
                _fillController.UpdateProgress(_slotManager.TotalRequired, _slotManager.Remaining);
        }

        private Texture2D ResolveTexture(AlloyEnum alloy) => alloy switch
        {
            AlloyEnum.Stone    => stoneTexture,
            AlloyEnum.Copper   => copperTexture,
            AlloyEnum.Iron     => ironTexture,
            AlloyEnum.Gold     => goldTexture,
            AlloyEnum.Titanium => titaniumTexture,
            AlloyEnum.Mithril  => mithrilTexture,
            _                  => null,
        };

        public void SetFillPercent(float percent01)
        {
            _fillController.SetRawPercent(percent01);
        }

        public void SetFillPercentInstant(float percent01)
        {
            _fillController.SetRawPercentInstant(percent01);
        }

        public Dictionary<AlloyEnum, int> GetRemainingAlloyCounts() => _slotManager.GetRemainingCounts();
    }
}